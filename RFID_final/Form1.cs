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
        static SerialPort serialPort1; // 卡片用Port1
        static SerialPort serialPort2; // 車柱用Port2
        public Form1()
        {
            InitializeComponent();
            serialPort1 = new SerialPort();
            serialPort2 = new SerialPort();

            groupBox1.Show();
            tabControl1.Visible = false;
        }

        private Thread t;
        byte[] data = new byte[6];
        private PictureBox[] pictureBoxes = new PictureBox[4];  // 存放 4 個 PictureBox
        private bool[] isLend = { false, true, false, false };  // 用來追蹤每個 PictureBox 當前顯示的圖片狀態

        delegate void DisplayB(Byte data);
        delegate void DisplayS(String data);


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
            LoadImageToPictureBox(pictureBox1, "bike.png");
            LoadImageToPictureBox(pictureBox2, "dock.png");
            LoadImageToPictureBox(pictureBox3, "bike.png");
            LoadImageToPictureBox(pictureBox4, "bike.png");

        }

        private void button6_Click_1(object sender, EventArgs e)
        {
            try
            {
                if (comboBox1.Text == "" || comboBox3.Text == "")
                {
                    textBox6.Text = "Please select port settings";
                }
                else
                {
                    serialPort1.PortName = comboBox1.Text;
                    serialPort1.BaudRate = Convert.ToInt32(comboBox2.Text);
                    serialPort1.Open();

                    serialPort2.PortName = comboBox3.Text;
                    serialPort2.BaudRate = Convert.ToInt32(comboBox2.Text);
                    serialPort2.Open();

                    button6.Enabled = false;
                    textBox6.Text = "";

                }
                groupBox1.Hide();

                tabControl1.Visible = true;

            }
            catch (UnauthorizedAccessException)
            {
                textBox6.Text = "UnauthorizedAccessException";
            }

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
                                                            + textBox5.Text + "\n";           //卡片UID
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

        private void progressBar1_Click(object sender, EventArgs e)
        {

        }

        private void label16_Click(object sender, EventArgs e)
        {

        }

        private void button5_Click(object sender, EventArgs e)
        {
            textBox2.Clear();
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
                textBox2.Text += data.ToString() + Environment.NewLine;
            }
        }
        private void DisplayString(String data)
        {
            if (this.InvokeRequired)
            {
                DisplayS d = new DisplayS(DisplayString);
                this.Invoke(d, new Object[] { data });
            }
            else
            {
                textBox2.Text += data + Environment.NewLine;
                textBox2.SelectionStart = textBox1.Text.Length;
                textBox2.ScrollToCaret();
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
                    MessageBox.Show("圖片不存在，請確認路徑！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                // 處理錯誤並顯示錯誤訊息
                MessageBox.Show($"發生錯誤：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button1_Click_1(object sender, EventArgs e)  //模擬Channel觸發
        {
            ToggleImageForPictureBox(pictureBox1, 1);
        }
        private void button2_Click(object sender, EventArgs e) 
        {
            ToggleImageForPictureBox(pictureBox2, 2);
        }
        private void button3_Click(object sender, EventArgs e)
        {
            ToggleImageForPictureBox(pictureBox3, 3);
        }
        private void button4_Click_1(object sender, EventArgs e)
        {
            ToggleImageForPictureBox(pictureBox4, 4);
        }

        private void ToggleImageForPictureBox(PictureBox pictureBox, int dockNumber)
        {
            if (isLend[dockNumber-1])
            {
                LoadImageToPictureBox(pictureBox, "bike.png");
                DisplayString("車柱" + dockNumber+ " 已成功還車!  " +"\r\n"
                                        +"還車時間: " +DateTime.Now.ToString()+"\r\n");
                MessageBox.Show("請感應交通卡","歸還成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                LoadImageToPictureBox(pictureBox, "dock.png");
                DisplayString("車柱" + dockNumber+" 已成功借出!  "+ "\r\n"   
                                        + "借用時間: " + DateTime.Now.ToString() + "\r\n");
                MessageBox.Show("請取回交通卡", "借車成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            // 切換布林值，讓下一次顯示另一張圖片
            isLend[dockNumber-1] = !isLend[dockNumber-1];
        }

        private void button8_Click(object sender, EventArgs e)
        {
            textBox2.Clear();
            textBox6.Clear();
            button6.Enabled = true;
            groupBox1.Show();
            tabControl1.Visible = false;
        }
    }
}

