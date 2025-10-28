using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace UDPCommunicationSystem
{
    public class UdpClientManager
    {
        private UdpClient udpClient = null!;
        private CancellationTokenSource cts = null!;
        private NetworkStatus stats;
        private ConcurrentDictionary<string, DateTime> pendingAcks;
        private int sequenceNumber = 0;

        public event Action<string, System.Drawing.Color> OnLog = delegate { };
        public bool IsConnected { get; private set; }

        public UdpClientManager(NetworkStatus stats, ConcurrentDictionary<string, DateTime> pendingAcks)
        {
            this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
            this.pendingAcks = pendingAcks ?? throw new ArgumentNullException(nameof(pendingAcks));
        }

        public bool ConnectAsync(string serverIp, int port)
        {
            try
            {
                udpClient = new UdpClient();
                udpClient.Connect(serverIp, port);
                cts = new CancellationTokenSource();
                IsConnected = true;

                Log($"Connected to {serverIp}:{port}", System.Drawing.Color.Green);

                // Start listening in background - don't await it
                _ = Task.Run(() => ListenLoop(cts.Token));

                return true;
            }
            catch (Exception ex)
            {
                Log($"Connection error: {ex.Message}", System.Drawing.Color.Red);
                stats.Errors++;
                IsConnected = false;
                return false;
            }
        }

        private async Task ListenLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var result = await udpClient.ReceiveAsync();
                    ProcessMessage(result.Buffer);
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    Log($"Error receiving: {ex.Message}", System.Drawing.Color.Red);
                    stats.Errors++;
                }
            }
        }

        private void ProcessMessage(byte[] data)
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

                if (msg.Type == "ACK")
                {
                    stats.AcksReceived++;
                    pendingAcks.TryRemove(msg.Content, out _);
                    Log($"✓ ACK received for message {msg.Content.Substring(0, 8)}", System.Drawing.Color.DarkGreen);
                }
                else
                {
                    Log($"Server: {msg.Content}", System.Drawing.Color.Blue);
                }
            }
            catch (Exception ex)
            {
                Log($"Error processing: {ex.Message}", System.Drawing.Color.Red);
                stats.Errors++;
            }
        }

        public async Task<bool> SendMessageAsync(string content)
        {
            if (string.IsNullOrWhiteSpace(content)) return false;

            try
            {
                var msg = new UdpMessage
                {
                    Type = "DATA",
                    Content = content,
                    Sender = "Client",
                    SequenceNumber = Interlocked.Increment(ref sequenceNumber)
                };

                var json = JsonSerializer.Serialize(msg);
                var data = Encoding.UTF8.GetBytes(json);

                await udpClient.SendAsync(data, data.Length);

                stats.MessagesSent++;
                stats.LastActivity = DateTime.Now;
                pendingAcks[msg.MessageId] = DateTime.UtcNow;

                Log($"Sent: {msg.Content}", System.Drawing.Color.DarkBlue);

                // Check for ACK timeout
                _ = Task.Run(async () =>
                {
                    await Task.Delay(2000);
                    if (pendingAcks.ContainsKey(msg.MessageId))
                    {
                        Log($"⚠ No ACK for message {msg.MessageId.Substring(0, 8)} (possible loss)", System.Drawing.Color.OrangeRed);
                    }
                });

                return true;
            }
            catch (Exception ex)
            {
                Log($"Send error: {ex.Message}", System.Drawing.Color.Red);
                stats.Errors++;
                return false;
            }
        }

        public void Disconnect()
        {
            if (IsConnected)
            {
                cts?.Cancel();
                udpClient?.Close();
                IsConnected = false;
                Log("Disconnected", System.Drawing.Color.OrangeRed);
            }
        }

        private void Log(string message, System.Drawing.Color color)
        {
            OnLog?.Invoke(message, color);
        }
    }
}
