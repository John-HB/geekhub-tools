using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HashCalculator
{
    public class MainForm : Form
    {
        private readonly Button btnAdd = new Button();
        private readonly Button btnRecompute = new Button();
        private readonly Button btnClear = new Button();
        private readonly Button btnCompare = new Button();
        private readonly Button btnCopyCell = new Button();
        private readonly Button btnCancel = new Button();
        private readonly ListView lv = new ListView();
        private readonly Label lblStatus = new Label();

        private readonly List<HashItem> items = new List<HashItem>();
        private readonly object sync = new object();
        private CancellationTokenSource cts;
        private bool running;
        private volatile bool closed;
        private ListViewItem lastItem;
        private int lastSub = -1;

        private class HashItem
        {
            public string Path;
            public long Size;
            public string Md5, Sha1, Sha256;
            public int State; // 0 待计算 1 计算中 2 完成 3 失败/已取消
            public ListViewItem Row;
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "文件哈希计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(1000, 520);
            MinimumSize = new Size(760, 420);
            StartPosition = FormStartPosition.CenterScreen;

            btnAdd.Text = "添加文件...";
            btnAdd.SetBounds(12, 12, 110, 28);
            btnAdd.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog { Title = "选择要计算哈希的文件", Multiselect = true, Filter = "所有文件 (*.*)|*.*" })
                {
                    if (ofd.ShowDialog(this) == DialogResult.OK) AddFiles(ofd.FileNames);
                }
            };

            btnRecompute.Text = "重新计算";
            btnRecompute.SetBounds(130, 12, 100, 28);
            btnRecompute.Click += (s, e) =>
            {
                lock (sync)
                {
                    foreach (var it in items.Where(i => i.State == 3))
                    {
                        it.State = 0;
                        if (it.Row != null && it.Row.ListView != null) it.Row.SubItems[5].Text = "排队中";
                    }
                }
                KickWorker();
            };

            btnClear.Text = "清空列表";
            btnClear.SetBounds(238, 12, 100, 28);
            btnClear.Click += (s, e) =>
            {
                lock (sync) items.Clear();
                lv.Items.Clear();
                lastItem = null;
                lblStatus.Text = "列表已清空";
            };

            btnCompare.Text = "对比两个文件";
            btnCompare.SetBounds(346, 12, 120, 28);
            btnCompare.Click += BtnCompare_Click;

            btnCopyCell.Text = "复制选中单元格值";
            btnCopyCell.SetBounds(474, 12, 150, 28);
            btnCopyCell.Click += (s, e) => CopyCell();

            btnCancel.Text = "取消计算";
            btnCancel.SetBounds(632, 12, 100, 28);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) =>
            {
                try { cts?.Cancel(); } catch (ObjectDisposedException) { }
                lblStatus.Text = "正在取消……";
            };

            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.HideSelection = false;
            lv.ShowItemToolTips = true;
            lv.AllowDrop = true;
            lv.Columns.Add("文件名", 230);
            lv.Columns.Add("大小", 85);
            lv.Columns.Add("MD5", 140);
            lv.Columns.Add("SHA1", 140);
            lv.Columns.Add("SHA256", 140);
            lv.Columns.Add("状态/进度", 110);
            lv.SetBounds(12, 50, 976, 430);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lv.MouseClick += (s, e) => TrackCell();
            lv.MouseDoubleClick += (s, e) => { TrackCell(); CopyCell(); };
            lv.MouseMove += Lv_MouseMove;
            lv.DragEnter += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            lv.DragDrop += (s, e) =>
            {
                var drops = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (drops == null) return;
                var files = new List<string>();
                foreach (var d in drops)
                {
                    if (File.Exists(d)) files.Add(d);
                    else if (Directory.Exists(d)) CollectFiles(d, files);
                }
                AddFiles(files);
            };

            lblStatus.AutoSize = true;
            lblStatus.SetBounds(12, 490, 900, 18);
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblStatus.Text = "把文件拖进列表，或点“添加文件”";

            Controls.AddRange(new Control[]
            {
                btnAdd, btnRecompute, btnClear, btnCompare, btnCopyCell, btnCancel, lv, lblStatus
            });

            FormClosing += (s, e) => { closed = true; try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
        }

        private void TrackCell()
        {
            var h = lv.PointToClient(Cursor.Position);
            var hit = lv.HitTest(h);
            if (hit.Item != null && hit.SubItem != null)
            {
                lastItem = hit.Item;
                lastSub = hit.Item.SubItems.IndexOf(hit.SubItem);
            }
        }

        private void CopyCell()
        {
            if (lastItem == null || lastItem.ListView == null || lastSub < 0)
            {
                MessageBox.Show("请先单击选中一个单元格。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string text = lastItem.SubItems[lastSub].Text;
            var it = lastItem.Tag as HashItem;
            // 哈希列显示的是截断值，复制时取完整值
            if (it != null && lastSub >= 2 && lastSub <= 4)
                text = lastSub == 2 ? (it.Md5 ?? text) : lastSub == 3 ? (it.Sha1 ?? text) : (it.Sha256 ?? text);
            try
            {
                Clipboard.SetText(text);
                lblStatus.Text = "已复制：" + (text.Length > 60 ? text.Substring(0, 60) + "…" : text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Lv_MouseMove(object sender, MouseEventArgs e)
        {
            var hit = lv.HitTest(e.Location);
            if (hit.Item == null) return;
            var it = hit.Item.Tag as HashItem;
            string tip = "";
            if (it != null && hit.SubItem != null)
            {
                int ci = hit.Item.SubItems.IndexOf(hit.SubItem);
                if (ci == 2 && it.Md5 != null) tip = it.Md5;
                else if (ci == 3 && it.Sha1 != null) tip = it.Sha1;
                else if (ci == 4 && it.Sha256 != null) tip = it.Sha256;
            }
            if (hit.Item.ToolTipText != tip) hit.Item.ToolTipText = tip;
        }

        private static void CollectFiles(string dir, List<string> acc)
        {
            try
            {
                acc.AddRange(Directory.GetFiles(dir));
                foreach (var sub in Directory.GetDirectories(dir))
                    CollectFiles(sub, acc);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        private static string FormatSize(long b)
        {
            if (b < 1024) return b + " B";
            if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / 1024.0 / 1024).ToString("0.##") + " MB";
            return (b / 1024.0 / 1024 / 1024).ToString("0.##") + " GB";
        }

        private void AddFiles(IEnumerable<string> paths)
        {
            int added = 0;
            lock (sync)
            {
                var existing = new HashSet<string>(items.Select(i => i.Path), StringComparer.OrdinalIgnoreCase);
                foreach (var p in paths)
                {
                    if (!existing.Add(p)) continue;
                    long size = 0;
                    try { size = new FileInfo(p).Length; }
                    catch { }
                    var it = new HashItem { Path = p, Size = size, State = 0 };
                    var row = new ListViewItem(new[] { Path.GetFileName(p), FormatSize(size), "", "", "", "排队中" });
                    row.Tag = it;
                    it.Row = row;
                    items.Add(it);
                    lv.Items.Add(row);
                    added++;
                }
            }
            if (added > 0)
            {
                lblStatus.Text = "共 " + items.Count + " 个文件，新增 " + added + " 个，开始计算……";
                KickWorker();
            }
            else
            {
                lblStatus.Text = "所选文件已在列表中";
            }
        }

        private void KickWorker()
        {
            lock (sync)
            {
                if (running || closed) return;
                var pending = items.Where(i => i.State == 0).ToList();
                if (pending.Count == 0) return;
                running = true;
                cts = new CancellationTokenSource();
                var token = cts.Token;
                btnCancel.Enabled = true;
                Task.Run(() =>
                {
                    try
                    {
                        Parallel.ForEach(pending,
                            new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) },
                            it => ComputeOne(it, token));
                    }
                    catch (OperationCanceledException) { }
                    finally
                    {
                        lock (sync)
                        {
                            running = false;
                            // 未启动的任务标记为已取消
                            foreach (var i in items.Where(i => i.State == 0))
                            {
                                i.State = 3;
                                SetSub(i, 5, "已取消");
                            }
                        }
                        Ui(() => btnCancel.Enabled = false);
                        KickWorker(); // 计算期间又新增了文件时继续处理
                    }
                });
            }
        }

        private void ComputeOne(HashItem it, CancellationToken token)
        {
            SetSub(it, 5, "计算中 0%");
            try
            {
                // 三种算法共用一次文件读取
                using (var md5 = MD5.Create())
                using (var sha1 = SHA1.Create())
                using (var sha256 = SHA256.Create())
                using (var fs = new FileStream(it.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
                {
                    var buf = new byte[1024 * 1024];
                    long total = fs.Length;
                    long read = 0;
                    int lastPct = -1;
                    int n;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        md5.TransformBlock(buf, 0, n, buf, 0);
                        sha1.TransformBlock(buf, 0, n, buf, 0);
                        sha256.TransformBlock(buf, 0, n, buf, 0);
                        read += n;
                        if (total > 0)
                        {
                            int pct = (int)(read * 100 / total);
                            if (pct != lastPct) { lastPct = pct; SetSub(it, 5, "计算中 " + pct + "%"); }
                        }
                    }
                    md5.TransformFinalBlock(buf, 0, 0);
                    sha1.TransformFinalBlock(buf, 0, 0);
                    sha256.TransformFinalBlock(buf, 0, 0);
                    lock (sync)
                    {
                        it.Md5 = Hex(md5.Hash);
                        it.Sha1 = Hex(sha1.Hash);
                        it.Sha256 = Hex(sha256.Hash);
                        it.State = 2;
                    }
                    Ui(() =>
                    {
                        if (it.Row == null || it.Row.ListView == null) return;
                        it.Row.SubItems[2].Text = Disp(it.Md5);
                        it.Row.SubItems[3].Text = Disp(it.Sha1);
                        it.Row.SubItems[4].Text = Disp(it.Sha256);
                        it.Row.SubItems[5].Text = "完成";
                    });
                }
            }
            catch (OperationCanceledException)
            {
                lock (sync) it.State = 3;
                SetSub(it, 5, "已取消");
            }
            catch (Exception ex)
            {
                lock (sync) it.State = 3;
                string msg = (ex is IOException || ex is UnauthorizedAccessException)
                    ? "文件被占用或无法读取"
                    : ex.Message;
                SetSub(it, 5, "失败：" + msg);
            }
        }

        private static string Disp(string hash)
        {
            return hash.Length <= 16 ? hash : hash.Substring(0, 16) + "…";
        }

        private static string Hex(byte[] hash)
        {
            var sb = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private void Ui(Action a)
        {
            if (closed || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void SetSub(HashItem it, int subIndex, string text)
        {
            Ui(() =>
            {
                if (it.Row != null && it.Row.ListView != null && it.Row.SubItems.Count > subIndex)
                    it.Row.SubItems[subIndex].Text = text;
            });
        }

        private void BtnCompare_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog { Title = "选择两个要对比的文件（按住 Ctrl 多选）", Multiselect = true, Filter = "所有文件 (*.*)|*.*" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                if (ofd.FileNames.Length != 2)
                {
                    MessageBox.Show("请恰好选择两个文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string f1 = ofd.FileNames[0], f2 = ofd.FileNames[1];
                btnCompare.Enabled = false;
                lblStatus.Text = "正在对比……";
                Task.Run(() =>
                {
                    string m1 = FullMd5(f1), m2 = FullMd5(f2);
                    Ui(() =>
                    {
                        btnCompare.Enabled = true;
                        if (m1 == null || m2 == null)
                        {
                            lblStatus.Text = "对比失败";
                            MessageBox.Show("无法读取文件：" + (m1 == null ? f1 : f2) +
                                "\r\n文件可能被占用或无读取权限。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        bool same = string.Equals(m1, m2, StringComparison.OrdinalIgnoreCase);
                        lblStatus.Text = same ? "对比完成：两个文件内容一致" : "对比完成：两个文件内容不一致";
                        MessageBox.Show(
                            (same ? "两个文件内容【一致】。" : "两个文件内容【不一致】。") +
                            "\r\n\r\nMD5 " + Path.GetFileName(f1) + "：" + m1 +
                            "\r\nMD5 " + Path.GetFileName(f2) + "：" + m2,
                            "对比结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    });
                });
            }
        }

        private static string FullMd5(string path)
        {
            try
            {
                using (var md5 = MD5.Create())
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024))
                {
                    return Hex(md5.ComputeHash(fs));
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
