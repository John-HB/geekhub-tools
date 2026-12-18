using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TempCleaner
{
    public class MainForm : Form
    {
        // 固定清理清单：只清理这些目录，绝不越界
        private CleanupLocation[] _locations;

        private ListView _lv;
        private Button _btnScan, _btnStop, _btnClean, _btnAll, _btnNone;
        private Label _lblStatus;
        private CancellationTokenSource _cts;
        private bool _busy;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "临时文件清理器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(820, 560);
            Size = new Size(900, 620);

            BuildUi();
            FormClosing += (s, e) => { try { if (_cts != null) _cts.Cancel(); } catch { } };
        }

        // ---------- 清理项 ----------
        private class CleanupLocation
        {
            public string Name;
            public string[] Paths;
            public long Bytes;
            public int Files;
            public ListViewItem Item;
            public bool AnyExists
            {
                get
                {
                    foreach (var p in Paths) if (Directory.Exists(p)) return true;
                    return false;
                }
            }
            public CleanupLocation(string name, string[] paths) { Name = name; Paths = paths; }
        }

        private CleanupLocation[] BuildLocations()
        {
            string temp = Path.GetTempPath();
            string winRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string chrome = Path.Combine(local, "Google", "Chrome", "User Data", "Default");
            string edge = Path.Combine(local, "Microsoft", "Edge", "User Data", "Default");
            return new[]
            {
                new CleanupLocation("用户临时文件夹（TEMP）", new[] { temp }),
                new CleanupLocation("系统临时文件夹（C:\\Windows\\Temp）", new[] { Path.Combine(winRoot, "Temp") }),
                new CleanupLocation("Chrome 浏览器缓存", new[] { Path.Combine(chrome, "Cache"), Path.Combine(chrome, "Cache_Data") }),
                new CleanupLocation("Edge 浏览器缓存", new[] { Path.Combine(edge, "Cache"), Path.Combine(edge, "Cache_Data") }),
                new CleanupLocation("Windows 更新下载缓存", new[] { Path.Combine(winRoot, "SoftwareDistribution", "Download") })
            };
        }

        private void BuildUi()
        {
            _locations = BuildLocations();

            var top = new Panel { Left = 0, Top = 0, Width = ClientSize.Width, Height = 40, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var tip = new Label { Text = "勾选要清理的项目（默认不勾选）：", AutoSize = true, Left = 12, Top = 11 };
            _btnScan = new Button { Text = "开始扫描", Left = 230, Top = 6, Width = 90, Height = 28 };
            _btnClean = new Button { Text = "开始清理", Left = 326, Top = 6, Width = 90, Height = 28 };
            _btnStop = new Button { Text = "停止", Left = 422, Top = 6, Width = 70, Height = 28, Enabled = false };
            _btnAll = new Button { Text = "全选", Left = 504, Top = 6, Width = 56, Height = 28 };
            _btnNone = new Button { Text = "全不选", Left = 566, Top = 6, Width = 66, Height = 28 };

            _btnScan.Click += (s, e) => StartScan();
            _btnClean.Click += (s, e) => StartClean();
            _btnStop.Click += (s, e) => { try { if (_cts != null) _cts.Cancel(); } catch { } };
            _btnAll.Click += (s, e) => SetAllChecks(true);
            _btnNone.Click += (s, e) => SetAllChecks(false);
            top.Controls.AddRange(new Control[] { tip, _btnScan, _btnClean, _btnStop, _btnAll, _btnNone });

            _lv = new ListView
            {
                Left = 0, Top = 40,
                Width = ClientSize.Width,
                Height = ClientSize.Height - 40 - 30,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, CheckBoxes = true, MultiSelect = false,
                GridLines = true
            };
            _lv.Columns.Add("清理项", 230);
            _lv.Columns.Add("大小", 100, HorizontalAlignment.Right);
            _lv.Columns.Add("文件数", 80, HorizontalAlignment.Right);
            _lv.Columns.Add("实际路径", 430);

            foreach (var loc in _locations)
            {
                var item = new ListViewItem(loc.Name);
                item.SubItems.Add("--");
                item.SubItems.Add("--");
                item.SubItems.Add(string.Join("  |  ", loc.Paths));
                loc.Item = item;
                _lv.Items.Add(item);
            }

            _lblStatus = new Label
            {
                Text = "请先点击「开始扫描」统计各项大小。",
                Left = 12, Top = ClientSize.Height - 26,
                Width = ClientSize.Width - 24,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoEllipsis = true
            };

            Controls.Add(top);
            Controls.Add(_lv);
            Controls.Add(_lblStatus);
        }

        private void SetAllChecks(bool on)
        {
            foreach (ListViewItem it in _lv.Items) it.Checked = on;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _btnScan.Enabled = !busy;
            _btnClean.Enabled = !busy;
            _btnAll.Enabled = !busy;
            _btnNone.Enabled = !busy;
            _btnStop.Enabled = busy;
        }

        // ---------- 扫描 ----------
        private void StartScan()
        {
            if (_busy) return;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            foreach (var loc in _locations) { loc.Bytes = 0; loc.Files = 0; }
            SetStatus("扫描中…");

            Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                long lastUi = -1000;
                try
                {
                    foreach (var loc in _locations)
                    {
                        token.ThrowIfCancellationRequested();
                        UpdateLoc(loc, "扫描中…");
                        foreach (var path in loc.Paths)
                        {
                            if (!Directory.Exists(path)) continue;
                            try { ScanDir(path, token, loc, sw, ref lastUi); }
                            catch (UnauthorizedAccessException) { }
                            catch (IOException) { }
                            catch (OperationCanceledException) { throw; }
                            catch { /* 单个路径失败跳过 */ }
                        }
                        UpdateLoc(loc, null);
                    }
                    SafeInvoke(() =>
                    {
                        SetStatus("扫描完成。勾选项目后点击「开始清理」。");
                        SetBusy(false);
                    });
                }
                catch (OperationCanceledException)
                {
                    foreach (var loc in _locations) UpdateLoc(loc, null);
                    SafeInvoke(() => { SetStatus("扫描已取消。"); SetBusy(false); });
                }
                catch (Exception ex)
                {
                    SafeInvoke(() => { SetStatus("扫描失败：" + ex.Message); SetBusy(false); });
                }
            }, token);
        }

        private void ScanDir(string dir, CancellationToken token, CleanupLocation loc, Stopwatch sw, ref long lastUi)
        {
            token.ThrowIfCancellationRequested();
            var di = new DirectoryInfo(dir);
            try
            {
                foreach (var f in di.GetFiles())
                {
                    try { loc.Bytes += f.Length; loc.Files++; }
                    catch { }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }

            try
            {
                foreach (var d in di.GetDirectories())
                {
                    token.ThrowIfCancellationRequested();
                    try { ScanDir(d.FullName, token, loc, sw, ref lastUi); }
                    catch (UnauthorizedAccessException) { }
                    catch (IOException) { }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }

            // 节流刷新 UI，避免海量小文件时刷爆消息循环
            if (sw.ElapsedMilliseconds - lastUi > 150)
            {
                lastUi = sw.ElapsedMilliseconds;
                UpdateLoc(loc, "扫描中…");
            }
        }

        private void UpdateLoc(CleanupLocation loc, string scanningText)
        {
            SafeInvoke(() =>
            {
                if (!loc.AnyExists && loc.Files == 0 && scanningText == null)
                {
                    loc.Item.SubItems[1].Text = "（路径不存在）";
                    loc.Item.SubItems[2].Text = "-";
                }
                else
                {
                    loc.Item.SubItems[1].Text = scanningText ?? FormatSize(loc.Bytes);
                    loc.Item.SubItems[2].Text = loc.Files.ToString();
                }
                if (scanningText != null) SetStatus("正在扫描：" + loc.Name + "  已发现 " + loc.Files + " 个文件 / " + FormatSize(loc.Bytes));
            });
        }

        // ---------- 清理 ----------
        private class CleanResult { public long Freed; public int SkippedFiles; public int FailedDirs; }

        private void StartClean()
        {
            if (_busy) return;
            var chosen = new List<CleanupLocation>();
            long total = 0;
            foreach (var loc in _locations)
                if (loc.Item.Checked) { chosen.Add(loc); total += loc.Bytes; }

            if (chosen.Count == 0)
            {
                MessageBox.Show("请先勾选要清理的项目。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var names = new List<string>();
            foreach (var loc in chosen) names.Add("  - " + loc.Name + "（" + FormatSize(loc.Bytes) + "）");
            var confirm = MessageBox.Show(
                "确定清理以下 " + chosen.Count + " 项（共约 " + FormatSize(total) + "）？\n\n" +
                string.Join("\n", names) + "\n\n注意：删除的文件不进入回收站，被占用的文件会自动跳过。",
                "确认清理", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes) return;

            SetBusy(true);
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var grand = new CleanResult();

            Task.Run(() =>
            {
                try
                {
                    foreach (var loc in chosen)
                    {
                        token.ThrowIfCancellationRequested();
                        SetStatus("正在清理：" + loc.Name);
                        var res = new CleanResult();
                        foreach (var path in loc.Paths)
                        {
                            if (!Directory.Exists(path)) continue;
                            try { DeleteInDir(path, res, token, false); }
                            catch (UnauthorizedAccessException) { res.FailedDirs++; }
                            catch (IOException) { res.FailedDirs++; }
                        }
                        lock (grand) { grand.Freed += res.Freed; grand.SkippedFiles += res.SkippedFiles; grand.FailedDirs += res.FailedDirs; }

                        // 清理后重新统计该项，刷新显示
                        loc.Bytes = 0; loc.Files = 0;
                        foreach (var path in loc.Paths)
                        {
                            if (!Directory.Exists(path)) continue;
                            try { RescanQuiet(path, loc, token); }
                            catch (OperationCanceledException) { throw; }
                            catch { }
                        }
                        UpdateLoc(loc, null);
                    }

                    string msg = "清理完成。\n\n已释放空间：" + FormatSize(grand.Freed)
                               + "\n跳过文件（被占用/无权限）：" + grand.SkippedFiles + " 个"
                               + (grand.FailedDirs > 0 ? "\n无法访问的子目录：" + grand.FailedDirs + " 个" : "");
                    SetStatus("清理完成：释放 " + FormatSize(grand.Freed) + "，跳过 " + grand.SkippedFiles + " 个文件。");
                    SafeInvoke(() => { SetBusy(false); MessageBox.Show(this, msg, "清理报告", MessageBoxButtons.OK, MessageBoxIcon.Information); });
                }
                catch (OperationCanceledException)
                {
                    SetStatus("清理已取消（已删除部分保留）。已释放 " + FormatSize(grand.Freed) + "。");
                    SafeInvoke(() => SetBusy(false));
                }
                catch (Exception ex)
                {
                    SetStatus("清理出错：" + ex.Message);
                    SafeInvoke(() => SetBusy(false));
                }
            }, token);
        }

        // 递归删除目录内容；deleteTop=true 时连目录本身一起删（仅用于空目录收尾）
        private void DeleteInDir(string dir, CleanResult res, CancellationToken token, bool deleteTop)
        {
            token.ThrowIfCancellationRequested();
            var di = new DirectoryInfo(dir);
            try
            {
                foreach (var f in di.GetFiles())
                {
                    token.ThrowIfCancellationRequested();
                    long len = 0;
                    try { len = f.Length; f.Delete(); res.Freed += len; }
                    catch { res.SkippedFiles++; }
                }
            }
            catch (UnauthorizedAccessException) { res.FailedDirs++; }
            catch (IOException) { res.FailedDirs++; }

            try
            {
                foreach (var d in di.GetDirectories())
                {
                    token.ThrowIfCancellationRequested();
                    try { DeleteInDir(d.FullName, res, token, true); }
                    catch (UnauthorizedAccessException) { res.FailedDirs++; }
                    catch (IOException) { res.FailedDirs++; }
                }
            }
            catch (UnauthorizedAccessException) { res.FailedDirs++; }
            catch (IOException) { res.FailedDirs++; }

            if (deleteTop)
            {
                try { Directory.Delete(dir, false); } catch { } // 仅空目录可删成功
            }
        }

        private void RescanQuiet(string dir, CleanupLocation loc, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var di = new DirectoryInfo(dir);
            try { foreach (var f in di.GetFiles()) { try { loc.Bytes += f.Length; loc.Files++; } catch { } } }
            catch { }
            try
            {
                foreach (var d in di.GetDirectories())
                {
                    try { RescanQuiet(d.FullName, loc, token); }
                    catch (UnauthorizedAccessException) { }
                    catch (IOException) { }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        private void SetStatus(string text)
        {
            SafeInvoke(() => _lblStatus.Text = text);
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
