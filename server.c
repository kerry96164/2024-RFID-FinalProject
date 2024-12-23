#include <stdio.h>
#include <winsock2.h>

#pragma comment(lib, "ws2_32.lib")  // 確保鏈接 Winsock 函式庫

#define PORT 8080
#define BUFFER_SIZE 1024

int main() {
    WSADATA wsaData;
    SOCKET serverSocket, clientSocket;
    struct sockaddr_in serverAddr, clientAddr;
    int clientAddrSize = sizeof(clientAddr);
    char buffer[BUFFER_SIZE];

    // 初始化Winsock
    if (WSAStartup(MAKEWORD(2, 2), &wsaData) != 0) {
        printf("Winsock 初始化失敗\n");
        return 1;
    }

    // 創建伺服器Socket
    serverSocket = socket(AF_INET, SOCK_STREAM, 0);
    if (serverSocket == INVALID_SOCKET) {
        printf("無法創建伺服器Socket\n");
        WSACleanup();
        return 1;
    }

    // 設定伺服器地址
    serverAddr.sin_family = AF_INET;
    serverAddr.sin_addr.s_addr = INADDR_ANY;
    serverAddr.sin_port = htons(PORT);

    // 綁定Socket
    if (bind(serverSocket, (struct sockaddr *)&serverAddr, sizeof(serverAddr)) == SOCKET_ERROR) {
        printf("綁定失敗\n");
        closesocket(serverSocket);
        WSACleanup();
        return 1;
    }

    // 開始監聽
    if (listen(serverSocket, 3) == SOCKET_ERROR) {
        printf("監聽失敗\n");
        closesocket(serverSocket);
        WSACleanup();
        return 1;
    }

    printf("伺服器正在運行，等待客戶端連接...\n");

    // 等待並接受客戶端連接
    clientSocket = accept(serverSocket, (struct sockaddr *)&clientAddr, &clientAddrSize);
    if (clientSocket == INVALID_SOCKET) {
        printf("接受連接失敗\n");
        closesocket(serverSocket);
        WSACleanup();
        return 1;
    }

    printf("客戶端已連接，等待訊息...\n");

    // 接收來自客戶端的訊息
    int bytesReceived;
    while ((bytesReceived = recv(clientSocket, buffer, sizeof(buffer), 0)) > 0) {
        buffer[bytesReceived] = '\0';  // 加上結尾符號
        printf("接收到訊息: %s\n", buffer);

        // 回傳訊息給客戶端
        send(clientSocket, buffer, bytesReceived, 0);
    }

    if (bytesReceived == 0) {
        printf("客戶端已關閉連接\n");
    } else if (bytesReceived == SOCKET_ERROR) {
        printf("接收訊息失敗\n");
    }

    // 關閉連接
    closesocket(clientSocket);
    closesocket(serverSocket);

    // 清理 Winsock
    WSACleanup();

    return 0;
}
