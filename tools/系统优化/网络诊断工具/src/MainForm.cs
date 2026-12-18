using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NetDiagTool
{
    public class MainForm : Form
    {
        // ① 网卡
        private ListView _lvNic;
        private Button _btnNicRefresh;
        // ② Ping
        private TextBox _txtHost;
        private NumericUpDown _numCount;
        private Button _btnPing;
        private TextBox _txtPingResult;
        private CancellationTokenSource _pingCts;
        private bool _pingRunning;
        // ③ 常用命令
        private ComboBox _cmbCmd;
        private Button _btnRun, _btnKill;
        private TextBox _txtCmdOut;
        private Process _cmdProc;
        private bool _cmdRunning;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "网络诊断工具";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 640);
            Size = new Size(920, 700);

            BuildUi();
            LoadNics();
            FormClosing += (s, e) =>
            {
                try { if (_pingCts != null) _pingCts.Cancel(); } catch { }
                try { if (_cmdProc != null && !_cmdProc.HasExited) _cmdProc.Kill(); } catch { }
            };
        }

        private void BuildUi()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 26));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

            // ---------- ① 本机网卡 ----------
            var gbNic = new GroupBox { Text = "① 本机网卡（仅列出已连接的适配器）", Dock = DockStyle.Fill };
            var nicInner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            nicInner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            nicInner.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            _lvNic = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            _lvNic.Columns.Add("名称", 180);
            _lvNic.Columns.Add("状态", 90);
            _lvNic.Columns.Add("IPv4 地址", 140);
            _lvNic.Columns.Add("默认网关", 130);
            _lvNic.Columns.Add("DNS 服务器", 190);
            _lvNic.Columns.Add("类型", 100);
            _btnNicRefresh = new Button { Text = "刷新网卡", Dock = DockStyle.Right, Width = 90 };
            _btnNicRefresh.Click += (s, e) => LoadNics();
            var nicBtnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(2) };
            nicBtnPanel.Controls.Add(_btnNicRefresh);
            nicInner.Controls.Add(_lvNic, 0, 0);
            nicInner.Controls.Add(nicBtnPanel, 0, 1);
            gbNic.Controls.Add(nicInner);

            // ---------- ② Ping 测试 ----------
            var gbPing = new GroupBox { Text = "② Ping 测试", Dock = DockStyle.Fill };
            var pingInner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            pingInner.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            pingInner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var pingTop = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(2, 6, 2, 2) };
            pingTop.Controls.Add(new Label { Text = "主机：", AutoSize = true, Margin = new Padding(2, 8, 2, 2) });
            _txtHost = new TextBox { Width = 200, Text = "www.baidu.com" };
            pingTop.Controls.Add(_txtHost);
            pingTop.Controls.Add(new Label { Text = "次数：", AutoSize = true, Margin = new Padding(10, 8, 2, 2) });
            _numCount = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 4, Width = 60 };
            pingTop.Controls.Add(_numCount);
            _btnPing = new Button { Text = "开始测试", Width = 90, Height = 28, Margin = new Padding(10, 3, 2, 2) };
            _btnPing.Click += BtnPing_Click;
            pingTop.Controls.Add(_btnPing);
            _txtPingResult = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White
            };
            pingInner.Controls.Add(pingTop, 0, 0);
            pingInner.Controls.Add(_txtPingResult, 0, 1);
            gbPing.Controls.Add(pingInner);

            // ---------- ③ 常用命令 ----------
            var gbCmd = new GroupBox { Text = "③ 常用命令", Dock = DockStyle.Fill };
            var cmdInner = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            cmdInner.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            cmdInner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var cmdTop = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(2, 6, 2, 2) };
            cmdTop.Controls.Add(new Label { Text = "命令：", AutoSize = true, Margin = new Padding(2, 8, 2, 2) });
            _cmbCmd = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            _cmbCmd.Items.AddRange(new object[] { "ipconfig /all", "ipconfig /flushdns", "arp -a" });
            _cmbCmd.SelectedIndex = 0;
            cmdTop.Controls.Add(_cmbCmd);
            _btnRun = new Button { Text = "执行", Width = 80, Height = 28, Margin = new Padding(10, 3, 2, 2) };
            _btnRun.Click += BtnRun_Click;
            cmdTop.Controls.Add(_btnRun);
            _btnKill = new Button { Text = "结束命令进程", Width = 110, Height = 28, Margin = new Padding(6, 3, 2, 2), Enabled = false };
            _btnKill.Click += BtnKill_Click;
            cmdTop.Controls.Add(_btnKill);
            _txtCmdOut = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Font = new Font("Consolas", 9F)
            };
            cmdInner.Controls.Add(cmdTop, 0, 0);
            cmdInner.Controls.Add(_txtCmdOut, 0, 1);
            gbCmd.Controls.Add(cmdInner);

            layout.Controls.Add(gbNic, 0, 0);
            layout.Controls.Add(gbPing, 0, 1);
            layout.Controls.Add(gbCmd, 0, 2);
            Controls.Add(layout);
        }

        // ---------- ① 网卡列表 ----------
        private void LoadNics()
        {
            _lvNic.Items.Clear();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var props = nic.GetIPProperties();

                    string ipv4 = props.UnicastAddresses
                        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(a => a.Address.ToString())
                        .FirstOrDefault() ?? "未获取";
                    string gw = props.GatewayAddresses
                        .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(g => g.Address.ToString())
                        .FirstOrDefault() ?? "-";
                    string dns = string.Join(", ", props.DnsAddresses
                        .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                        .Select(d => d.ToString()));
                    if (dns.Length == 0) dns = "-";

                    var item = new ListViewItem(nic.Name) { Tag = nic };
                    item.SubItems.Add("Up（已连接）");
                    item.SubItems.Add(ipv4);
                    item.SubItems.Add(gw);
                    item.SubItems.Add(dns);
                    item.SubItems.Add(nic.NetworkInterfaceType.ToString());
                    _lvNic.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                AppendTextSafe(_txtPingResult, "获取网卡信息失败：" + ex.Message + Environment.NewLine);
            }
            if (_lvNic.Items.Count == 0)
                _lvNic.Items.Add(new ListViewItem(new[] { "（未发现处于连接状态的网卡）", "-", "-", "-", "-", "-" }));
        }

        // ---------- ② Ping ----------
        private void BtnPing_Click(object sender, EventArgs e)
        {
            if (_pingRunning)
            {
                // 运行中再点一次 = 停止
                try { if (_pingCts != null) _pingCts.Cancel(); } catch { }
                return;
            }
            string host = _txtHost.Text.Trim();
            if (host.Length == 0)
            {
                MessageBox.Show("请输入要测试的主机名或 IP 地址。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int count = (int)_numCount.Value;
            _pingRunning = true;
            _pingCts = new CancellationTokenSource();
            _btnPing.Text = "停止";
            _txtHost.Enabled = false;
            _numCount.Enabled = false;
            _txtPingResult.Clear();

            var ct = _pingCts.Token;
            Task.Run(() =>
            {
                int ok = 0, fail = 0;
                long sum = 0;
                string ip = "";
                for (int i = 1; i <= count; i++)
                {
                    if (ct.IsCancellationRequested) break;
                    string line;
                    try
                    {
                        using (var ping = new Ping())
                        {
                            // 同步 Send 放在后台线程，UI 不冻结
                            var reply = ping.Send(host, 4000);
                            if (reply.Status == IPStatus.Success)
                            {
                                ok++;
                                sum += reply.RoundtripTime;
                                if (reply.Address != null) ip = reply.Address.ToString();
                                line = string.Format("第 {0} 次：延迟 {1} ms（{2}）", i, reply.RoundtripTime, ip);
                            }
                            else
                            {
                                fail++;
                                line = string.Format("第 {0} 次：失败（{1}）", i, reply.Status);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        line = string.Format("第 {0} 次：异常（{1}）", i, ex.Message);
                    }
                    AppendTextSafe(_txtPingResult, line + Environment.NewLine);
                    if (i < count && !ct.IsCancellationRequested)
                    {
                        try { Task.Delay(400, ct).Wait(ct); } catch { }
                    }
                }
                int sent = ok + fail;
                double loss = sent > 0 ? (double)fail / sent * 100 : 0;
                string avg = ok > 0 ? ((double)sum / ok).ToString("F1") + " ms" : "-";
                string summary = string.Format("—— 汇总：发送 {0}，成功 {1}，丢包 {2}（{3:F1}%），平均延迟 {4} ——",
                    sent, ok, fail, loss, avg);
                if (ct.IsCancellationRequested) summary = "（已手动停止）" + summary;
                AppendTextSafe(_txtPingResult, summary + Environment.NewLine);

                _pingRunning = false;
                SafeInvoke(() =>
                {
                    _btnPing.Text = "开始测试";
                    _txtHost.Enabled = true;
                    _numCount.Enabled = true;
                });
            });
        }

        // ---------- ③ 常用命令 ----------
        private void BtnRun_Click(object sender, EventArgs e)
        {
            if (_cmdRunning) return;
            string cmd = _cmbCmd.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(cmd)) return;

            _cmdRunning = true;
            _btnRun.Enabled = false;
            _btnKill.Enabled = true;
            _txtCmdOut.Clear();
            AppendCmdOut("正在执行：" + cmd + "\r\n");

            Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo("cmd.exe", "/c " + cmd)
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.GetEncoding(936),
                        StandardErrorEncoding = Encoding.GetEncoding(936)
                    };
                    using (var p = Process.Start(psi))
                    {
                        _cmdProc = p;
                        p.OutputDataReceived += (s, ev) => { if (ev.Data != null) AppendCmdOut(ev.Data + "\r\n"); };
                        p.ErrorDataReceived += (s, ev) => { if (ev.Data != null) AppendCmdOut(ev.Data + "\r\n"); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit();
                        AppendCmdOut("—— 命令已结束（退出码 " + p.ExitCode + "）——\r\n");
                    }
                }
                catch (Exception ex)
                {
                    AppendCmdOut("执行失败：" + ex.Message + "\r\n");
                }
                finally
                {
                    _cmdRunning = false;
                    _cmdProc = null;
                    SafeInvoke(() => { _btnRun.Enabled = true; _btnKill.Enabled = false; });
                }
            });
        }

        private void BtnKill_Click(object sender, EventArgs e)
        {
            try
            {
                var p = _cmdProc;
                if (p != null && !p.HasExited) p.Kill();
            }
            catch (Exception ex)
            {
                AppendCmdOut("结束进程失败：" + ex.Message + "\r\n");
            }
        }

        // ---------- 工具方法 ----------
        private void AppendCmdOut(string text)
        {
            AppendTextSafe(_txtCmdOut, text);
        }

        private void AppendTextSafe(TextBox box, string text)
        {
            try
            {
                if (box.IsDisposed) return;
                if (box.InvokeRequired) box.BeginInvoke((Action)(() => { box.AppendText(text); }));
                else box.AppendText(text);
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void SafeInvoke(Action action)
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }
    }
}
