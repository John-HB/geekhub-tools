using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PortTool
{
    public class MainForm : Form
    {
        private TextBox _txtPort;
        private CheckBox _chkListenOnly;
        private Button _btnAll, _btnPort, _btnKill;
        private ListView _lv;
        private Label _lblStatus;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "端口占用排查";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 560);
            Size = new Size(920, 620);

            BuildUi();
            RefreshAll();
        }

        // 一条 netstat 记录
        private class NetRow
        {
            public string Proto;
            public string Local;
            public string Remote;
            public string State;
            public int Pid;
        }

        private void BuildUi()
        {
            var top = new Panel { Left = 0, Top = 0, Width = ClientSize.Width, Height = 40, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var lbl = new Label { Text = "端口号：", AutoSize = true, Left = 12, Top = 11 };
            _txtPort = new TextBox { Left = 72, Top = 7, Width = 110 };
            _btnPort = new Button { Text = "查询端口", Left = 192, Top = 6, Width = 90, Height = 28 };
            _btnAll = new Button { Text = "刷新全部", Left = 290, Top = 6, Width = 90, Height = 28 };
            _chkListenOnly = new CheckBox { Text = "仅显示监听中（LISTENING）", AutoSize = true, Left = 400, Top = 10 };
            _btnPort.Click += (s, e) => QueryPort();
            _btnAll.Click += (s, e) => RefreshAll();
            _txtPort.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; QueryPort(); } };
            top.Controls.AddRange(new Control[] { lbl, _txtPort, _btnPort, _btnAll, _chkListenOnly });

            _lv = new ListView
            {
                Left = 0, Top = 40,
                Width = ClientSize.Width,
                Height = ClientSize.Height - 40 - 68,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, MultiSelect = false, GridLines = true
            };
            _lv.Columns.Add("协议", 60);
            _lv.Columns.Add("本地地址", 190);
            _lv.Columns.Add("远程地址", 190);
            _lv.Columns.Add("状态", 120);
            _lv.Columns.Add("PID", 70, HorizontalAlignment.Right);
            _lv.Columns.Add("进程名", 180);

            var bottom = new Panel { Left = 0, Top = ClientSize.Height - 68, Width = ClientSize.Width, Height = 68, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            _btnKill = new Button { Text = "结束进程", Left = 12, Top = 6, Width = 100, Height = 30, Enabled = false };
            _btnKill.Click += (s, e) => KillSelected();
            var hint = new Label
            {
                Text = "选中一行后可结束对应进程；System 等系统进程不允许结束。\n提示：结束其他用户的进程或系统服务可能需要管理员权限。",
                Left = 124, Top = 6, Width = bottom.Width - 136, Height = 56,
                ForeColor = Color.DimGray
            };
            bottom.Controls.Add(_btnKill);
            bottom.Controls.Add(hint);

            _lblStatus = new Label { Text = "", Left = 12, Top = ClientSize.Height - 68 - 22, Width = ClientSize.Width - 24, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, AutoEllipsis = true };

            _lv.SelectedIndexChanged += (s, e) => _btnKill.Enabled = _lv.SelectedItems.Count > 0;

            Controls.Add(top);
            Controls.Add(_lv);
            Controls.Add(_lblStatus);
            Controls.Add(bottom);
            _lblStatus.BringToFront();
        }

        private void RefreshAll()
        {
            RunNetstatTask(-1);
        }

        private void QueryPort()
        {
            string s = _txtPort.Text.Trim();
            int port;
            if (!int.TryParse(s, out port) || port < 1 || port > 65535)
            {
                MessageBox.Show("请输入 1~65535 之间的有效端口号。", "输入无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            RunNetstatTask(port);
        }

        private void RunNetstatTask(int portFilter)
        {
            _btnAll.Enabled = false;
            _btnPort.Enabled = false;
            _lblStatus.Text = "正在执行 netstat -ano …";

            Task.Run(() =>
            {
                string output;
                try { output = RunNetstat(); }
                catch (Exception ex)
                {
                    SafeInvoke(() => { _lblStatus.Text = "执行 netstat 失败：" + ex.Message; SetBusy(false); });
                    return;
                }

                var rows = ParseNetstat(output);
                var names = GetProcessNames();

                int total = rows.Count;
                if (portFilter > 0)
                    rows.RemoveAll(r => LocalPort(r.Local) != portFilter);
                if (_chkListenOnly.Checked)
                    rows.RemoveAll(r => !string.Equals(r.State, "LISTENING", StringComparison.OrdinalIgnoreCase));

                var finalRows = rows;
                SafeInvoke(() =>
                {
                    _lv.Items.Clear();
                    foreach (var r in finalRows)
                    {
                        string proc;
                        names.TryGetValue(r.Pid, out proc);
                        if (string.IsNullOrEmpty(proc)) proc = "(已退出或不可见)";
                        var item = new ListViewItem(r.Proto) { Tag = r };
                        item.SubItems.Add(r.Local);
                        item.SubItems.Add(r.Remote);
                        item.SubItems.Add(r.State);
                        item.SubItems.Add(r.Pid.ToString());
                        item.SubItems.Add(proc);
                        _lv.Items.Add(item);
                    }
                    string filterDesc = portFilter > 0 ? "端口 " + portFilter : "全部连接";
                    if (_chkListenOnly.Checked) filterDesc += "（仅监听）";
                    _lblStatus.Text = filterDesc + "：显示 " + finalRows.Count + " 条 / 原始 " + total + " 条。";
                    SetBusy(false);
                });
            });
        }

        private void SetBusy(bool notBusy)
        {
            _btnAll.Enabled = notBusy;
            _btnPort.Enabled = notBusy;
        }

        // ---------- netstat ----------
        private static string RunNetstat()
        {
            var psi = new ProcessStartInfo("netstat.exe", "-ano")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.GetEncoding(936) // 中文系统输出为 GBK
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(10000);
                return output;
            }
        }

        private static List<NetRow> ParseNetstat(string output)
        {
            var list = new List<NetRow>();
            foreach (var raw in output.Split('\n'))
            {
                var line = raw.TrimEnd('\r').Trim();
                if (line.Length == 0) continue;
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4) continue;
                string proto = parts[0].ToUpperInvariant();
                if (proto != "TCP" && proto != "UDP") continue; // 跳过表头等非数据行

                var row = new NetRow { Proto = proto, Local = parts[1], Remote = parts.Length > 2 ? parts[2] : "*:*" };
                if (proto == "TCP")
                {
                    if (parts.Length < 5) continue;
                    row.State = parts[3];
                    int pid;
                    if (!int.TryParse(parts[4], out pid)) continue;
                    row.Pid = pid;
                }
                else
                {
                    if (parts.Length < 4) continue;
                    row.State = "（UDP 无状态）";
                    int pid;
                    if (!int.TryParse(parts[3], out pid)) continue;
                    row.Pid = pid;
                }
                list.Add(row);
            }
            return list;
        }

        private static int LocalPort(string addr)
        {
            if (string.IsNullOrEmpty(addr)) return -1;
            int idx = addr.LastIndexOf(':');
            int p;
            if (idx >= 0 && int.TryParse(addr.Substring(idx + 1), out p)) return p;
            return -1;
        }

        private static Dictionary<int, string> GetProcessNames()
        {
            var dict = new Dictionary<int, string>();
            foreach (var p in Process.GetProcesses())
            {
                try { dict[p.Id] = p.ProcessName; }
                catch { }
                try { p.Dispose(); }
                catch { }
            }
            return dict;
        }

        // ---------- 结束进程 ----------
        private void KillSelected()
        {
            if (_lv.SelectedItems.Count == 0) return;
            var row = _lv.SelectedItems[0].Tag as NetRow;
            if (row == null) return;

            if (row.Pid <= 4) // 0=Idle 4=System
            {
                MessageBox.Show("PID " + row.Pid + " 是系统关键进程（System/Idle），不允许结束。",
                    "禁止操作", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string procName;
            if (!GetProcessNames().TryGetValue(row.Pid, out procName)) procName = "(未知)";

            var confirm = MessageBox.Show(
                "确定结束进程吗？\n\nPID：" + row.Pid + "\n进程名：" + procName + "\n本地地址：" + row.Local +
                "\n\n该进程未保存的数据可能丢失。",
                "确认结束进程", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using (var p = Process.GetProcessById(row.Pid))
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
                MessageBox.Show("进程 " + row.Pid + "（" + procName + "）已结束。", "完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("结束进程失败：可能需要管理员权限，或进程已经退出。\n\n" + ex.Message,
                    "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshAll();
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
