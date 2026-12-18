using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace DiskAnalyzer
{
    public class MainForm : Form
    {
        // 单个一级子项
        private class Entry
        {
            public string Name;
            public string FullPath;
            public bool IsDir;
            public long Size;
            public double Percent;
        }

        private ComboBox _cmbTarget;
        private Button _btnBrowse, _btnScan, _btnCancel, _btnUp;
        private Label _lblPath, _lblStatus, _lblTotal;
        private ListView _lv;
        private Timer _uiTimer;
        private CancellationTokenSource _cts;
        private bool _scanning;
        private string _currentPath;
        // 扫描进度计数（后台线程写，UI Timer 读）
        private long _progressFiles;
        private long _progressBytes;
        private int _progressDenied;
        private long _progressEntries;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "磁盘空间分析";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(820, 560);
            Size = new Size(880, 640);

            BuildUi();

            _uiTimer = new Timer { Interval = 300 };
            _uiTimer.Tick += UiTimer_Tick;

            FormClosing += (s, e) => { try { if (_cts != null) _cts.Cancel(); _uiTimer.Stop(); } catch { } };
        }

        private void BuildUi()
        {
            var top = new Panel { Left = 0, Top = 0, Width = ClientSize.Width, Height = 40, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var lbl = new Label { Text = "目标：", AutoSize = true, Left = 12, Top = 11 };
            _cmbTarget = new ComboBox { Left = 60, Top = 7, Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };
            _btnBrowse = new Button { Text = "浏览文件夹…", Left = 400, Top = 6, Width = 100, Height = 28 };
            _btnScan = new Button { Text = "开始扫描", Left = 508, Top = 6, Width = 90, Height = 28 };
            _btnCancel = new Button { Text = "取消扫描", Left = 604, Top = 6, Width = 90, Height = 28, Enabled = false };
            _btnUp = new Button { Text = "返回上级", Left = 700, Top = 6, Width = 90, Height = 28, Enabled = false };
            _btnBrowse.Click += (s, e) => BrowseFolder();
            _btnScan.Click += (s, e) => StartScan();
            _btnCancel.Click += (s, e) => { try { if (_cts != null) _cts.Cancel(); } catch { } };
            _btnUp.Click += (s, e) => GoUp();
            top.Controls.AddRange(new Control[] { lbl, _cmbTarget, _btnBrowse, _btnScan, _btnCancel, _btnUp });

            _lblPath = new Label
            {
                Text = "请选择盘符或文件夹，然后点击「开始扫描」。",
                Left = 12, Top = 44,
                Width = ClientSize.Width - 24, Height = 20,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.DimGray,
                AutoEllipsis = true
            };

            _lv = new ListView
            {
                Left = 0, Top = 66,
                Width = ClientSize.Width,
                Height = ClientSize.Height - 66 - 50,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, MultiSelect = false,
                OwnerDraw = true,
                AllowColumnReorder = false
            };
            _lv.Columns.Add("名称", 300);
            _lv.Columns.Add("大小", 110, HorizontalAlignment.Right);
            _lv.Columns.Add("占比", 70, HorizontalAlignment.Right);
            _lv.Columns.Add("空间条形图", 280);
            _lv.DrawColumnHeader += (s, e) => e.DrawDefault = true;
            _lv.DrawItem += Lv_DrawItem;
            _lv.DrawSubItem += Lv_DrawSubItem;
            _lv.MouseDoubleClick += Lv_MouseDoubleClick;

            _lblStatus = new Label { Text = "", Left = 12, Top = ClientSize.Height - 38, Width = 480, Anchor = AnchorStyles.Bottom | AnchorStyles.Left, AutoEllipsis = true };
            _lblTotal = new Label { Text = "", Left = 500, Top = ClientSize.Height - 38, Width = ClientSize.Width - 512, Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleRight };

            Controls.Add(top);
            Controls.Add(_lblPath);
            Controls.Add(_lv);
            Controls.Add(_lblStatus);
            Controls.Add(_lblTotal);

            LoadDrives();
        }

        private class TargetOption
        {
            public string Display;
            public string Path;
            public override string ToString() { return Display; }
        }

        private void LoadDrives()
        {
            _cmbTarget.Items.Clear();
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    string name = d.Name;
                    string label = d.VolumeLabel;
                    _cmbTarget.Items.Add(new TargetOption
                    {
                        Display = name + "  " + (string.IsNullOrEmpty(label) ? "" : "(" + label + ")"),
                        Path = name
                    });
                }
            }
            catch { }
            if (_cmbTarget.Items.Count > 0)
            {
                int cIdx = -1;
                for (int i = 0; i < _cmbTarget.Items.Count; i++)
                    if (((TargetOption)_cmbTarget.Items[i]).Path.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) { cIdx = i; break; }
                _cmbTarget.SelectedIndex = cIdx >= 0 ? cIdx : 0;
            }
        }

        private void BrowseFolder()
        {
            using (var dlg = new FolderBrowserDialog { Description = "选择要分析的文件夹" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                // 浏览到的路径插入下拉框最前面并选中
                _cmbTarget.Items.Insert(0, new TargetOption { Display = dlg.SelectedPath, Path = dlg.SelectedPath });
                _cmbTarget.SelectedIndex = 0;
            }
        }

        private string SelectedPath()
        {
            var opt = _cmbTarget.SelectedItem as TargetOption;
            return opt != null ? opt.Path : null;
        }

        // ---------- 扫描 ----------
        private void StartScan()
        {
            if (_scanning) return;
            string path = SelectedPath();
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            {
                MessageBox.Show("目录不存在或无法访问：\n" + path, "路径无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Scan(path);
        }

        private void GoUp()
        {
            if (_scanning || string.IsNullOrEmpty(_currentPath)) return;
            var parent = Directory.GetParent(_currentPath);
            if (parent == null || !parent.Exists)
            {
                MessageBox.Show("已经是根目录，没有上级了。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Scan(parent.FullName);
        }

        private void Scan(string path)
        {
            _scanning = true;
            _cts = new CancellationTokenSource();
            _progressFiles = 0; _progressBytes = 0; _progressDenied = 0; _progressEntries = 0;
            _btnScan.Enabled = false;
            _btnBrowse.Enabled = false;
            _cmbTarget.Enabled = false;
            _btnUp.Enabled = false;
            _btnCancel.Enabled = true;
            _lblPath.Text = "当前目录：" + path;
            _lblStatus.Text = "扫描中…";
            _lv.Items.Clear();
            _uiTimer.Start();

            var token = _cts.Token;
            Task.Run(() =>
            {
                List<Entry> entries = null;
                long total = 0;
                string error = null;
                try
                {
                    entries = new List<Entry>();
                    var di = new DirectoryInfo(path);
                    foreach (var fs in di.EnumerateFileSystemInfos())
                    {
                        token.ThrowIfCancellationRequested();
                        var e = new Entry { Name = fs.Name, FullPath = fs.FullName, IsDir = fs is DirectoryInfo };
                        if (e.IsDir)
                        {
                            var dinf = (DirectoryInfo)fs;
                            e.Size = DirSize(dinf, token);
                        }
                        else
                        {
                            try { e.Size = ((FileInfo)fs).Length; }
                            catch { e.Size = 0; _progressDenied++; }
                        }
                        total += e.Size;
                        entries.Add(e);
                        System.Threading.Interlocked.Increment(ref _progressEntries);
                    }
                    entries.Sort((a, b) => b.Size.CompareTo(a.Size));
                    if (total > 0)
                        foreach (var e in entries) e.Percent = (double)e.Size / total * 100.0;
                }
                catch (OperationCanceledException) { entries = null; }
                catch (UnauthorizedAccessException) { error = "无权限访问该目录"; }
                catch (IOException ex) { error = "读取目录失败：" + ex.Message; }
                catch (Exception ex) { error = "扫描失败：" + ex.Message; }

                var eFinal = entries;
                var err = error;
                var totalFinal = total;
                SafeInvoke(() =>
                {
                    _uiTimer.Stop();
                    _scanning = false;
                    _btnScan.Enabled = true;
                    _btnBrowse.Enabled = true;
                    _cmbTarget.Enabled = true;
                    _btnCancel.Enabled = false;
                    _btnUp.Enabled = Directory.GetParent(path) != null;

                    if (err != null)
                    {
                        _lblStatus.Text = err;
                        return;
                    }
                    if (eFinal == null)
                    {
                        _lblStatus.Text = "扫描已取消。";
                        return;
                    }
                    _currentPath = path;
                    FillList(eFinal, totalFinal);
                });
            }, token);
        }

        // 递归统计子目录总大小，跳过无权限/占用项
        private long DirSize(DirectoryInfo dir, CancellationToken token)
        {
            long total = 0;
            try
            {
                foreach (var f in dir.EnumerateFiles())
                {
                    token.ThrowIfCancellationRequested();
                    try { total += f.Length; System.Threading.Interlocked.Increment(ref _progressFiles); }
                    catch { System.Threading.Interlocked.Increment(ref _progressDenied); }
                }
                foreach (var d in dir.EnumerateDirectories())
                {
                    token.ThrowIfCancellationRequested();
                    total += DirSize(d, token);
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (UnauthorizedAccessException) { System.Threading.Interlocked.Increment(ref _progressDenied); }
            catch (IOException) { System.Threading.Interlocked.Increment(ref _progressDenied); }
            return total;
        }

        private void FillList(List<Entry> entries, long total)
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var e in entries)
            {
                var item = new ListViewItem(e.IsDir ? "[目录] " + e.Name : e.Name) { Tag = e };
                item.SubItems.Add(FormatSize(e.Size));
                item.SubItems.Add(total > 0 ? e.Percent.ToString("F1") + "%" : "-");
                item.SubItems.Add(""); // 条形图列由 OwnerDraw 绘制
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
            _lblStatus.Text = "扫描完成，共 " + entries.Count + " 个子项。双击目录可进入，点「返回上级」回退。";
            _lblTotal.Text = "总大小：" + FormatSize(total)
                + (_progressDenied > 0 ? "（" + _progressDenied + " 个文件/目录无权限或读取失败，未计入）" : "");
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            _lblStatus.Text = "扫描中… 已遍历 " + _progressFiles.ToString("N0") + " 个文件，累计 "
                + FormatSize(System.Threading.Interlocked.Read(ref _progressBytes) + BytesSoFarEstimate())
                + "，处理 " + _progressEntries.ToString("N0") + " 个一级子项"
                + (_progressDenied > 0 ? "，跳过无权限 " + _progressDenied : "");
        }

        // 一级子项的累计大小用 entries 总和近似；遍历文件数即时反映
        private long BytesSoFarEstimate()
        {
            return System.Threading.Interlocked.Read(ref _progressBytes);
        }

        private void Lv_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (_scanning) return;
            var hit = _lv.HitTest(e.Location);
            if (hit.Item == null) return;
            var entry = hit.Item.Tag as Entry;
            if (entry != null && entry.IsDir && Directory.Exists(entry.FullPath))
                Scan(entry.FullPath);
            else if (entry != null && entry.IsDir)
                MessageBox.Show("该目录不存在或已被移动。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ---------- 自绘条形图列 ----------
        private void Lv_DrawItem(object sender, DrawListViewItemEventArgs e)
        {
            // 先铺行背景，避免 OwnerDraw 留白
            var back = (e.State & ListViewItemStates.Selected) != 0 ? SystemColors.Highlight : Color.White;
            using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
        }

        private void Lv_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if (e.ColumnIndex != 3)
            {
                e.DrawDefault = true;
                return;
            }
            var entry = e.Item.Tag as Entry;
            bool selected = e.Item.Selected;
            var back = selected ? SystemColors.Highlight : Color.White;
            using (var b = new SolidBrush(back)) e.Graphics.FillRectangle(b, e.Bounds);
            if (entry == null) return;

            int pad = 4;
            int barAreaW = e.Bounds.Width - 52;
            int barH = e.Bounds.Height - 8;
            int barW = (int)(Math.Min(100.0, entry.Percent) / 100.0 * Math.Max(0, barAreaW - pad * 2));
            var rect = new Rectangle(e.Bounds.X + pad, e.Bounds.Y + 4, Math.Max(0, barW), Math.Max(1, barH));
            Color barColor = entry.Percent > 80 ? Color.IndianRed : (entry.Percent > 50 ? Color.DarkOrange : Color.SteelBlue);
            using (var b = new SolidBrush(barColor)) e.Graphics.FillRectangle(b, rect);
            using (var pen = new Pen(Color.Gainsboro)) e.Graphics.DrawRectangle(pen, e.Bounds.X + pad, e.Bounds.Y + 4, Math.Max(0, barAreaW - pad * 2), Math.Max(1, barH));

            var textColor = selected ? Color.White : SystemColors.ControlText;
            TextRenderer.DrawText(e.Graphics, entry.Percent.ToString("F1") + "%", Font,
                new Rectangle(e.Bounds.Right - 54, e.Bounds.Y, 52, e.Bounds.Height),
                textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }

        // ---------- 工具 ----------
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

        private static string FormatSize(long bytes)
        {
            double b = bytes;
            if (b < 1024) return bytes + " B";
            if (b < 1024 * 1024) return (b / 1024).ToString("F1") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / (1024 * 1024)).ToString("F2") + " MB";
            if (b < 1024L * 1024 * 1024 * 1024) return (b / (1024L * 1024 * 1024)).ToString("F2") + " GB";
            return (b / (1024L * 1024 * 1024 * 1024)).ToString("F2") + " TB";
        }
    }
}
