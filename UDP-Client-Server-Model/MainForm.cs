using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Net;
using System.Windows.Forms;

namespace UDPCommunicationSystem
{
    public partial class MainForm : Form
    {
        private UdpServerManager serverManager;
        private UdpClientManager clientManager;
        private NetworkStatus stats = new NetworkStatus();
        private ConcurrentDictionary<string, DateTime> pendingAcks = new ConcurrentDictionary<string, DateTime>();

        // UI Controls
        private TabControl tabControl;
        private TabPage serverTab, clientTab, statsTab;

        // Server controls
        private TextBox txtServerPort;
        private Button btnStartServer, btnStopServer;
        private RichTextBox rtbServerLog;
        private Label lblServerStatus;

        // Client controls
        private TextBox txtClientServerIP, txtClientServerPort, txtClientMessage;
        private Button btnConnect, btnDisconnect, btnSend;
        private RichTextBox rtbClientLog;
        private Label lblClientStatus;

        // Stats controls
        private Label lblMsgSent, lblMsgReceived, lblAcksReceived, lblErrors, lblLastActivity;
        private System.Windows.Forms.Timer statsTimer;

        public MainForm()
        {
            InitializeComponent();
            InitializeCustomComponents();
            InitializeManagers();

            // Initialize non-nullable fields to ensure they are not null
            serverManager = new UdpServerManager(stats);
            clientManager = new UdpClientManager(stats, pendingAcks);
            tabControl = new TabControl();
            serverTab = new TabPage();
            clientTab = new TabPage();
            statsTab = new TabPage();
            txtServerPort = new TextBox();
            btnStartServer = new Button();
            btnStopServer = new Button();
            rtbServerLog = new RichTextBox();
            lblServerStatus = new Label();
            txtClientServerIP = new TextBox();
            txtClientServerPort = new TextBox();
            txtClientMessage = new TextBox();
            btnConnect = new Button();
            btnDisconnect = new Button();
            btnSend = new Button();
            rtbClientLog = new RichTextBox();
            lblClientStatus = new Label();
            lblMsgSent = new Label();
            lblMsgReceived = new Label();
            lblAcksReceived = new Label();
            lblErrors = new Label();
            lblLastActivity = new Label();
            statsTimer = new System.Windows.Forms.Timer();

            // Attach event handlers
            this.FormClosing += MainForm_FormClosing;
        }

        private void InitializeComponent()
        {
            this.Text = "UDP Communication System - Educational Demo";
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += MainForm_FormClosing;
        }

        private void InitializeManagers()
        {
            serverManager = new UdpServerManager(stats);
            serverManager.OnLog += (msg, color) => LogServer(msg, color);

            clientManager = new UdpClientManager(stats, pendingAcks);
            clientManager.OnLog += (msg, color) => LogClient(msg, color);
        }

        private void InitializeCustomComponents()
        {
            tabControl = new TabControl { Dock = DockStyle.Fill };

            serverTab = new TabPage("Server Mode");
            clientTab = new TabPage("Client Mode");
            statsTab = new TabPage("Statistics");

            InitializeServerTab();
            InitializeClientTab();
            InitializeStatsTab();

            tabControl.TabPages.AddRange(new[] { serverTab, clientTab, statsTab });
            this.Controls.Add(tabControl);

            statsTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            statsTimer.Tick += (s, e) => UpdateStatsDisplay();
            statsTimer.Start();
        }

        private void InitializeServerTab()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            var lblPort = new Label { Text = "Server Port:", Location = new Point(10, 15), AutoSize = true };
            txtServerPort = new TextBox { Location = new Point(100, 12), Width = 100, Text = "5000" };

            btnStartServer = new Button { Text = "Start Server", Location = new Point(210, 10), Width = 100 };
            btnStartServer.Click += async (s, e) => await BtnStartServer_Click();

            btnStopServer = new Button { Text = "Stop Server", Location = new Point(320, 10), Width = 100, Enabled = false };
            btnStopServer.Click += (s, e) => BtnStopServer_Click();

            lblServerStatus = new Label
            {
                Text = "Status: Stopped",
                Location = new Point(430, 15),
                AutoSize = true,
                ForeColor = Color.Red,
                Font = new Font(Font, FontStyle.Bold)
            };

            var lblLog = new Label { Text = "Server Log:", Location = new Point(10, 50), AutoSize = true };
            rtbServerLog = new RichTextBox
            {
                Location = new Point(10, 75),
                Size = new Size(850, 520),
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.FromArgb(240, 240, 240)
            };

            panel.Controls.AddRange(new Control[] { lblPort, txtServerPort, btnStartServer, btnStopServer, lblServerStatus, lblLog, rtbServerLog });
            serverTab.Controls.Add(panel);
        }

        private void InitializeClientTab()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            var lblIP = new Label { Text = "Server IP:", Location = new Point(10, 15), AutoSize = true };
            txtClientServerIP = new TextBox { Location = new Point(80, 12), Width = 120, Text = "127.0.0.1" };

            var lblPort = new Label { Text = "Port:", Location = new Point(210, 15), AutoSize = true };
            txtClientServerPort = new TextBox { Location = new Point(250, 12), Width = 80, Text = "5000" };

            btnConnect = new Button { Text = "Connect", Location = new Point(340, 10), Width = 100 };
            btnConnect.Click += async (s, e) => await BtnConnect_Click();

            btnDisconnect = new Button { Text = "Disconnect", Location = new Point(450, 10), Width = 100, Enabled = false };
            btnDisconnect.Click += (s, e) => BtnDisconnect_Click();

            lblClientStatus = new Label
            {
                Text = "Status: Disconnected",
                Location = new Point(560, 15),
                AutoSize = true,
                ForeColor = Color.Red,
                Font = new Font(Font, FontStyle.Bold)
            };

            var lblMessage = new Label { Text = "Message:", Location = new Point(10, 50), AutoSize = true };
            txtClientMessage = new TextBox { Location = new Point(10, 75), Size = new Size(750, 25) };
            txtClientMessage.KeyPress += async (s, e) => { if (e.KeyChar == (char)Keys.Enter) await BtnSend_Click(); };

            btnSend = new Button { Text = "Send", Location = new Point(770, 73), Width = 90, Enabled = false };
            btnSend.Click += async (s, e) => await BtnSend_Click();

            var lblLog = new Label { Text = "Communication Log:", Location = new Point(10, 110), AutoSize = true };
            rtbClientLog = new RichTextBox
            {
                Location = new Point(10, 135),
                Size = new Size(850, 460),
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.FromArgb(240, 240, 240)
            };

            panel.Controls.AddRange(new Control[] { lblIP, txtClientServerIP, lblPort, txtClientServerPort,
                btnConnect, btnDisconnect, lblClientStatus, lblMessage, txtClientMessage, btnSend, lblLog, rtbClientLog });
            clientTab.Controls.Add(panel);
        }

        private void InitializeStatsTab()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            var title = new Label
            {
                Text = "Network Statistics & Monitoring",
                Location = new Point(10, 10),
                Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
                AutoSize = true
            };

            int y = 60;
            lblMsgSent = CreateStatLabel("Messages Sent: 0", y);
            lblMsgReceived = CreateStatLabel("Messages Received: 0", y += 40);
            lblAcksReceived = CreateStatLabel("Acknowledgments: 0", y += 40);
            lblErrors = CreateStatLabel("Errors: 0", y += 40);
            lblLastActivity = CreateStatLabel("Last Activity: N/A", y += 40);

            var infoBox = new RichTextBox
            {
                Location = new Point(10, y + 60),
                Size = new Size(850, 350),
                ReadOnly = true,
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(250, 250, 250)
            };

            infoBox.Text = @"📊 UDP COMMUNICATION CHARACTERISTICS:

✓ Connectionless Protocol: No handshake required, lower overhead
✓ Fast Transmission: Minimal protocol overhead compared to TCP
✓ No Guaranteed Delivery: Packets may be lost, duplicated, or arrive out of order
✓ No Flow Control: Sender doesn't wait for receiver acknowledgment

🔧 IMPLEMENTATION FEATURES:

• Custom Message Protocol with JSON serialization
• Acknowledgment mechanism to track delivery
• Async/await pattern for non-blocking I/O
• Sequence numbers for message ordering
• Thread-safe concurrent collections
• Comprehensive error handling and logging
• Real-time statistics monitoring
• Separated concerns with Manager classes

💡 USE CASES:

✓ Streaming media (video/audio)
✓ Online gaming (position updates)
✓ DNS queries
✓ VoIP communications
✓ IoT sensor data
✗ File transfers (use TCP)
✗ Critical financial transactions (use TCP)";

            panel.Controls.AddRange(new Control[] { title, lblMsgSent, lblMsgReceived, lblAcksReceived,
                lblErrors, lblLastActivity, infoBox });
            statsTab.Controls.Add(panel);
        }

        private Label CreateStatLabel(string text, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(20, y),
                Font = new Font("Segoe UI", 12),
                AutoSize = true
            };
        }

        private async Task BtnStartServer_Click()
        {
            if (!int.TryParse(txtServerPort.Text, out int port) || port < 1024 || port > 65535)
            {
                MessageBox.Show("Invalid port. Use 1024-65535.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var success = await serverManager.StartAsync(port);
            if (success)
            {
                UpdateServerUI(true);
            }
        }

        private void BtnStopServer_Click()
        {
            serverManager.Stop();
            UpdateServerUI(false);
        }

        private async Task BtnConnect_Click()
        {
            if (!IPAddress.TryParse(txtClientServerIP.Text, out _))
            {
                MessageBox.Show("Invalid IP address.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!int.TryParse(txtClientServerPort.Text, out int port) || port < 1024 || port > 65535)
            {
                MessageBox.Show("Invalid port.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var success = await clientManager.ConnectAsync(txtClientServerIP.Text, port);
            if (success)
            {
                UpdateClientUI(true);
            }
        }

        private void BtnDisconnect_Click()
        {
            clientManager.Disconnect();
            UpdateClientUI(false);
        }

        private async Task BtnSend_Click()
        {
            if (await clientManager.SendMessageAsync(txtClientMessage.Text))
            {
                txtClientMessage.Clear();
            }
        }

        private void UpdateServerUI(bool running)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateServerUI(running)));
                return;
            }

            txtServerPort.Enabled = !running;
            btnStartServer.Enabled = !running;
            btnStopServer.Enabled = running;
            lblServerStatus.Text = running ? "Status: Running" : "Status: Stopped";
            lblServerStatus.ForeColor = running ? Color.Green : Color.Red;
        }

        private void UpdateClientUI(bool connected)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateClientUI(connected)));
                return;
            }

            txtClientServerIP.Enabled = !connected;
            txtClientServerPort.Enabled = !connected;
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnSend.Enabled = connected;
            txtClientMessage.Enabled = connected;
            lblClientStatus.Text = connected ? "Status: Connected" : "Status: Disconnected";
            lblClientStatus.ForeColor = connected ? Color.Green : Color.Red;
        }

        private void LogServer(string message, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => LogServer(message, color)));
                return;
            }

            rtbServerLog.SelectionStart = rtbServerLog.TextLength;
            rtbServerLog.SelectionLength = 0;
            rtbServerLog.SelectionColor = color;
            rtbServerLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            rtbServerLog.SelectionColor = rtbServerLog.ForeColor;
            rtbServerLog.ScrollToCaret();
        }

        private void LogClient(string message, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => LogClient(message, color)));
                return;
            }

            rtbClientLog.SelectionStart = rtbClientLog.TextLength;
            rtbClientLog.SelectionLength = 0;
            rtbClientLog.SelectionColor = color;
            rtbClientLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            rtbClientLog.SelectionColor = rtbClientLog.ForeColor;
            rtbClientLog.ScrollToCaret();
        }

        private void UpdateStatsDisplay()
        {
            lblMsgSent.Text = $"Messages Sent: {stats.MessagesSent}";
            lblMsgReceived.Text = $"Messages Received: {stats.MessagesReceived}";
            lblAcksReceived.Text = $"Acknowledgments: {stats.AcksReceived}";
            lblErrors.Text = $"Errors: {stats.Errors}";
            lblLastActivity.Text = stats.LastActivity == default ?
                "Last Activity: N/A" :
                $"Last Activity: {stats.LastActivity:HH:mm:ss}";
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            serverManager?.Stop();
            clientManager?.Disconnect();
            statsTimer?.Stop();
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}