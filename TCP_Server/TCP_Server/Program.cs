using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace TCP_Server
{
    class Program
    {
        static void Main(string[] args)
        {
            const int port = 5000;
            TcpListener server = null;

            try
            {
                server = new TcpListener(IPAddress.Any, port);
                server.Start();
                Console.WriteLine($"Server started on port {port}...");

                while (true)
                {
                    Console.WriteLine("Waiting for a connection...");
                    TcpClient client = server.AcceptTcpClient();
                    Console.WriteLine("Client connected!");

                    ThreadPool.QueueUserWorkItem(ClientHandler, client);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                server?.Stop();
            }
        }

        static void ClientHandler(object obj)
        {
            var client = (TcpClient)obj;

            try
            {
                var stream = client.GetStream();
                var buffer = new byte[1024];
                int bytesRead;

                while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    string received = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Console.WriteLine($"Received: {received}");

                    var data = ParseData(received);
                    if (data != null)
                    {
                        Console.WriteLine($"Parsed Data - Name: {data.Name}, Phone: {data.Phone}, Email: {data.Email}, ID: {data.ID}");
                        SaveToCsv(data);
                    }

                    byte[] dataToSend = Encoding.UTF8.GetBytes("Data saved to CSV");
                    stream.Write(dataToSend, 0, dataToSend.Length);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Client error: {ex.Message}");
            }
            finally
            {
                client.Close();
            }
        }

        static ClientData ParseData(string received)
        {
            try
            {
                var parts = received.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4)
                {
                    return new ClientData
                    {
                        Name = parts[0],
                        Phone = parts[1],
                        Email = parts[2],
                        ID = parts[3],
                        Timestamp = DateTime.Now // 記錄當前時間
                    };
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Parse error: {ex.Message}");
            }

            return null;
        }

        static void SaveToCsv(ClientData data)
        {
            string filePath = "ClientData.csv";

            // 檢查檔案是否存在
            bool fileExists = File.Exists(filePath);

            using (var writer = new StreamWriter(filePath, append: true))
            {
                if (!fileExists)
                {
                    // 新檔案時寫入標題
                    writer.WriteLine("Name,Phone,Email,ID,Timestamp"); // 標題
                }
            }

            // 格式化時間戳，使用標準的日期時間格式
            string formattedTimestamp = data.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");

            // 寫入資料
            using (var writer = new StreamWriter(filePath, true))
            {
                writer.WriteLine($"{data.Name},{data.Phone},{data.Email},{data.ID},{formattedTimestamp}");

                Console.WriteLine("Data saved to CSV.");
            }
        }
    }

    class ClientData
    {
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string ID { get; set; }
        public DateTime Timestamp { get; set; }  
    }
}
