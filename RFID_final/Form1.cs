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

namespace RFID_final
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            groupBox1.Show();
            tabControl1.Visible =false;
        }
        private SerialPort _serialport = null;
        private Thread t;
        // 設定伺服器的 IP 和 Port
        string serverIp = "140.113.13.197"; // 本地測試
        int serverPort = 5000; // 伺服器監聽的 Port


        private void Form1_Load(object sender, EventArgs e)
        {
            string[] serialitems = SerialPort.GetPortNames();
            comboBox1.DataSource = serialitems;
            comboBox3.DataSource = serialitems;
            string[] baudrate_card = new string[] {"1200","2400","4800",
            "9600","19200","57600","115200"};
            string[] baudrate_bike = new string[] {"1200","2400","4800",
            "9600","19200","57600","115200"};
            comboBox2.DataSource = baudrate_card;
            comboBox4.DataSource = baudrate_bike;
        }

        private void process1_Exited(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {

        }

        private void button3_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void button5_Click(object sender, EventArgs e)
        {

            try
            {
                // 創建 TCP 客戶端並連接伺服器
                using (TcpClient client = new TcpClient(serverIp, serverPort))
                {
                    // 顯示連接成功的訊息
                    MessageBox.Show("連接成功！", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // 獲取網路流
                    NetworkStream stream = client.GetStream();

                    // 要發送的訊息
                    string messageToSend = "Hello, Server!";
                    byte[] dataToSend = Encoding.UTF8.GetBytes(messageToSend);

                    // 發送資料到伺服器
                    stream.Write(dataToSend, 0, dataToSend.Length);
                    MessageBox.Show($"已發送訊息：{messageToSend}");

                    // 接收伺服器的回應
                    byte[] dataReceived = new byte[1024];
                    int bytesRead = stream.Read(dataReceived, 0, dataReceived.Length);
                    string messageReceived = Encoding.UTF8.GetString(dataReceived, 0, bytesRead);

                    // 顯示接收到的訊息
                    MessageBox.Show($"接收到伺服器回應：{messageReceived}");
                }
            }
            catch (Exception ex)
            {
                // 處理錯誤並顯示錯誤訊息
                MessageBox.Show($"發生錯誤：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {

        }

        private void button6_Click(object sender, EventArgs e)
        {
            _serialport = new SerialPort(comboBox1.SelectedItem.ToString(),
            Convert.ToInt32(comboBox2.SelectedItem), Parity.None, 8, StopBits.One);
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void button6_Click_1(object sender, EventArgs e)
        {
            groupBox1.Hide();
            tabControl1.Visible = true;
        }

        private void label7_Click(object sender, EventArgs e)
        {

        }

        private void textBox4_TextChanged(object sender, EventArgs e)
        {

        }

        private void button7_Click(object sender, EventArgs e)
        {
            // 檢查 TextBox 是否為空
            string[] textBoxNames = { textBox1.Text, textBox3.Text, textBox4.Text, textBox5.Text };
            string[] errorMessages = { "請輸入姓名再發送！", "請輸入電話再發送！", "請輸入Email再發送！", "請輸入卡片再發送！" };
            // 使用 switch 判斷哪個 TextBox 為空
            for (int i = 0; i < textBoxNames.Length; i++)
            {
                switch (string.IsNullOrWhiteSpace(textBoxNames[i]))
                {
                    case true:
                        MessageBox.Show(errorMessages[i], "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                }
            }

            try
            {
                // 創建 TCP 客戶端並連接伺服器
                using (TcpClient client = new TcpClient(serverIp, serverPort))
                {
                    // 顯示連接成功的訊息
                    MessageBox.Show("連接成功！", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // 獲取網路流
                    NetworkStream stream = client.GetStream();

                    // 取得 TextBox1 中的文字並轉換為 byte[]
                    string messageToSend = textBox1.Text + " "                  //姓名
                                                            + textBox3.Text + " "               //電話
                                                            + textBox4.Text + " "               //Email
                                                            + textBox5.Text + "\n" ;           //卡片UID
                    byte[] dataToSend = Encoding.UTF8.GetBytes(messageToSend);

                    // 發送資料到伺服器
                    stream.Write(dataToSend, 0, dataToSend.Length);
                    MessageBox.Show($"已發送訊息：{messageToSend}");

                    // 接收伺服器的回應
                    byte[] dataReceived = new byte[1024];
                    int bytesRead = stream.Read(dataReceived, 0, dataReceived.Length);
                    string messageReceived = Encoding.UTF8.GetString(dataReceived, 0, bytesRead);

                    // 顯示接收到的訊息
                    MessageBox.Show($"接收到伺服器回應：{messageReceived}");
                }
            }
            catch (Exception ex)
            {
                // 處理錯誤並顯示錯誤訊息
                MessageBox.Show($"發生錯誤：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
    }
}
