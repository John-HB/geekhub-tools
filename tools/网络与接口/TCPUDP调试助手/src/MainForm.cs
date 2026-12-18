using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TcpUdpDebugger
{
    public class MainForm : Form
    {
        private RadioButton _rbTcpServer;
        private RadioButton _rbTcpClient;
        private RadioButton _rbUdp;
        private TextBox _txtLocalPort;
        private TextBox _txtRemoteIp;
        private TextBox _txtRemotePort;
        private Button _btnConnect;
        private ListBox _lstClients;
        private RichTextBox _rtbLog;
        private CheckBox _chkPause;
        private Button _btnClear;
        private Button _btnSaveLog;
        private CheckBox _chkTextMode;
        private CheckBox _chkHexMode;
        private TextBox _txtSend;
        private Button _btnSend;
        private CheckBox _chkLoop;
        private TextBox _txtInterval;
        private System.Windows.Forms.Timer _loopTimer;
        private CheckBox _chkAppendNewline;
        private ComboBox _cmbSendTarget;

        // 网络状态
        private TcpListener _listener;
        private TcpClient _client;                 // TCP 客户端模式的唯一连接
        private readonly List<TcpClient> _serverClients = new List<TcpClient>();
        private UdpClient _udp;
        private CancellationTokenSource _cts;
        private bool _paused;
        private volatile bool _hexDisplay; // 是否以 HEX 显示收发内容
        private readonly Encoding _gbkOrUtf8 = Encoding.UTF8;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "TCP/UDP 调试助手";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(920, 680);
            MinimumSize = new Size(780, 560);
            StartPosition = FormStartPosition.CenterScreen;

            BuildLayout();
            _loopTimer = new System.Windows.Forms.Timer();
            _loopTimer.Tick += OnLoopSend;
        }

        private void BuildLayout()
        {
            var top = new GroupBox { Text = "模式与连接", Dock = DockStyle.Top, Height = 118, Padding = new Padding(8) };

            var flowMode = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, WrapContents = false };
            _rbTcpServer = new RadioButton { Text = "TCP 服务端", AutoSize = true };
            _rbTcpClient = new RadioButton { Text = "TCP 客户端", AutoSize = true, Checked = true };
            _rbUdp = new RadioButton { Text = "UDP", AutoSize = true };
            foreach (var rb in new[] { _rbTcpServer, _rbTcpClient, _rbUdp })
                rb.CheckedChanged += OnModeChanged;
            flowMode.Controls.AddRange(new Control[] { _rbTcpServer, _rbTcpClient, _rbUdp });

            var flowConn = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false };
            flowConn.Controls.Add(new Label { Text = "本地端口:", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtLocalPort = new TextBox { Width = 70, Text = "9000" };
            flowConn.Controls.Add(_txtLocalPort);
            flowConn.Controls.Add(new Label { Text = "远端 IP:", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
            _txtRemoteIp = new TextBox { Width = 130, Text = "127.0.0.1" };
            flowConn.Controls.Add(_txtRemoteIp);
            flowConn.Controls.Add(new Label { Text = "远端端口:", AutoSize = true, Margin = new Padding(4, 8, 2, 0) });
            _txtRemotePort = new TextBox { Width = 70, Text = "9000" };
            flowConn.Controls.Add(_txtRemotePort);
            _btnConnect = new Button { Text = "连接", Width = 96 };
            _btnConnect.Click += OnConnectClick;
            flowConn.Controls.Add(_btnConnect);

            var flowClients = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, WrapContents = false };
            flowClients.Controls.Add(new Label { Text = "已连接客户端:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
            _lstClients = new ListBox { Width = 300, Height = 21, IntegralHeight = false };
            flowClients.Controls.Add(_lstClients);
            flowClients.Controls.Add(new Label { Text = "发送目标:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
            _cmbSendTarget = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            flowClients.Controls.Add(_cmbSendTarget);

            top.Controls.Add(flowClients);
            top.Controls.Add(flowConn);
            top.Controls.Add(flowMode);
            flowClients.BringToFront();

            // 日志区
            _rtbLog = new RichTextBox
            {
                Dock = DockStyle.Fill, Font = new Font("Consolas", 9F), ReadOnly = true,
                BackColor = Color.White, DetectUrls = false, WordWrap = false
            };
            var logBtns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 30, WrapContents = false };
            _chkPause = new CheckBox { Text = "暂停滚动", AutoSize = true, Padding = new Padding(0, 5, 0, 0) };
            _chkPause.CheckedChanged += (s, e) => _paused = _chkPause.Checked;
            _btnClear = new Button { Text = "清空", AutoSize = true };
            _btnClear.Click += (s, e) => _rtbLog.Clear();
            _btnSaveLog = new Button { Text = "保存日志 txt", AutoSize = true };
            _btnSaveLog.Click += OnSaveLog;
            logBtns.Controls.AddRange(new Control[] { _chkPause, _btnClear, _btnSaveLog });

            var logGroup = new GroupBox { Text = "日志（收=绿 发=蓝 系统=灰）", Dock = DockStyle.Fill, Padding = new Padding(8) };
            logGroup.Controls.Add(_rtbLog);
            logGroup.Controls.Add(logBtns);
            _rtbLog.BringToFront();

            // 接收/发送区（左：日志大区；右：收发格式+发送区）
            _txtSend = new TextBox
            {
                Multiline = true, Dock = DockStyle.Fill, Font = new Font("Consolas", 9F),
                ScrollBars = ScrollBars.Vertical
            };
            _btnSend = new Button { Text = "发送", Dock = DockStyle.Bottom, Height = 30 };
            _btnSend.Click += OnSendClick;
            var sendFlow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 30, WrapContents = false };
            _chkTextMode = new CheckBox { Text = "文本", AutoSize = true, Checked = true, Padding = new Padding(0, 5, 0, 0) };
            _chkHexMode = new CheckBox { Text = "HEX", AutoSize = true, Padding = new Padding(0, 5, 0, 0) };
            _chkTextMode.CheckedChanged += (s, e) => { if (_chkTextMode.Checked) { _chkHexMode.Checked = false; _hexDisplay = false; } };
            _chkHexMode.CheckedChanged += (s, e) => { if (_chkHexMode.Checked) { _chkTextMode.Checked = false; _hexDisplay = true; } };
            _chkLoop = new CheckBox { Text = "循环发送", AutoSize = true, Padding = new Padding(8, 5, 0, 0) };
            _chkLoop.CheckedChanged += OnLoopToggle;
            sendFlow.Controls.AddRange(new Control[] { _chkTextMode, _chkHexMode, _chkLoop });
            sendFlow.Controls.Add(new Label { Text = "间隔(秒):", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
            _txtInterval = new TextBox { Width = 45, Text = "2" };
            sendFlow.Controls.Add(_txtInterval);
            _chkAppendNewline = new CheckBox { Text = "追加换行", AutoSize = true, Padding = new Padding(8, 5, 0, 0) };
            sendFlow.Controls.Add(_chkAppendNewline);

            _btnSend.BringToFront();
            sendFlow.BringToFront();

            var sendGroup = new GroupBox { Text = "发送区", Dock = DockStyle.Fill, Padding = new Padding(8) };
            sendGroup.Controls.Add(_txtSend);
            sendGroup.Controls.Add(_btnSend);
            sendGroup.Controls.Add(sendFlow);
            _txtSend.BringToFront();

            var rightSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            rightSplit.Panel1.Controls.Add(sendGroup);
            SplitterSafety.Set(rightSplit, 120);

            var mainSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            mainSplit.Panel1.Controls.Add(logGroup);
            mainSplit.Panel2.Controls.Add(rightSplit);
            SplitterSafety.Set(mainSplit, 340);

            Controls.Add(mainSplit);
            Controls.Add(top);
            top.BringToFront();
        }

        private void OnModeChanged(object sender, EventArgs e)
        {
            bool isClient = _rbTcpClient.Checked;
            bool isUdp = _rbUdp.Checked;
            _txtRemoteIp.Enabled = _txtRemotePort.Enabled = isClient || isUdp;
            bool server = _rbTcpServer.Checked;
            _lstClients.Enabled = server;
            _cmbSendTarget.Enabled = server || isUdp;
        }

        private async void OnConnectClick(object sender, EventArgs e)
        {
            if (_listener != null || _client != null || _udp != null)
            {
                Disconnect();
                return;
            }
            int localPort, remotePort;
            int.TryParse(_txtLocalPort.Text.Trim(), out localPort);
            int.TryParse(_txtRemotePort.Text.Trim(), out remotePort);
            try
            {
                _cts = new CancellationTokenSource();
                if (_rbTcpServer.Checked)
                {
                    if (localPort <= 0) throw new Exception("本地端口无效");
                    _listener = new TcpListener(IPAddress.Any, localPort);
                    _listener.Start();
                    Log("sys", "", "开始监听端口 " + localPort + "，等待客户端连接…");
                    _ = AcceptLoopAsync(_cts.Token);
                    _btnConnect.Text = "停止监听";
                }
                else if (_rbTcpClient.Checked)
                {
                    var ip = IPAddress.Parse(_txtRemoteIp.Text.Trim());
                    _client = new TcpClient();
                    await _client.ConnectAsync(ip, remotePort);
                    StartReceive(_client);
                    Log("sys", RemoteOf(_client), "已连接到 " + ip + ":" + remotePort);
                    _btnConnect.Text = "断开";
                }
                else
                {
                    _udp = new UdpClient();
                    _udp.Client.ReceiveTimeout = 500;
                    if (localPort > 0) _udp.Client.Bind(new IPEndPoint(IPAddress.Any, localPort));
                    _ = UdpReceiveLoopAsync(_cts.Token);
                    Log("sys", "", "UDP 已就绪（本地端口 " + (localPort > 0 ? localPort.ToString() : "随机") + "）");
                    _btnConnect.Text = "关闭 UDP";
                }
            }
            catch (Exception ex)
            {
                Disconnect();
                MessageBox.Show("启动失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StartReceive(TcpClient c)
        {
            var buf = new byte[8192];
            var state = new RecvState { Client = c, Buffer = buf, Acc = new List<byte>() };
            try
            {
                c.GetStream().BeginRead(buf, 0, buf.Length, OnTcpReceived, state);
            }
            catch (Exception ex) { Log("sys", RemoteOf(c), "接收启动失败：" + ex.Message); }
        }

        private class RecvState
        {
            public TcpClient Client;
            public byte[] Buffer;
            public List<byte> Acc; // 按字节流拼接的接收缓冲
        }

        private void OnTcpReceived(IAsyncResult ar)
        {
            var state = (RecvState)ar.AsyncState;
            try
            {
                int n;
                try { n = state.Client.GetStream().EndRead(ar); }
                catch { RemoveClient(state.Client); return; }
                if (n <= 0) { RemoveClient(state.Client); return; }
                for (int i = 0; i < n; i++) state.Acc.Add(state.Buffer[i]);
                Log("rx", RemoteOf(state.Client), BytesToText(state.Acc));
                state.Acc.Clear();
                // 继续读
                var nb = new byte[8192];
                state.Buffer = nb;
                state.Client.GetStream().BeginRead(nb, 0, nb.Length, OnTcpReceived, state);
            }
            catch (ObjectDisposedException) { /* 连接已关 */ }
            catch (Exception ex) { Log("sys", "", "接收异常：" + ex.Message); }
        }

        private async Task AcceptLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient c = null;
                try
                {
                    // 轮询式 Accept，便于响应取消
                    while (!ct.IsCancellationRequested && !_listener.Pending())
                        await Task.Delay(150, ct);
                    c = _listener.AcceptTcpClient();
                    _serverClients.Add(c);
                    StartReceive(c);
                    Log("sys", RemoteOf(c), "客户端已连接");
                    InvokeSafe(() => _lstClients.Items.Add(RemoteOf(c)));
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    if (c != null) { try { c.Close(); } catch { } }
                    Log("sys", "", "接受连接异常：" + ex.Message);
                    await Task.Delay(200);
                }
            }
        }

        private async Task UdpReceiveLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _udp != null)
            {
                try
                {
                    var tcs = new TaskCompletionSource<byte[]>();
                    IPEndPoint remoteEp = null;
                    _udp.BeginReceive(ar =>
                    {
                        try
                        {
                            var rxData = _udp.EndReceive(ar, ref remoteEp);
                            tcs.TrySetResult(rxData);
                        }
                        catch (Exception ex) { tcs.TrySetException(ex); }
                    }, null);
                    var data = await tcs.Task;
                    if (data.Length > 0)
                        Log("rx", remoteEp != null ? remoteEp.ToString() : "UDP", BytesToText(new List<byte>(data)));
                }
                catch { await Task.Delay(200); }
            }
        }

        private string BytesToText(List<byte> bytes)
        {
            if (bytes.Count == 0) return "";
            var arr = bytes.ToArray();
            if (_hexDisplay)
                return BitConverter.ToString(arr); // 形如 AA-BB-0C
            return Encoding.UTF8.GetString(arr);
        }

        private static string RemoteOf(TcpClient c)
        {
            try { return ((IPEndPoint)c.Client.RemoteEndPoint).ToString(); }
            catch { return "unknown"; }
        }

        private void RemoveClient(TcpClient c)
        {
            try { Log("sys", RemoteOf(c), "连接已断开"); } catch { }
            _serverClients.Remove(c);
            try { c.Close(); } catch { }
            InvokeSafe(() =>
            {
                _lstClients.Items.Remove(RemoteOf(c));
                if (_cmbSendTarget.Items.Contains(RemoteOf(c))) _cmbSendTarget.Items.Remove(RemoteOf(c));
            });
        }

        private async void OnSendClick(object sender, EventArgs e)
        {
            await SendNow();
        }

        private async Task SendNow()
        {
            string text = _txtSend.Text;
            if (_chkAppendNewline.Checked) text += "\r\n";
            byte[] data;
            if (_chkHexMode.Checked)
            {
                data = ParseHex(text);
                if (data == null)
                {
                    MessageBox.Show("HEX 格式非法！应为形如 AA BB 0C 的偶数位十六进制串。", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else data = Encoding.UTF8.GetBytes(text);

            try
            {
                if (_rbTcpServer.Checked)
                {
                    int idx = _cmbSendTarget.SelectedIndex;
                    if (idx >= 0 && idx < _serverClients.Count)
                    {
                        var c = _serverClients[idx];
                        await c.GetStream().WriteAsync(data, 0, data.Length);
                        Log("tx", RemoteOf(c), BytesToText(new List<byte>(data)));
                    }
                    else
                    {
                        // 广播给所有客户端
                        foreach (var c in _serverClients.ToList())
                        {
                            try { await c.GetStream().WriteAsync(data, 0, data.Length); }
                            catch { RemoveClient(c); }
                        }
                        Log("tx", "全部客户端", BytesToText(new List<byte>(data)));
                    }
                }
                else if (_rbTcpClient.Checked)
                {
                    if (_client == null || !_client.Connected) throw new Exception("尚未连接远端");
                    await _client.GetStream().WriteAsync(data, 0, data.Length);
                    Log("tx", RemoteOf(_client), BytesToText(new List<byte>(data)));
                }
                else
                {
                    if (_udp == null) throw new Exception("UDP 未启动");
                    var ip = IPAddress.Parse(_txtRemoteIp.Text.Trim());
                    if (remotePortInvalid())
                    {
                        MessageBox.Show("远端端口无效", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    await _udp.SendAsync(data, data.Length, new IPEndPoint(ip, int.Parse(_txtRemotePort.Text.Trim())));
                    Log("tx", _txtRemoteIp.Text + ":" + _txtRemotePort.Text, BytesToText(new List<byte>(data)));
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("IP 地址格式不正确", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("发送失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            bool remotePortInvalid()
            {
                int p; return !int.TryParse(_txtRemotePort.Text.Trim(), out p) || p <= 0;
            }
        }

        private static byte[] ParseHex(string s)
        {
            var sb = new StringBuilder();
            foreach (var ch in s)
            {
                if (char.IsWhiteSpace(ch)) continue;
                if (Uri.IsHexDigit(ch)) sb.Append(ch);
                else return null;
            }
            if (sb.Length == 0 || sb.Length % 2 != 0) return null;
            var bytes = new byte[sb.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = byte.Parse(sb.ToString(i * 2, 2), System.Globalization.NumberStyles.HexNumber);
            return bytes;
        }

        private void OnLoopToggle(object sender, EventArgs e)
        {
            int sec;
            if (!int.TryParse(_txtInterval.Text.Trim(), out sec) || sec < 1) sec = 1;
            _loopTimer.Interval = Math.Max(1, sec) * 1000;
            if (_chkLoop.Checked) _loopTimer.Start();
            else _loopTimer.Stop();
        }

        private async void OnLoopSend(object sender, EventArgs e)
        {
            await SendNow();
        }

        // 跨线程安全追加日志
        private void InvokeSafe(Action a)
        {
            try { Invoke(a); } catch (ObjectDisposedException) { } catch (InvalidOperationException) { }
        }

        private void Log(string kind, string remote, string text)
        {
            string now = DateTime.Now.ToString("HH:mm:ss.fff");
            string line = "[" + now + "] " + (string.IsNullOrEmpty(remote) ? "" : "[" + remote + "] ") + text;
            Color color = kind == "rx" ? Color.Green : kind == "tx" ? Color.Blue : Color.Gray;
            InvokeSafe(() =>
            {
                if (_paused) return;
                _rtbLog.SelectionStart = _rtbLog.TextLength;
                _rtbLog.SelectionColor = color;
                _rtbLog.AppendText(line + "\n");
                _rtbLog.SelectionColor = _rtbLog.ForeColor;
                _rtbLog.ScrollToCaret();
            });
        }

        private void OnSaveLog(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog { Filter = "文本文件 (*.txt)|*.txt", FileName = "tcpudp_log.txt" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, _rtbLog.Text, Encoding.UTF8); }
                catch (Exception ex)
                {
                    MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Disconnect()
        {
            try
            {
                _cts?.Cancel();
                _listener?.Stop();
                foreach (var c in _serverClients.ToList())
                {
                    try { c.Close(); } catch { }
                }
                _serverClients.Clear();
                if (_client != null) { try { _client.Close(); } catch { } }
                if (_udp != null) { try { _udp.Close(); } catch { } }
            }
            catch { }
            _listener = null;
            _client = null;
            _udp = null;
            _cts = null;
            InvokeSafe(() =>
            {
                _lstClients.Items.Clear();
                _cmbSendTarget.Items.Clear();
                _btnConnect.Text = "连接";
            });
            Log("sys", "", "连接已关闭");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _loopTimer?.Stop();
            _loopTimer?.Dispose();
            Disconnect();
            base.OnFormClosing(e);
        }
    }
}
