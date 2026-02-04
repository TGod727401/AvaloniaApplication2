using Avalonia;

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaApplication2
{
    internal sealed class Program
    {
        // 全局 TCP Server
        private static TcpServer _tcpServer = new TcpServer(5000);

        [STAThread]
        public static void Main(string[] args)
        {
            // 捕获 Ctrl+C 或控制台关闭
            Console.CancelKeyPress += (sender, e) =>
            {
                Console.WriteLine("收到退出信号...");
                e.Cancel = true;
                _tcpServer.Stop();
            };

            // 启动 TCP 后台服务器（不会阻塞主线程）
            _ = _tcpServer.StartAsync();

            // 启动 Avalonia 桌面应用
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

            // Avalonia 关闭时停止 TCP 服务
            _tcpServer.Stop();
        }

        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();

        }
    }

    // 异步 TCP Server，支持取消，客户端统一管理
    public class TcpServer
    {
        private readonly int _port;
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private readonly System.Collections.Concurrent.ConcurrentBag<TcpClient> _clients = new();

        public TcpServer(int port)
        {
            _port = port;
            _listener = new TcpListener(IPAddress.Any, _port);
            _cts = new CancellationTokenSource();
        }

        public async Task StartAsync()
        {
            _listener.Start();
            Console.WriteLine($"TCP 服务器已启动 {_port}端口...");

            try
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    var acceptTask = _listener.AcceptTcpClientAsync();
                    var completed = await Task.WhenAny(acceptTask, Task.Delay(-1, _cts.Token));

                    if (completed == acceptTask)
                    {
                        var client = acceptTask.Result;
                        _clients.Add(client);
                        Console.WriteLine("客户端已连接");

                        _ = HandleClientAsync(client, _cts.Token);
                    }
                    else
                    {
                        break; // CancellationToken 被触发
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 正常退出
            }
            finally
            {
                Stop();
            }
        }

        public void Stop()
        {
            try
            {
                _cts.Cancel();
            }
            catch { }

            foreach (var client in _clients)
            {
                try
                {
                    client.Close();
                }
                catch { }
            }

            try
            {
                _listener.Stop();
            }
            catch { }

            Console.WriteLine("TCP 服务器已停止");
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            {
                var stream = client.GetStream();
                byte[] buffer = new byte[1024];

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        int byteCount = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                        if (byteCount == 0) break;

                        string message = Encoding.UTF8.GetString(buffer, 0, byteCount);
                        Console.WriteLine("收到客户端消息: " + message);

                        // 回发消息
                        byte[] response = Encoding.UTF8.GetBytes("回显: " + message);
                        await stream.WriteAsync(response, 0, response.Length, token);
                    }
                }
                catch (OperationCanceledException)
                {
                    // 正常退出
                }
                catch (Exception ex)
                {
                    Console.WriteLine("客户端异常: " + ex.Message);
                }
            }
        }
    }
}
