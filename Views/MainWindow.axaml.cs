using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace AvaloniaApplication2.Views
{
    public partial class MainWindow : Window
    {
        private TcpClient? client;          // TCP 客户端
        private NetworkStream? stream;      // 数据流

        public MainWindow()
        {
            InitializeComponent();
            // 按钮事件绑定
            ConnectBtn.Click += async (_, _) => await ConnectToServer();
            SendBtn.Click += async (_, _) => await SendMessage();
        }

        /// <summary>
        /// 连接 TCP 服务器
        /// </summary>
        private async Task ConnectToServer()
        {
            try
            {
                string ip = ServerIp.Text ?? "127.0.0.1";
                int port = int.Parse(ServerPort.Text ?? "5000");

                client = new TcpClient();
                await client.ConnectAsync(ip, port);
                stream = client.GetStream();

                ReceiveBox.Text += $"已连接到 {ip}:{port}\n";

                // 后台接收消息
                _ = Task.Run(ReceiveLoop);
            }
            catch (Exception ex)
            {
                ReceiveBox.Text += $"连接失败: {ex.Message}\n";
            }
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        private async Task SendMessage()
        {
            if (stream == null) return;

            string message = SendBox.Text ?? "";
            if (string.IsNullOrEmpty(message)) return;

            byte[] data = Encoding.UTF8.GetBytes(message);
            await stream.WriteAsync(data, 0, data.Length);

            ReceiveBox.Text += $"我: {message}\n";
            SendBox.Text = "";
        }

        /// <summary>
        /// 接收服务器消息循环
        /// </summary>
        private async Task ReceiveLoop()
        {
            if (stream == null) return;

            byte[] buffer = new byte[1024];
            try
            {
                while (true)
                {
                    int byteCount = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (byteCount <= 0) break;

                    string received = Encoding.UTF8.GetString(buffer, 0, byteCount);
                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        ReceiveBox.Text += $"服务器: {received}\n";
                    });
                }
            }
            catch
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ReceiveBox.Text += "连接已关闭\n";
                });
            }
        }
    }
}