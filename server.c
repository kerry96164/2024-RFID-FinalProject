#include <stdio.h>      // fprintf(), perror()
#include <stdlib.h>     // exit(), atoi(), system()
#include <unistd.h>     // read(), write(), close()
#include <string.h>     // strlen()
#include <fcntl.h>      // open()
#include <signal.h>     // signal()
#include <stdint.h>     // uint8_t
#include <sys/wait.h>   // Wait for Process Termination
#include <sys/socket.h>
#include <arpa/inet.h>  // sockaddr 相關
#include <string.h>     // strtok()
#include <sys/types.h>  // pid_t
#include <sys/ipc.h>    // IPC_CREAT
#include <sys/shm.h>    // shmget(), shmat()
#include <sys/sem.h>    // semget(), semop()
#include <errno.h>      // errno

#define BUFFER_SIZE 1024

typedef struct{
    char name[16];
    char phone[10];
    char email[320];
    char id[16];
} member_info_t;

// Courier status in shared memory
int shm_id = -1;

// Semaphore
int sem_id = -1;


unsigned short port; // 0~65535
int sockfd = -1;
int reply_sockfd = -1;
pid_t child_pid = -1;


void sigint_handler(int signum);
void zombie_handler(int signum);
void send_data(int sockfd, char *data);
void recv_data(int sockfd, char *data);
void close_handler();
void create_shared_memory();
void create_semaphore();
int P(int s, int n);
int V(int s, int n);

void rentSystem();

int main(int argc, char* argv[]){
    signal(SIGCHLD, zombie_handler); // SIGCHLD: child process terminated
    signal(SIGINT, sigint_handler); // SIGINT： Ctrl-C
    atexit(close_handler); // close socket when exit
    if(argc != 2){
        printf(" Usage: %s <Port>\n", argv[0]);
        return -1;
    }
    port = atoi(argv[1]);
    
    //create_shared_memory(); // Create shared memory
    //create_semaphore(); // Create semaphore
    /* Socket */
    struct sockaddr_in clientAddr;
    int client_len = sizeof(clientAddr);

    // 建立 socket, 並且取得 socket_fd
    sockfd = socket(PF_INET , SOCK_STREAM , 0); // Ipv4 TCP
    if (sockfd < 0) {
        printf("Fail to create a socket.\n");
    }
    // Address
    const struct sockaddr_in serverAddr = {
        .sin_family =AF_INET,             // Ipv4 (unsigned short int)
        .sin_addr.s_addr = INADDR_ANY,    // 沒有指定 ip address (struct in_addr)
        .sin_port = htons(port)          // 綁定 port 4444 (unsigned short int)
    };
    // Bind
    int yes = 1;
    setsockopt(sockfd, SOL_SOCKET, SO_REUSEADDR, &yes, sizeof(yes)); // Force using socket address already in use
    if (bind(sockfd, (const struct sockaddr *)&serverAddr, sizeof(serverAddr)) < 0) {
        printf("Bind socket failed!\n");
        perror("bind");
        close(sockfd);
        exit(-1);
    }
    // Listen
    if (listen(sockfd, 5) == -1) {
        printf("socket %d listen failed!\n", sockfd);
        perror("listen");
        close(sockfd);
        exit(-1);
    }
    printf("server [%s:%d] --- ready\n", 
        inet_ntoa(serverAddr.sin_addr), ntohs(serverAddr.sin_port));

    // Accept Connection
    while(1){
        // Accept Connection
        reply_sockfd = accept(sockfd, (struct sockaddr *)&clientAddr, &client_len);
        printf("client [%s:%d] --- connect\n",
                inet_ntoa(clientAddr.sin_addr), ntohs(clientAddr.sin_port));
        child_pid = fork();
        if (child_pid == 0) {// child process
            rentSystem();
            return 0;
        }
        
    }
    return 0;
}

void rentSystem(){
    char buffer[BUFFER_SIZE];
    member_info_t new;
    while(1){
        recv_data(reply_sockfd, buffer);
        if(strlen(buffer) == 0){
            printf("Client disconnected.\n");
            return;
        }
        sscanf(buffer, "%s %s %s %s\n", new.name, new.phone, new.email, new.id);
        printf("[NEW]\n Name: %s\n Phone: %s\n Email: %s\n ID: %s\n", new.name, new.phone, new.email, new.id);

        send_data(reply_sockfd,"received\n");
    }
}


// SIGINT： Ctrl-C
void sigint_handler(int signum) {
    printf("\n Received interrupt signal (Ctrl-C). \nExiting program safely...\n");
    exit(0);
}
// SIGCHLD: child process terminated
void zombie_handler(int signum) {
    while (waitpid(-1, NULL, WNOHANG) > 0);
}
// close socket, shared memory, semaphore
void close_handler(){
    // close socket
    if(sockfd>=0){
        if(close(sockfd)==0){
            printf("Socket %d closed.\n", sockfd);
        }else{
            perror("Failed to close socket");
        }
        sockfd = -1;
    }
    if(reply_sockfd>=0){
        if(close(reply_sockfd)==0){
            printf("Socket %d closed.\n", reply_sockfd);
        }else{
            perror("Failed to close socket");
        }
        reply_sockfd = -1;
    }
    printf(" All Socket closed.\n");

    // if(child_pid&timer_pid){ // parent process
    //     // remove shared memory
    //     if (shm_id >= 0){
    //         if(shmctl(shm_id, IPC_RMID, NULL) >=0 ){
    //             printf("Removed shared memory %d\n", shm_id);
    //         }else{
    //             perror("Failed to remove shared memory");
    //         }
    //         shm_id = -1;
    //     }
    //     // remove semaphore
    //     if (sem_id >= 0){
    //         if (semctl(sem_id, 0, IPC_RMID, 0) >= 0){
    //             printf("Removed semaphore %d\n", sem_id);
    //         }else{
    //             perror("Failed to remove semaphore");
    //         }
    //         sem_id = -1;
    //     }
    //     printf("Parent process %d closed.\n", getpid());
    // }else{
    //     printf("Child process %d closed.\n", getpid());
    // }
    // printf("\n");
}

// socket send data
void send_data(int sockfd, char *data) {
    if (write(sockfd, data, BUFFER_SIZE) < 0) {
        perror("write");
        exit(-1);
    }
    printf("Send data: %s", data);
}

// socket receive data
void recv_data(int sockfd, char *data) {
    data[0] = '\0';
    if (read(sockfd, data, BUFFER_SIZE) < 0) {
        perror("read");
        exit(-1);
    }
    printf("Receive data: %s", data);
}

// deliverySystem main
// void deliverySystem(){

//     char buffer[BUFFER_SIZE];
//     char cmd1[20], cmd2[20], cmd3[20];

//     while(1){
//         recv_data(reply_sockfd, buffer);
//         if(strlen(buffer) == 0){
//             printf("Client %d disconnected.\n",order_count);
//             return;
//         }
//         cmd1[0] = '\0'; // shop, order, cancel, confirm
//         cmd2[0] = '\0'; // food name
//         cmd3[0] = '\0'; // quantity
//         sscanf(buffer, "%s %s %s\n", cmd1, cmd2, cmd3);
//         //printf("%s %s %s\n", cmd1, cmd2, cmd3);
//         if(strcmp(cmd1, "shop") == 0 && strcmp(cmd2, "list") == 0){
//             show_shop_list();
//         } else if(strcmp(cmd1, "order") == 0){
//             order(cmd2, cmd3);
//         } else if(strcmp(cmd1, "cancel") == 0){
//             init_cart();
//             return;
//         } else if(strcmp(cmd1, "confirm") == 0){
//             if(cart.name[0] == '\0'){
//                 send_data(reply_sockfd, "Please order some meals\n");
//             } else{
//                 confirm();
//                 init_cart();
//                 return;
//             }
//         } else {
//             printf("[%d]Invalid option. %s %s %s\n", order_count, cmd1, cmd2, cmd3);
//             continue;
//         }
//     }
// }

// void create_shared_memory(){
//     // Shared Memory
//     if((shm_id = shmget(IPC_PRIVATE, shm_size, IPC_CREAT | 0666)) < 0){
//         perror("shmget");
//         exit(-1);
//     }
//     /* attach shared memory */ 
//     if((shm_ptr = shmat(shm_id, NULL, 0)) == (int*) -1){
//         perror("shmat");
//         exit(-1);
//     }
// }

// void create_semaphore(){
//     // Semaphore
//     // create NUM_COURIER semaphores
//     if((sem_id = semget(IPC_PRIVATE, NUM_COURIER, IPC_CREAT | 0666)) < 0){
//         perror("semget");
//         exit(-1);
//     }
//     // set semaphore value to 1
//     unsigned short sem_val[NUM_COURIER];
//     for(int i=0;i<NUM_COURIER;i++){
//         sem_val[i] = 1;
//     }
//     if(semctl(sem_id, 0, SETALL, sem_val) < 0){
//         perror("semctl");
//         exit(-1);
//     }
// }


/* P () - returns 0 if OK; -1 if there was a problem */ 
int P (int s,int n)  { 
    struct sembuf sop;  /* the operation parameters */ 
    sop.sem_num =  n;   /* access the n-th sem in the array */ 
    sop.sem_op  = -1;   /* wait..*/ 
    sop.sem_flg =  0;   /* no special options needed */ 
    
    if (semop (s, &sop, 1) < 0) {  
        fprintf(stderr,"P(): semop failed: %s\n",strerror(errno)); 
        return -1; 
    } else { 
        return 0; 
    } 
}

/* V() - returns 0 if OK; -1 if there was a problem */ 
int V(int s, int n) { 
    struct sembuf sop; /* the operation parameters */ 
    sop.sem_num =  n;   /* access the n-th sem in the array */ 
    sop.sem_op  =  1; /* signal */ 
    sop.sem_flg =  0; /* no special options needed */ 
    
    if (semop(s, &sop, 1) < 0) {  
        fprintf(stderr,"V(): semop failed: %s\n",strerror(errno)); 
        return -1; 
    } else { 
        return 0; 
    } 
}