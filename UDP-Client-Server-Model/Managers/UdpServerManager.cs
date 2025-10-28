using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace UDPCommunicationSystem
{
    public class UdpServerManager
    {
        private UdpClient udpServer = null!;
        private CancellationTokenSource cts = null!;
        private NetworkStatus stats;

        public event Action<string, System.Drawing.Color> OnLog = delegate { };
        public bool IsRunning { get; private set; }

        public UdpServerManager(NetworkStatus stats)
        {
            this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
        }

        public bool StartAsync(int port)
        {
            try
            {
                udpServer = new UdpClient(port);
                cts = new CancellationTokenSource();
                IsRunning = true;

                Log($"Server started on port {port}", System.Drawing.Color.Green);

                // Start listening in background - don't await it
                _ = Task.Run(() => ListenLoop(cts.Token));

                return true;
            }
            catch (SocketException ex)
            {
                Log($"Cannot start server: {ex.Message}", System.Drawing.Color.Red);
                stats.Errors++;
                IsRunning = false;
                return false;
            }
        }

        private async Task ListenLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var result = await udpServer.ReceiveAsync();
                    _ = Task.Run(() => ProcessMessage(result.Buffer, result.RemoteEndPoint), ct);
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    Log($"Error receiving: {ex.Message}", System.Drawing.Color.Red);
                    stats.Errors++;
                }
            }
        }

        private async Task ProcessMessage(byte[] data, IPEndPoint clientEP)
        {
            try
            {
                var json = Encoding.UTF8.GetString(data);
                var msg = JsonSerializer.Deserialize<UdpMessage>(json);

                if (msg == null)
                {
                    throw new InvalidOperationException("Received null or invalid message.");
                }

                stats.MessagesReceived++;
                stats.LastActivity = DateTime.Now;

                Log($"[{clientEP}] {msg.Type}: {msg.Content}", System.Drawing.Color.Blue);

                if (msg.Type == "DATA")
                {
                    var ack = new UdpMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        Type = "ACK",
                        Content = msg.MessageId,
                        Sender = "Server"
                    };

                    var ackData = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ack));
                    await udpServer.SendAsync(ackData, ackData.Length, clientEP);

                    stats.MessagesSent++;
                    Log($"ACK sent for message {msg.MessageId.Substring(0, 8)}", System.Drawing.Color.DarkGreen);
                }
            }
            catch (Exception ex)
            {
                Log($"Error processing message: {ex.Message}", System.Drawing.Color.Red);
                stats.Errors++;
            }
        }

        public void Stop()
        {
            if (IsRunning)
            {
                cts?.Cancel();
                udpServer?.Close();
                IsRunning = false;
                Log("Server stopped", System.Drawing.Color.OrangeRed);
            }
        }

        private void Log(string message, System.Drawing.Color color)
        {
            OnLog?.Invoke(message, color);
        }
    }
}
