using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PortScanner
{
    public class MainForm : Form
    {
        private TextBox _txtHosts;
        private TextBox _txtStart;
        private TextBox _txtEnd;
        private ComboBox _cmbPreset;
        private TextBox _txtConcurrency;
        private Button _btnScan;
        private Button _btnCancel;
        private Button _btnExport;
        private ProgressBar _progress;
        private Label _lblStat;
        private DataGridView _grid;
        private CancellationTokenSource _cts;
        private bool _scanning;
        private int _openCount, _doneCount, _totalCount;
        private readonly List<ScanRow> _results = new List<ScanRow>();

        // 常见端口->服务名映射
        private static readonly Dictionary<int, string> Services = new Dictionary<int, string>
        {
            {21,"FTP"}, {22,"SSH"}, {23,"Telnet"}, {25,"SMTP"}, {43,"WHOIS"}, {53,"DNS"},
            {67,"DHCP"}, {69,"TFTP"}, {80,"HTTP"}, {110,"POP3"}, {123,"NTP"}, {135,"RPC"},
            {137,"NetBIOS"}, {139,"NetBIOS-SSN"}, {143,"IMAP"}, {161,"SNMP"}, {389,"LDAP"},
            {443,"HTTPS"}, {445,"SMB"}, {465,"SMTPS"}, {514,"Syslog"}, {515,"LPD"},
            {587,"SMTP-TLS"}, {636,"LDAPS"}, {993,"IMAPS"}, {995,"POP3S"}, {1080,"SOCKS"},
            {1433,"MSSQL"}, {1521,"Oracle"}, {1723,"PPTP"}, {2049,"NFS"}, {2082,"cPanel"},
            {2083,"cPanel-SSL"}, {2181,"ZooKeeper"}, {2375,"Docker"}, {2376,"Docker-TLS"},
            {3128,"Squid"}, {3306,"MySQL"}, {3389,"RDP"}, {5432,"PostgreSQL"}, {5500,"VNC"},
            {5672,"RabbitMQ"}, {5900,"VNC"}, {5984,"CouchDB"}, {6379,"Redis"}, {6667,"IRC"},
            {8000,"HTTP-Alt"}, {8080,"HTTP-Alt"}, {8081,"HTTP-Alt"}, {8443,"HTTPS-Alt"},
            {8888,"HTTP-Alt"}, {9000,"HTTP-Alt"}, {9092,"Kafka"}, {9200,"Elasticsearch"},
            {11211,"Memcached"}, {27017,"MongoDB"}, {6443,"K8s-API"}, {10050,"Zabbix"}
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "端口扫描器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(900, 640);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();
        }

        private void BuildLayout()
        {
            var top = new GroupBox { Text = "扫描设置", Dock = DockStyle.Top, Height = 112, Padding = new Padding(8) };
            var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false };
            row1.Controls.Add(new Label { Text = "目标主机(IP/域名,逗号分隔):", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtHosts = new TextBox { Width = 480, Text = "127.0.0.1" };
            row1.Controls.Add(_txtHosts);

            var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, WrapContents = false };
            row2.Controls.Add(new Label { Text = "端口范围:", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtStart = new TextBox { Width = 60, Text = "1" };
            _txtEnd = new TextBox { Width = 60, Text = "1024" };
            row2.Controls.Add(_txtStart);
            row2.Controls.Add(new Label { Text = " - ", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
            row2.Controls.Add(_txtEnd);
            _cmbPreset = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbPreset.Items.AddRange(new object[] { "预设：常见 100 端口", "预设：Top 1000", "预设：全部 1-65535" });
            _cmbPreset.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbPreset.SelectedIndex == 0)
                {
                    _txtStart.Text = "1"; _txtEnd.Text = "1024";
                }
                else if (_cmbPreset.SelectedIndex == 1)
                {
                    _txtStart.Text = "1"; _txtEnd.Text = "1000";
                }
                else
                {
                    _txtStart.Text = "1"; _txtEnd.Text = "65535";
                    MessageBox.Show("扫描全部 65535 个端口可能耗时较长，请耐心等待或减小并发观察进度。",
                        "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            row2.Controls.Add(_cmbPreset);

            var row3 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false };
            row3.Controls.Add(new Label { Text = "并发度(1-1000):", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtConcurrency = new TextBox { Width = 60, Text = "200" };
            row3.Controls.Add(_txtConcurrency);
            _btnScan = new Button { Text = "开始扫描", Width = 92 };
            _btnScan.Click += OnScan;
            _btnCancel = new Button { Text = "取消", Width = 70, Enabled = false };
            _btnCancel.Click += (s, e) => _cts?.Cancel();
            _btnExport = new Button { Text = "导出 CSV", Width = 90, Enabled = false };
            _btnExport.Click += OnExport;
            row3.Controls.Add(_btnScan);
            row3.Controls.Add(_btnCancel);
            row3.Controls.Add(_btnExport);

            top.Controls.Add(row1);
            top.Controls.Add(row2);
            top.Controls.Add(row3);
            row1.BringToFront();

            _progress = new ProgressBar { Dock = DockStyle.Top, Height = 18 };
            _lblStat = new Label { Text = "就绪", Dock = DockStyle.Top, Height = 22, Padding = new Padding(4, 3, 0, 0) };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, AllowUserToResizeRows = false
            };
            _grid.Columns.Add("host", "主机");
            _grid.Columns.Add("port", "端口");
            _grid.Columns.Add("status", "状态");
            _grid.Columns.Add("service", "服务名");
            _grid.Columns.Add("ms", "连接耗时 ms");
            _grid.Columns["port"].FillWeight = 50;
            _grid.Columns["ms"].FillWeight = 60;

            var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
            main.Controls.Add(_grid);
            main.Controls.Add(_progress);
            main.Controls.Add(_lblStat);
            _grid.BringToFront();

            Controls.Add(main);
            Controls.Add(top);
            top.BringToFront();
        }

        private async void OnScan(object sender, EventArgs e)
        {
            if (_scanning) return;
            var hosts = _txtHosts.Text.Split(new[] { ',', '，', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(h => h.Trim()).Distinct().ToList();
            if (hosts.Count == 0)
            {
                MessageBox.Show("请输入至少一个目标主机", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int start, end, conc;
            if (!int.TryParse(_txtStart.Text.Trim(), out start) || !int.TryParse(_txtEnd.Text.Trim(), out end)
                || start < 1 || end > 65535 || start > end)
            {
                MessageBox.Show("端口范围无效（1-65535，开始≤结束）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!int.TryParse(_txtConcurrency.Text.Trim(), out conc)) conc = 200;
            conc = Math.Max(1, Math.Min(1000, conc));

            // 公网目标提示仅用于授权测试
            if (hosts.Any(IsPublicIp))
            {
                var r = MessageBox.Show("检测到目标包含公网 IP，端口扫描请确保已获授权，仅用于授权测试！\n是否继续？",
                    "授权确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            _scanning = true;
            _btnScan.Enabled = false;
            _btnCancel.Enabled = true;
            _btnExport.Enabled = false;
            _grid.Rows.Clear();
            _results.Clear();
            _openCount = _doneCount = 0;
            _totalCount = hosts.Count * (end - start + 1);
            _progress.Value = 0;
            _lblStat.Text = "扫描中… 共 " + _totalCount + " 个目标端口";
            _cts = new CancellationTokenSource();

            try
            {
                await Task.Run(() => RunScan(hosts, start, end, conc, _cts.Token));
                _lblStat.Text = "扫描完成：开放端口 " + _openCount + " 个 / 已扫描 " + _doneCount + " 个";
            }
            catch (OperationCanceledException)
            {
                _lblStat.Text = "已取消：开放端口 " + _openCount + " 个 / 已扫描 " + _doneCount + " 个";
            }
            catch (Exception ex)
            {
                _lblStat.Text = "扫描异常";
                MessageBox.Show("扫描失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _scanning = false;
                _btnScan.Enabled = true;
                _btnCancel.Enabled = false;
                _btnExport.Enabled = _results.Count > 0;
                _cts.Dispose();
                _cts = null;
            }
        }

        private static bool IsPublicIp(string host)
        {
            try
            {
                var parts = host.Split('.');
                if (parts.Length != 4) return false; // 域名或格式不同，不按公网 IP 处理
                int a = int.Parse(parts[0]), b = int.Parse(parts[1]);
                if (a == 10 || a == 127) return false;
                if (a == 192 && b == 168) return false;
                if (a == 172 && b >= 16 && b <= 31) return false;
                if (a == 169 && b == 254) return false;
                return a > 0 && a < 255;
            }
            catch { return false; }
        }

        private void RunScan(List<string> hosts, int start, int end, int conc, CancellationToken ct)
        {
            var queue = new ConcurrentQueue<Tuple<string, int>>();
            foreach (var h in hosts)
                for (int p = start; p <= end; p++)
                    queue.Enqueue(Tuple.Create(h, p));

            var options = new ParallelOptions { MaxDegreeOfParallelism = conc, CancellationToken = ct };
            Parallel.ForEach(queue.CollectionItems(), options, item =>
            {
                ct.ThrowIfCancellationRequested();
                CheckPort(item.Item1, item.Item2);
                int done = Interlocked.Increment(ref _doneCount);
                InvokeSafe(() =>
                {
                    _progress.Value = Math.Min(100, done * 100 / _totalCount);
                    _lblStat.Text = "扫描中… 已扫描 " + done + "/" + _totalCount + "，开放 " + _openCount + " 个";
                });
            });
        }

        private void CheckPort(string host, int port)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                using (var client = new TcpClient())
                {
                    var connectTask = client.ConnectAsync(host, port);
                    // 800ms 连接超时
                    if (!connectTask.Wait(800))
                    {
                        try { client.Close(); } catch { }
                        return; // 超时视为关闭
                    }
                    sw.Stop();
                    if (client.Connected)
                    {
                        Interlocked.Increment(ref _openCount);
                        string svc;
                        Services.TryGetValue(port, out svc);
                        var row = new ScanRow
                        {
                            Host = host, Port = port, Service = svc ?? "未知",
                            Ms = sw.ElapsedMilliseconds
                        };
                        lock (_results) _results.Add(row);
                        InvokeSafe(() => _grid.Rows.Add(host, port, "开放", row.Service, row.Ms));
                    }
                }
            }
            catch { /* 连接失败=关闭，忽略 */ }
        }

        private void InvokeSafe(Action a)
        {
            try { Invoke(a); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void OnExport(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "port_scan.csv" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("主机,端口,状态,服务名,连接耗时ms");
                    lock (_results)
                        foreach (var r in _results.OrderBy(r => r.Host).ThenBy(r => r.Port))
                            sb.AppendLine(r.Host + "," + r.Port + ",开放," + r.Service + "," + r.Ms);
                    // BOM 保证 Excel 正确识别 UTF-8
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出到 " + dlg.FileName, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private class ScanRow
        {
            public string Host;
            public int Port;
            public string Service;
            public long Ms;
        }
    }

    // ConcurrentQueue 快照扩展（避免并发枚举异常）
    internal static class Ext
    {
        public static IEnumerable<T> CollectionItems<T>(this ConcurrentQueue<T> q) { return q.ToArray(); }
    }
}
