using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO.Ports;
using System.Threading;
using System.Net.Sockets;
using System.IO;


namespace RFID_final
{
    public partial class Form1 : Form
    {
        private delegate void delegateStation_Update();
        public Form1()
        {
            InitializeComponent();
        }
        private Thread thread;
        static SerialPort serialPort_card; // 卡片用Port1
        static SerialPort serialPort_bike; // 車柱用Port2
        static byte[] station_id = new byte[2]; // 站點ID
        static byte[] uid_bytes = new byte[4];
        static byte[] data_bytes = new byte[4]; //卡片ID
        static string station_Name;
        static byte[][] stasion_id_list =
        {
            new byte[] { 0x0A, 0x01 }, // 交大A站
            new byte[] { 0x0B, 0x02 }, // 交大B站
            new byte[] { 0x0C, 0x03 }, // 交大C站
            new byte[] { 0x0D, 0x04 }  // 交大D站
        };

        static bool[] hasBike_list = { false, true, true, false };  // 用來追蹤每個 PictureBox 當前顯示的圖片狀態

        static byte[][] hasBikeID_list =
        {
            new byte[3],
            new byte[3] { 0xF0, 0x13, 0x00 },
            new byte[3] { 0xF0, 0x0F, 0x00 },
            new byte[3]
        };
        string[] station_name_list = new string[] { "交大A站", "交大B站", "交大C站", "交大D站" };
        static byte[][] bikeID_list =
        {
            new byte[3] { 0xF0, 0x13, 0x00 },
            new byte[3] { 0xF0, 0x13, 0x00 },
            new byte[3] { 0xF0, 0x0F, 0x00 },
            new byte[3] { 0xF0, 0x1B, 0x00 }
        };

        delegate void DisplayB(Byte data);
        delegate void DisplayS(String data);


        // 設定伺服器的 IP 和 Port
        string serverIp = "127.0.0.1"; // 本地測試
        // string serverIp = "140.113.13.197"; // kerry IP
        int serverPort = 5000; // 伺服器監聽的 Port

        private void Form1_Load(object sender, EventArgs e)
        {
            comboBox_Station.DataSource = station_name_list;
            serialPort_card = new SerialPort();
            serialPort_bike = new SerialPort();
            //groupBox_Station_Setting.Hide();
            //tabControl_Main.Visible = true;
            groupBox_Station_Setting.Show();
            tabControl_Main.Visible = false;
            string[] serialitems_card = SerialPort.GetPortNames();
            string[] serialitems_bike = SerialPort.GetPortNames();
            comboBox_Card_Port.DataSource = serialitems_card;
            comboBox_Bike_Port.DataSource = serialitems_bike;
            string[] baudrate_card = new string[] {"1200","2400","4800",
            "9600","19200","57600","115200"};
            string[] baudrate_bike = new string[] {"1200","2400","4800",
            "9600","19200","57600","115200"};
            comboBox_Card_BaudRate.DataSource = baudrate_card;
            comboBox_Bike_BaudRate.DataSource = baudrate_bike;
            comboBox_Card_BaudRate.SelectedItem = "19200";   // 友鵬預設
            comboBox_Bike_BaudRate.SelectedItem = "115200";  // CC2530 baudrate
            Station_Update(); // 更新車柱圖片及按鈕文字
        }

        // 站點設定
        private void Button_Station_Setting_Click(object sender, EventArgs e)
        {
            if (comboBox_Card_Port.Text == "" || comboBox_Bike_Port.Text == "")
            {
                textBox_Station_Setting.Text = "Please select Port settings";
            }
            else
            {
                try
                {
                    serialPort_card.PortName = comboBox_Card_Port.Text;
                    serialPort_card.BaudRate = Convert.ToInt32(comboBox_Card_BaudRate.Text);
                    serialPort_card.ReadTimeout = 2000;
                    serialPort_card.Open();
                }
                catch (Exception ex)
                {
                    textBox_Station_Setting.Text = "Card Port 未找到 或 正在使用 " + string.Format("問題是{0}", ex.ToString());
                    return;
                }
                try
                {
                    serialPort_bike.PortName = comboBox_Bike_Port.Text;
                    serialPort_bike.BaudRate = Convert.ToInt32(comboBox_Bike_BaudRate.Text);
                    //serialPort_bike.ReadTimeout = 2000;
                    serialPort_bike.Open();
                }
                catch (Exception ex)
                {
                    textBox_Station_Setting.Text = "Bike Port 未找到 或 正在使用" + string.Format("問題是{0}", ex.ToString());
                    serialPort_card.Close();
                    return;
                }
                // Setting Success
                button_Station_Setting.Enabled = false;
                label_Station_Name.Text = comboBox_Station.Text;
                station_id = stasion_id_list[comboBox_Station.SelectedIndex];
                tabControl_Main.SelectedIndex = 1;//借還車
                groupBox_Station_Setting.Hide();
                tabControl_Main.Visible = true;
                station_Name = comboBox_Station.Text;
                startThread();
                System.Console.WriteLine("START\n");
            }
        }
        private void startThread()
        {
            thread = new Thread(doBikeReceive);
            thread.IsBackground = true;
            if (!serialPort_bike.IsOpen)
            {
                serialPort_bike.Open();
            }
            serialPort_bike.DiscardInBuffer();
            serialPort_bike.DiscardOutBuffer();
            thread.Start();
            System.Console.WriteLine("Thread Start\n");
        }

        private void stopThread()
        {
            
            if (serialPort_bike.IsOpen)
            {
                serialPort_bike.Close();
            }
            thread.Abort();
            System.Console.WriteLine("Thread Stop\n");
        }


        private void doBikeReceive()
        {
            try
            {
                byte[] data_buf = new byte[6];
                byte[] bikeID = new byte[3];
                byte dockIndex;

                while (true)
                {
                    System.Console.WriteLine("檢測車柱");

                    // START    CH  TagID       End
                    // AA       03  F0 1F 02    BB
                    while(data_buf[0] != 0xAA)
                    {
                        data_buf[0] = Convert.ToByte(serialPort_bike.ReadByte());
                    }
                    for (int i = 1; i < 6; i++)
                    {
                        data_buf[i] = Convert.ToByte(serialPort_bike.ReadByte());
                        System.Console.WriteLine(i);
                        System.Console.WriteLine(Convert.ToString(data_buf[i]));
                    }

                    if (data_buf[0] == 0xAA)
                    {
                        System.Console.WriteLine(BitConverter.ToString(data_buf));
                        dockIndex = data_buf[1];
                        Array.Copy(data_buf, 2, bikeID, 0, 3);
                        if (CompareBikeId(bikeID) == -1)
                        {
                            System.Console.WriteLine("錯誤車號");
                            continue;
                        }

                        string text = "車柱" + Convert.ToString(dockIndex)
                                    + " " + BitConverter.ToString(bikeID);
                        DisplayString_RentLog(text);
                        System.Console.WriteLine(text);
                        switch (dockIndex)
                        {
                            case 0x01:
                                bikeDetected(1, bikeID);
                                break;
                            case 0x02:
                                bikeDetected(2, bikeID);
                                break;
                            case 0x03:
                                bikeDetected(3, bikeID);
                                break;
                            case 0x04:
                                bikeDetected(4, bikeID);
                                break;
                            default:
                                continue;
                        }
                        return;
                    }
                    else
                    {
                        serialPort_bike.DiscardInBuffer();
                        serialPort_bike.DiscardOutBuffer();
                    }
                }
            }

            catch (ThreadAbortException)
            {
                System.Console.WriteLine("ThreadAbortException");
                return;
            }

            catch (Exception ex)
            {
                System.Console.WriteLine(string.Format("問題是{0}", ex.ToString()));
                return;
            }
        }
        

        //送出註冊
        private void Button_SignUp_Confirm_Click(object sender, EventArgs e)
        {
            // 檢查 TextBox 是否為空
            string[] textBoxNames = { textBox_SignUp_Name.Text, textBox_SignUp_Phone.Text, textBox_SignUp_Email.Text};
            string[] errorMessages = { "請輸入姓名！", "請輸入電話！", "請輸入Email！"};
            // 依序檢查所有 TextBox 是否為空
            for (int i = 0; i < textBoxNames.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(textBoxNames[i])) {
                    AutoClosingMessageBox.Show(errorMessages[i], "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                    return;
                }
            }
            
            
            // 讀取UID
            byte[] uid_bytes = new byte[4];
            if (Read_Card_Uid(ref uid_bytes) != 0) {
                AutoClosingMessageBox.Show("請將卡片放置於感應區", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                return;
            }
            byte[] data_bytes = new byte[4];

            if (Read_Card_Block(0, ref data_bytes) != 0)
            {
                AutoClosingMessageBox.Show("卡片讀取失敗", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return;
            }
            else if (data_bytes[0] == 0xFF) { //已註冊
                AutoClosingMessageBox.Show("此卡片已註冊", "註冊資訊", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
            }
            else { //未註冊
                byte[] send_bytes = new byte[4] {0xFF, 0x00, 0x00, 0x00 };
                if (Write_Card_Block(0, send_bytes) != 0) {
                    AutoClosingMessageBox.Show("註冊失敗(Write Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                }
                else {
                    string message = "[註冊成功]\n\n"
                                   + "姓名：" + textBox_SignUp_Name.Text + "\n"      //姓名
                                   + "電話：" + textBox_SignUp_Phone.Text + "\n"      //電話
                                   + "Email：" + textBox_SignUp_Email.Text + "\n"      //Email
                                   + "卡片UID：" + BitConverter.ToString(uid_bytes) + "\n";   //卡片UID
                    AutoClosingMessageBox.Show(message, "註冊資訊", MessageBoxButtons.OK, MessageBoxIcon.Information, 10000);
                    
                    // 發送註冊資料給Server
                    string messageToSend = textBox_SignUp_Name.Text + " "      //姓名
                     + textBox_SignUp_Phone.Text + " "      //電話
                     + textBox_SignUp_Email.Text + " "      //Email
                     + BitConverter.ToString(uid_bytes);   //卡片UID
                    Send_to_server(messageToSend);
                }
            }
            // 已註冊 或 完成註冊
            textBox_SignUp_Name.Text = "";
            textBox_SignUp_Phone.Text = "";
            textBox_SignUp_Email.Text = "";
            tabControl_Main.SelectedIndex = 1;
            startThread();
        }

        private int Read_Card_Uid(ref byte[] uid_bytes) {
            byte[] command = new byte[2];       //傳送TagID指令buffer
            byte[] rec_buf = new byte[16];        //接收回傳訊息的buf

            command[0] = 0x1B;
            command[1] = 0x49; // I
            
            int maxRetry = 5;  // 設定最大重試次數
            for (int attempt = 0; attempt < maxRetry; attempt++)
            {
                Card_Serial_ctrl(command, 2, ref rec_buf, 16);

                if (rec_buf[2] == 0x0F)
                {
                    Array.Copy(rec_buf, 3, uid_bytes, 0, 4);
                    return 0;
                }
            }

            // 重試達到最大次數後仍然失敗，返回錯誤碼
            return -1;  // 讀取失敗
        }

        private int Read_Card_Block(int index, ref byte[] buffer_bytes)
        {
            byte[] command = new byte[3];       //傳送TagID指令buffer
            byte[] rec_buf = new byte[7];        //接收回傳訊息的buf

            command[0] = 0x1B;
            command[1] = 0x52; // R
            command[2] = Convert.ToByte(index);

            int maxRetry = 5;  // 設定最大重試次數
            for (int attempt = 0; attempt < maxRetry; attempt++)
            {
                Card_Serial_ctrl(command, 3, ref rec_buf, 7);

                if (rec_buf[2] == 0x00)  // 成功讀取
                {
                    // 成功後將資料從 rec_buf 複製到 buffer_bytes
                    Array.Copy(rec_buf, 3, buffer_bytes, 0, 4);
                    return 0;  // 成功
                }
            }

            // 重試達到最大次數後仍然失敗，返回錯誤碼
            return -1;  // 讀取失敗
        }

        private int Write_Card_Block(int index, byte[] send_bytes)
        {
            byte[] command = new byte[7];       //傳送TagID指令buffer
            byte[] rec_buf = new byte[7];        //接收回傳訊息的buf
            //byte[] fail_byte = new byte[] { 0x1B, 0x05, 0x46 ,0x6E, 0x69, 0x6C, 0x21 };
            //byte[] done_byte = new byte[] { 0x1B, 0x05, 0x44, 0x6F, 0x6E, 0x65, 0x21 };

            command[0] = 0x1B;
            command[1] = 0x57; // W
            command[2] = Convert.ToByte(index);
            Array.Copy(send_bytes, 0, command, 3, 4);

            int maxRetry = 5; // 設定最大重試次數
            for (int attempt = 0; attempt < maxRetry; attempt++)
            {
                Card_Serial_ctrl(command, 7, ref rec_buf, 7);

                if (BitConverter.ToString(rec_buf) == "1B-05-44-6F-6E-65-21") // Done!
                {
                    return 0; // 成功
                }
            }
            return -1; // 重試次數已達上限，回傳錯誤
        }

        private int Card_Serial_ctrl(byte[] send_buffer, int send_len, ref byte[] recv_buffer, int recv_len) {
            Thread.Sleep(100);
            // 傳送指令
            serialPort_card.DiscardInBuffer();
            serialPort_card.DiscardOutBuffer();
            serialPort_card.Write(send_buffer, 0, send_len);
            Console.WriteLine("Send to Card: " + BitConverter.ToString(send_buffer));
            Thread.Sleep(500);
            // 接收Ack
            try
            {
                serialPort_card.Read(recv_buffer, 0, recv_len); // Read result
                Console.WriteLine("Read from Card: " + BitConverter.ToString(recv_buffer));
            }
            catch (TimeoutException)
            {
                Console.WriteLine("讀取超時！");
                return -1;
            }
            return 0;
        }
        // Clear TextBox
        private void Button_Clear_Click(object sender, EventArgs e)
        {
            if (textBox_RentLog.Text == "setting") 
            {
                StationSetting();
            }else if(textBox_RentLog.Text == "resetcard")
            {
                ResetCard(0);
                textBox_RentLog.Text = "Card Reset Done!";
            }
            textBox_RentLog.Clear();
        }
        private void DisplayByte(Byte data)
        {
            if (this.InvokeRequired)
            {
                DisplayB d = new DisplayB(DisplayByte);
                this.Invoke(d, new Object[] { data });
            }
            else
            {
                textBox_RentLog.Text += data.ToString() + Environment.NewLine;
            }
        }
        private void DisplayString_RentLog(String data)
        {
            if (this.InvokeRequired)
            {
                DisplayS d = new DisplayS(DisplayString_RentLog);
                this.Invoke(d, new Object[] { data });
            }
            else
            {
                textBox_RentLog.Text += data + Environment.NewLine;
                textBox_RentLog.SelectionStart = textBox_RentLog.Text.Length;
                textBox_RentLog.ScrollToCaret();
            }
        }

        // 依照isLend初始化
        private void Station_Update()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(Station_Update));
            }
            else
            {
                Button[] button_list = { button_Dock_1, button_Dock_2, button_Dock_3, button_Dock_4 };
                PictureBox[] picture_list = { pictureBox_Dock_1, pictureBox_Dock_2, pictureBox_Dock_3, pictureBox_Dock_4 };
                for (int i = 0; i < 4; i++)
                {
                    if (hasBike_list[i])
                    {
                        LoadImageToPictureBox(picture_list[i], "bike.png");
                        //button_list[i].Text = "租借";
                        button_list[i].Enabled = true;
                    }
                    else
                    {
                        LoadImageToPictureBox(picture_list[i], "dock.png");
                        //button_list[i].Text = "歸還";
                        button_list[i].Enabled = false;
                    }
                }
            }
        }

        public void LoadImageToPictureBox(PictureBox pictureBox, string imageName)
        {
            try
            {
                // 取得圖片路徑，這裡假設圖片在專案根目錄的 "picture" 資料夾下
                string imagePath = Path.Combine(Application.StartupPath, "..", "..", "..", "picture", imageName);

                // 確認圖片檔案是否存在
                if (File.Exists(imagePath))
                {
                    // 加載圖片並顯示到 PictureBox
                    pictureBox.Image = Image.FromFile(imagePath);
                    pictureBox.SizeMode = PictureBoxSizeMode.Zoom; // 按比例縮放顯示
                }
                else
                {
                    Console.WriteLine("圖片不存在，請確認路徑！");
                    //MessageBox.Show("圖片不存在，請確認路徑！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                // 處理錯誤並顯示錯誤訊息
                Console.WriteLine($"發生錯誤：{ex.Message}");
                //MessageBox.Show($"發生錯誤：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //模擬Channel觸發
        private void Button_Dock_1_Click(object sender, EventArgs e)
        {
            byte[] bike_id = new byte[3];
            //Get_Fake_Bike_Id(ref bike_id);
            bike_id = hasBikeID_list[0];
            bikeDetected(1, bike_id);
        }
        private void Button_Dock_2_Click(object sender, EventArgs e) 
        {
            byte[] bike_id = new byte[3];
            //Get_Fake_Bike_Id(ref bike_id);
            bike_id = hasBikeID_list[1];
            bikeDetected(2, bike_id);
        }
        private void Button_Dock_3_Click(object sender, EventArgs e)
        {
            byte[] bike_id = new byte[3];
            //Get_Fake_Bike_Id(ref bike_id);
            bike_id = hasBikeID_list[2];
            bikeDetected(3, bike_id);
        }
        private void Button_Dock_4_Click(object sender, EventArgs e)
        {
            byte[] bike_id = new byte[3];
            //Get_Fake_Bike_Id(ref bike_id);
            bike_id = hasBikeID_list[3];
            bikeDetected(4, bike_id);
        }

        private void bikeDetected(int dockNumber, byte[] bike_id)
        {
            //tabControl_Main.SelectedIndex = 1;
            MessageBox.Show("請將卡片置於感應區", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (hasBike_list[dockNumber-1])
            {
                if (Rent_bike(bike_id, dockNumber) == 0)
                {
                    DisplayString_RentLog("車柱" + dockNumber + " 已成功借出!  " + "\r\n"
                            + "借用時間: " + DateTime.Now.ToString() + "\r\n");
                    MessageBox.Show("借車成功\n請取回卡片及車輛", "借車成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    hasBike_list[dockNumber - 1] = false;
                }
            }
            else
            {
                if (Return_bike(bike_id, dockNumber) == 0) 
                {
                    DisplayString_RentLog("車柱" + dockNumber + " 已成功還車!  " + "\r\n"
                                            + "還車時間: " + DateTime.Now.ToString() + "\r\n");
                    MessageBox.Show("歸還成功\n請取回卡片", "歸還成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    hasBike_list[dockNumber - 1] = true;
                }
            }
            Station_Update();
            startThread();
            return;
        }

        // 租借
        private int Rent_bike(byte[] bike_id, int dockNumber) 
        {
            DisplayString_RentLog("資料讀取中........" + "\r\n");
            byte[] data_bytes = new byte[4];
            // 確認卡片目前是否註冊
            if (Read_Card_Block(0, ref data_bytes) != 0)
            {
                AutoClosingMessageBox.Show("卡片讀取失敗", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }
            else if (data_bytes[0] != 0xFF)
            { // 未註冊
                AutoClosingMessageBox.Show("借車失敗\n卡片未註冊", "借車失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                return -1;
            }

            // 確認卡片目前是否借車
            Read_Card_Block(1, ref data_bytes);
            if (data_bytes[0] == 0xFF) {
                AutoClosingMessageBox.Show("借車失敗\n卡片借車中", "借車失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                return -1;
            }
            // 寫入資訊
            // Rent Status
            byte[] send_bytes = new byte[] { 0xFF, 0x00, 0x00, 0x00 };
            Array.Copy(bike_id, 0, send_bytes, 1, 3);
            if (Write_Card_Block(1, send_bytes) != 0)
            {
                AutoClosingMessageBox.Show("借車失敗(Write Status Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }
            // Station
            Array.Copy(bike_id, 0, send_bytes, 0, 2);
            Array.Copy(station_id, 0, send_bytes, 2, 2);
            if (Write_Card_Block(2, send_bytes) != 0)
            {
                AutoClosingMessageBox.Show("借車失敗(Write Bike ID & Station Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }

            // Time
            DateTime now =  DateTime.Now;
            int timestamp = (int)(now.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;
            byte[] rent_time_byte = BitConverter.GetBytes(timestamp);
            if (Write_Card_Block(3, rent_time_byte) != 0)
            {
                AutoClosingMessageBox.Show("借車失敗(Write Bike ID & Station Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }
            hasBikeID_list[dockNumber - 1] = new byte[3];
            return 0;
        }

        private int Return_bike(byte[] returnBike_id,int dockNumber)
        {
            DisplayString_RentLog("資料讀取中........" + "\r\n");
            byte[] data_bytes = new byte[4];
            byte[] cardBike_id = new byte[3];
            byte[] rentStation_id = new byte[2];
            byte[] rentTime_bytes = new byte[4];

            // 確認卡片目前是否註冊
            if (Read_Card_Block(0, ref data_bytes) != 0)
            {
                AutoClosingMessageBox.Show("卡片讀取失敗", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }
            else if (data_bytes[0] != 0xFF)
            { // 未註冊
                AutoClosingMessageBox.Show("還車失敗\n錯卡還車(未註冊)", "還車失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                return -1;
            }

            // 確認卡片目前是否借車
            Read_Card_Block(1, ref data_bytes);
            if (data_bytes[0] != 0xFF)
            {//未借車
                AutoClosingMessageBox.Show("還車失敗\n錯卡還車(未借車)", "還車失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning, 5000);
                return -1;
            }
            Array.Copy(data_bytes, 1, cardBike_id, 0, 3);

            // 讀取資訊
            // Station
            if (Read_Card_Block(2, ref data_bytes) != 0)
            {
                AutoClosingMessageBox.Show("還車失敗(Read Bike ID & Station Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }

            
            Array.Copy(data_bytes, 2, rentStation_id, 0, 2);

            if (BitConverter.ToString(returnBike_id) != BitConverter.ToString(cardBike_id))
            {
                AutoClosingMessageBox.Show("還車失敗\n錯卡還車(車號錯誤)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }
            int stationIndex = CompareStation(rentStation_id);
            string rentStation_Name;
            if (stationIndex != -1)
            {
                rentStation_Name = station_name_list[stationIndex];
            }
            else
            {
                rentStation_Name = "Unknow";
            }

            // Time
            DateTime now = DateTime.Now;
            int nowSec = (int)(now.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;

            if (Read_Card_Block(3, ref data_bytes) != 0)
            {
                AutoClosingMessageBox.Show("還車失敗(Read Time Error)", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                return -1;
            }

            Array.Copy(data_bytes, 0, rentTime_bytes, 0, 4);
            int rentTime_Sec = BitConverter.ToInt32(rentTime_bytes, 0);
            DateTime restoredDate = new DateTime(1970, 1, 1).AddSeconds(rentTime_Sec);
            TimeSpan duration = now - restoredDate; // 時間差 (還車時間 - 借車時間)
            ResetCard(1); //清除Block1以後的Block
            
            string message = "[還車成功]\n\n"
               + "借用車號：" + BitConverter.ToString(returnBike_id) + "\n"
               + "借車站點：" + rentStation_Name + "\n"
               + "借車時間：" + $"{restoredDate}" + "\n"
               + "↓\n"
               + "還車站點：" + station_Name + "\n"
               + "還車時間：" + $"{now}" + "\n\n"
               + "使用時長：" + $"{duration.Hours} 小時 {duration.Minutes} 分鐘";

            hasBikeID_list[dockNumber - 1] = returnBike_id;
            AutoClosingMessageBox.Show(message, "還車成功", MessageBoxButtons.OK, MessageBoxIcon.Information, 10000);

            return 0; 
        }

        private int Get_Fake_Bike_Id(ref byte[] bike_id)
        {
            bike_id = new byte[] { 0x11, 0x22, 0x33 };
            return 0;
        }

        static int CompareStation(byte[] rentStation_id)
        {
            for (int i = 0; i < stasion_id_list.Length; i++)
            {
                // 比對 rentStation_id 是否與 stasion_id_list[i] 相等
                if (rentStation_id.SequenceEqual(stasion_id_list[i]))
                {
                    return i; // 返回對應的索引
                }
            }
            return -1; // 找不到匹配的站點，返回 -1
        }

        static int CompareBikeId(byte[] bike_id)
        {
            for (int i = 0; i < bikeID_list.Length; i++)
            {
                // 比對 rentStation_id 是否與 stasion_id_list[i] 相等
                if (bike_id.SequenceEqual(bikeID_list[i]))
                {
                    return i; // 返回對應的索引
                }
            }
            return -1; // 找不到匹配的站點，返回 -1
        }

        void Send_to_server(string messageToSend) {
            // 還沒判斷是否成功
            // 把輸出換成 Console.WriteLine();
            try
            {
                // 創建 TCP 客戶端並連接伺服器
                using (TcpClient client = new TcpClient(serverIp, serverPort))
                {
                    // 顯示連接成功的訊息
                    Console.WriteLine("連接成功！", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);
                   //MessageBox.Show("連接成功！", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // 獲取網路流
                    NetworkStream stream = client.GetStream();

                    // 取得 TextBox1 中的文字並轉換為 byte[]
                    
                    byte[] dataToSend = Encoding.UTF8.GetBytes(messageToSend);

                    // 發送資料到伺服器
                    stream.Write(dataToSend, 0, dataToSend.Length);
                    Console.WriteLine($"已發送訊息：{messageToSend}");
                    //MessageBox.Show($"已發送訊息：{messageToSend}");

                    // 接收伺服器的回應
                    byte[] dataReceived = new byte[1024];
                    int bytesRead = stream.Read(dataReceived, 0, dataReceived.Length);
                    string messageReceived = Encoding.UTF8.GetString(dataReceived, 0, bytesRead);

                    // 顯示接收到的訊息
                    Console.WriteLine($"接收到伺服器回應：{messageReceived}");
                    //MessageBox.Show($"接收到伺服器回應：{messageReceived}");
                }
            }
            catch (Exception ex)
            {
                // 處理錯誤並顯示錯誤訊息
                Console.WriteLine($"發生錯誤：{ex.Message}");
                //MessageBox.Show($"發生錯誤：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        // 清除卡片
        private void Button_Unregister_Click(object sender, EventArgs e)
        {
            DisplayString_RentLog("資料讀取中........" + "\r\n");
            ResetCard(0);
            DisplayString_RentLog("Card Reset Done!" + "\r\n");
        }

        // 清除卡片Func
        private void ResetCard(int startBlock) {
            byte[] empty_block = new byte[4];
            for (int i = startBlock; i < 4; i++)
            {
                if (Write_Card_Block(i, empty_block) != 0)
                {
                    Console.WriteLine("Fail！");
                }
            }
        }
        // 顯示站點設定
        private void StationSetting()
        {
            stopThread();
            serialPort_bike.Dispose();
            serialPort_card.Dispose();
            serialPort_bike.Close();
            serialPort_card.Close();
            textBox_RentLog.Clear();
            textBox_Station_Setting.Clear();
            button_Station_Setting.Enabled = true;
            groupBox_Station_Setting.Show();
            tabControl_Main.Visible = false;
        }

        private void ComboBox_Card_Port_Click(object sender, EventArgs e)
        {
            string[] serialitems_card = SerialPort.GetPortNames();
            string[] serialitems_bike = SerialPort.GetPortNames();
            comboBox_Card_Port.DataSource = serialitems_card;
            comboBox_Bike_Port.DataSource = serialitems_bike;
        }
        private void ComboBox_Bike_Port_Click(object sender, EventArgs e)
        {
            string[] serialitems_card = SerialPort.GetPortNames();
            string[] serialitems_bike = SerialPort.GetPortNames();
            comboBox_Card_Port.DataSource = serialitems_card;
            comboBox_Bike_Port.DataSource = serialitems_bike;
        }

        // 偵測tab切換
        void tabControl1_Click(object sender, EventArgs e)
        {
            //TabPage current = (sender as TabControl).SelectedTab;
            if (tabControl_Main.SelectedIndex == 0)
            {
                //System.Console.WriteLine("F");
                stopThread();
            }
            else
            {
                //System.Console.WriteLine("T");
                startThread();
            }
        }

        private void button_ReadCard_Click(object sender, EventArgs e)
        {
            byte[] data_bytes = new byte[4];
            byte[] cardBike_id = new byte[3];
            byte[] rentStation_id = new byte[2];
            byte[] rentTime_bytes = new byte[4];
            string signUp = "已註冊";
            string rent = "未借車";

            DisplayString_RentLog("資料讀取中........" + "\r\n");

            // 確認卡片目前是否註冊
            if (Read_Card_Block(0, ref data_bytes) != 0)
            {
                //AutoClosingMessageBox.Show("卡片讀取失敗", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error, 5000);
                DisplayString_RentLog("[錯誤] 卡片讀取失敗" + "\r\n");
                return ;
            }
            else if (data_bytes[0] != 0xFF)
            { // 未註冊
                signUp = "未註冊";
            }

            // 確認卡片目前是否借車
            Read_Card_Block(1, ref data_bytes);
            if (data_bytes[0] == 0xFF)
            {//借車中
                Array.Copy(data_bytes, 1, cardBike_id, 0, 3);
                rent = "借車中 車號" + BitConverter.ToString(cardBike_id);
            }
            Array.Copy(data_bytes, 1, cardBike_id, 0, 3);


            string message = "[卡片狀態]\r\n"
                               + "註冊狀態：" + signUp + "\r\n"
                               + "借用狀態：" + rent + "\r\n";
            DisplayString_RentLog(message);
        }
    }

    // 自動關閉的MessageBox
    public class AutoClosingMessageBox
    {
        System.Threading.Timer _timeoutTimer;
        string _caption;
        AutoClosingMessageBox(string text, string caption, MessageBoxButtons messageBoxButtons, MessageBoxIcon messageBoxIcon , int timeout)
        {
            _caption = caption;
            _timeoutTimer = new System.Threading.Timer(OnTimerElapsed,
                null, timeout, System.Threading.Timeout.Infinite);
            using (_timeoutTimer)
                MessageBox.Show(text, caption, messageBoxButtons, messageBoxIcon);
        }
        public static void Show(string text, string caption, MessageBoxButtons messageBoxButtons, MessageBoxIcon messageBoxIcon, int timeout)
        {
            new AutoClosingMessageBox(text, caption, messageBoxButtons, messageBoxIcon, timeout);
        }
        void OnTimerElapsed(object state)
        {
            IntPtr mbWnd = FindWindow("#32770", _caption); // lpClassName is #32770 for MessageBox
            if (mbWnd != IntPtr.Zero)
                SendMessage(mbWnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            _timeoutTimer.Dispose();
        }
        const int WM_CLOSE = 0x0010;
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        static extern IntPtr SendMessage(IntPtr hWnd, UInt32 Msg, IntPtr wParam, IntPtr lParam);
    }
}
/*
 * Card
 * 64 個可儲存4 Byte 資料的 Block
 * Block\Byte	1			2			3			4
 * 0			註冊(00/FF)	
 * 1			借車(00/FF) 借車車號1B	借車車號2B  借車車號3B
 * 2			X       	X           借車站點1B	借車站點2B
 * 3			借車時間1B	借車時間1B	借車時間1B	借車時間1B
 * 
 * Bike ID
 * A1   F0 23 00
 * A2   F0 13 00
 * A3   F0 0F 00
 * A4   F0 1B 00 
 */