using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UrlMonitor
{
    public class MainForm : Form
    {
        private const int TimeoutSec = 10;

        private ListBox _lstUrls;
        private TextBox _txtNewUrl;
        private TextBox _txtInterval;
        private Button _btnToggle;
        private DataGridView _grid;
        private TextBox _txtLog;
        private System.Windows.Forms.Timer _timer;
        private bool _running;
        private int _checking; // 防止上一轮未完成时重入
        private readonly List<UrlEntry> _entries = new List<UrlEntry>();
        private bool _allowClose = false; // 关闭按钮=隐藏到托盘
        private NotifyIcon _tray;
        private ContextMenu _trayMenu;

        [DllImport("user32.dll")]
        private static extern bool FlashWindow(IntPtr hWnd, bool bInvert);

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "URL 可用性监控";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(940, 600);
            MinimumSize = new Size(800, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();
            BuildTray();
            _timer = new System.Windows.Forms.Timer();
            _timer.Tick += OnTick;
        }

        private void BuildLayout()
        {
            var manage = new GroupBox { Text = "URL 列表管理", Dock = DockStyle.Top, Height = 100, Padding = new Padding(8) };
            var left = new Panel { Dock = DockStyle.Fill };
            _lstUrls = new ListBox { Dock = DockStyle.Fill };
            var right = new Panel { Dock = DockStyle.Right, Width = 300 };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, WrapContents = false };
            _txtNewUrl = new TextBox { Width = 280 };
            flow.Controls.Add(_txtNewUrl);
            var flowBtn = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, WrapContents = false };
            var btnAdd = new Button { Text = "添加", Width = 70 };
            btnAdd.Click += OnAddUrl;
            var btnDel = new Button { Text = "删除选中", Width = 90 };
            btnDel.Click += (s, e) =>
            {
                if (_lstUrls.SelectedIndex >= 0)
                {
                    var url = (string)_lstUrls.SelectedItem;
                    _entries.RemoveAll(x => x.Url == url);
                    _lstUrls.Items.RemoveAt(_lstUrls.SelectedIndex);
                    RefreshGrid();
                }
            };
            var btnEdit = new Button { Text = "编辑选中", Width = 90 };
            btnEdit.Click += OnEditUrl;
            flowBtn.Controls.AddRange(new Control[] { btnAdd, btnDel, btnEdit });
            right.Controls.Add(flow);
            right.Controls.Add(flowBtn);
            left.Controls.Add(_lstUrls);
            manage.Controls.Add(left);
            manage.Controls.Add(right);

            var ctl = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false, Padding = new Padding(8, 4, 0, 0) };
            ctl.Controls.Add(new Label { Text = "间隔(秒,≥5):", AutoSize = true, Margin = new Padding(0, 8, 2, 0) });
            _txtInterval = new TextBox { Width = 50, Text = "30" };
            ctl.Controls.Add(_txtInterval);
            _btnToggle = new Button { Text = "开始监控", Width = 96 };
            _btnToggle.Click += OnToggle;
            ctl.Controls.Add(_btnToggle);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, AllowUserToResizeRows = false, MultiSelect = false
            };
            _grid.Columns.Add("url", "URL");
            _grid.Columns.Add("status", "当前状态");
            _grid.Columns.Add("latency", "最近延迟 ms");
            _grid.Columns.Add("code", "状态码");
            _grid.Columns.Add("last", "最后检查时间");
            _grid.Columns.Add("fails", "连续失败");
            _grid.Columns["url"].FillWeight = 40;
            _grid.Columns["latency"].FillWeight = 50;
            _grid.Columns["last"].FillWeight = 60;
            _grid.CellDoubleClick += OnRowDouble;
            _grid.CellFormatting += OnCellFormat;

            _txtLog = new TextBox
            {
                Multiline = true, Dock = DockStyle.Bottom, Height = 120, ReadOnly = true,
                Font = new Font("Consolas", 9F), BackColor = Color.White, ScrollBars = ScrollBars.Vertical
            };

            var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            main.Controls.Add(_grid);
            main.Controls.Add(ctl);
            ctl.BringToFront();

            Controls.Add(_txtLog);
            Controls.Add(main);
            Controls.Add(manage);
            main.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
        }

        private void BuildTray()
        {
            _tray = new NotifyIcon
            {
                Icon = Icon,
                Text = "URL 可用性监控",
                Visible = true
            };
            _trayMenu = new ContextMenu();
            _trayMenu.MenuItems.Add("显示主窗口", (s, e) => ShowFromTray());
            _trayMenu.MenuItems.Add("退出", (s, e) =>
            {
                _allowClose = true;
                Close();
            });
            _tray.ContextMenu = _trayMenu;
            _tray.DoubleClick += (s, e) => ShowFromTray();
        }

        private void ShowFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void OnAddUrl(object sender, EventArgs e)
        {
            var url = _txtNewUrl.Text.Trim();
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("URL 需以 http:// 或 https:// 开头", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_entries.Any(x => x.Url == url))
            {
                MessageBox.Show("该 URL 已存在", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var entry = new UrlEntry { Url = url, Status = "…检查中" };
            _entries.Add(entry);
            _lstUrls.Items.Add(url);
            _txtNewUrl.Clear();
            RefreshGrid();
        }

        private void OnEditUrl(object sender, EventArgs e)
        {
            int idx = _lstUrls.SelectedIndex;
            if (idx < 0)
            {
                MessageBox.Show("请先在左侧列表选中一条 URL", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var old = (string)_lstUrls.SelectedItem;
            var nu = Prompt("修改 URL：", old);
            if (string.IsNullOrWhiteSpace(nu) || nu.Trim() == old) return;
            nu = nu.Trim();
            if (!nu.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !nu.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("URL 需以 http:// 或 https:// 开头", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var entry = _entries.First(x => x.Url == old);
            entry.Url = nu;
            entry.Status = "…检查中";
            entry.Fails = 0;
            entry.Code = "";
            entry.Latency = -1;
            _lstUrls.Items[idx] = nu;
            RefreshGrid();
        }

        private void OnToggle(object sender, EventArgs e)
        {
            if (_running)
            {
                _timer.Stop();
                _running = false;
                _btnToggle.Text = "开始监控";
                Log("已停止监控");
                return;
            }
            if (_entries.Count == 0)
            {
                MessageBox.Show("请先添加要监控的 URL", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int sec;
            if (!int.TryParse(_txtInterval.Text.Trim(), out sec) || sec < 5)
            {
                MessageBox.Show("间隔必须 ≥ 5 秒", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _timer.Interval = sec * 1000;
            _running = true;
            _btnToggle.Text = "停止监控";
            Log("开始监控，间隔 " + sec + " 秒，共 " + _entries.Count + " 个 URL");
            _ = CheckAll(); // 立即首轮检测
            _timer.Start();
        }

        private async void OnTick(object sender, EventArgs e)
        {
            if (_checking > 0) return; // 上轮未完成，跳过本轮
            await CheckAll();
        }

        private async Task CheckAll()
        {
            _checking++;
            try
            {
                foreach (var entry in _entries.ToList())
                {
                    var result = await Task.Run(() => CheckUrl(entry.Url));
                    bool wasOk = entry.LastOk;
                    var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    entry.Latency = result.Item1;
                    entry.Code = result.Item2;
                    entry.LastCheck = now;
                    entry.LastOk = result.Item1 >= 0;
                    entry.Status = entry.LastOk ? "✓正常" : "✗异常";
                    entry.History.Add(new HistoryItem
                    {
                        Time = now, Ok = entry.LastOk, Latency = result.Item1, Code = result.Item2
                    });
                    if (entry.History.Count > 10) entry.History.RemoveAt(0);
                    if (!entry.LastOk) entry.Fails++; else entry.Fails = 0;

                    RefreshGrid();
                    Log(string.Format("[{0}] {1} -> {2} {3} {4}", now, entry.Url,
                        entry.Status, entry.Code, result.Item1 >= 0 ? result.Item1 + "ms" : ""));

                    // 状态切换：提示音 + 闪烁窗口
                    if (entry.History.Count > 1 && wasOk != entry.LastOk)
                    {
                        Log("★ 状态变化：" + entry.Url + " " + (wasOk ? "正常→异常" : "异常→正常"));
                        try
                        {
                            SystemSounds.Exclamation.Play();
                        }
                        catch { }
                        FlashWindow(Handle, false);
                    }
                }
            }
            finally
            {
                _checking--;
            }
        }

        // 内置简易输入框（避免依赖 System.VisualBasic）
        private static string Prompt(string title, string defaultValue)
        {
            using (var f = new Form
            {
                Text = title, FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false, ClientSize = new Size(440, 90)
            })
            {
                var txt = new TextBox { Left = 12, Top = 15, Width = 400, Text = defaultValue };
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 250, Top = 50, Width = 75 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 337, Top = 50, Width = 75 };
                f.Controls.AddRange(new Control[] { txt, ok, cancel });
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                return f.ShowDialog() == DialogResult.OK ? txt.Text : null;
            }
        }

        // HEAD 优先，失败回退 GET；返回 (延迟ms, 状态码)，延迟<0 表示失败
        private static Tuple<int, string> CheckUrl(string url)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var resp = Send(url, "HEAD");
                using (resp) { sw.Stop(); return Tuple.Create((int)sw.ElapsedMilliseconds, ((int)resp.StatusCode).ToString()); }
            }
            catch
            {
                try
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var resp = Send(url, "GET");
                    using (resp) { sw.Stop(); return Tuple.Create((int)sw.ElapsedMilliseconds, ((int)resp.StatusCode).ToString()); }
                }
                catch (Exception ex2)
                {
                    var code = "";
                    var we = ex2 as WebException;
                    if (we != null && we.Response is HttpWebResponse)
                        code = ((int)((HttpWebResponse)we.Response).StatusCode).ToString();
                    return Tuple.Create(-1, code.Length > 0 ? code : ex2.Message);
                }
            }
        }

        private static HttpWebResponse Send(string url, string method)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = TimeoutSec * 1000;
            req.ReadWriteTimeout = TimeoutSec * 1000;
            req.AllowAutoRedirect = true;
            req.UserAgent = "GeekHub-UrlMonitor/1.0";
            if (method == "HEAD") req.AllowAutoRedirect = true;
            return (HttpWebResponse)req.GetResponse();
        }

        private void RefreshGrid()
        {
            string selUrl = null;
            if (_grid.CurrentRow != null)
                selUrl = Convert.ToString(_grid.CurrentRow.Cells[0].Value);
            _grid.Rows.Clear();
            foreach (var e in _entries)
                _grid.Rows.Add(e.Url, e.Status,
                    e.Latency < 0 ? "-" : e.Latency.ToString(),
                    e.Code, e.LastCheck, e.Fails);
            // 恢复选中
            if (selUrl != null)
                foreach (DataGridViewRow r in _grid.Rows)
                    if (Convert.ToString(r.Cells[0].Value) == selUrl) { r.Selected = true; break; }
        }

        private void OnCellFormat(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex != 1 || e.RowIndex < 0) return;
            var v = Convert.ToString(e.Value);
            if (v == "✓正常") e.CellStyle.ForeColor = Color.Green;
            else if (v == "✗异常") e.CellStyle.ForeColor = Color.Red;
            else e.CellStyle.ForeColor = Color.Gray;
        }

        private void OnRowDouble(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var url = Convert.ToString(_grid.Rows[e.RowIndex].Cells[0].Value);
            var entry = _entries.FirstOrDefault(x => x.Url == url);
            if (entry == null) return;
            var sb = new StringBuilder();
            sb.AppendLine("最近 " + entry.History.Count + " 次检查历史：" + url);
            sb.AppendLine();
            for (int i = entry.History.Count - 1; i >= 0; i--)
            {
                var h = entry.History[i];
                sb.AppendLine(h.Time + "  " + (h.Ok ? "✓正常" : "✗异常") + "  " +
                    (h.Latency >= 0 ? h.Latency + " ms" : "-") + "  " + h.Code);
            }
            MessageBox.Show(sb.ToString(), "检查历史", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Log(string msg)
        {
            _txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                // 关闭按钮 = 最小化到托盘
                e.Cancel = true;
                Hide();
                _tray.ShowBalloonTip(1500, "URL 可用性监控", "已最小化到托盘，双击图标还原。", ToolTipIcon.Info);
                return;
            }
            _timer?.Stop();
            _timer?.Dispose();
            _tray?.Dispose();
            base.OnFormClosing(e);
        }
    }

    public class UrlEntry
    {
        public string Url;
        public string Status = "…检查中";
        public int Latency = -1;
        public string Code = "";
        public string LastCheck = "";
        public int Fails;
        public bool LastOk;
        public List<HistoryItem> History = new List<HistoryItem>();
    }

    public class HistoryItem
    {
        public string Time;
        public bool Ok;
        public int Latency;
        public string Code;
    }
}
