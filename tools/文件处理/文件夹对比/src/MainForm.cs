using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FolderComparer
{
    // 一个相对路径在两侧的状态
    public class Entry
    {
        public string Rel;
        public bool InA, InB;
        public long SizeA, SizeB;
        public DateTime TimeA, TimeB;
        public string Md5A, Md5B;
        public string Kind; // OnlyA / OnlyB / Diff / Same
    }

    public class MainForm : Form
    {
        TextBox txtA, txtB, txtIgnore;
        CheckBox chkRecursive;
        RadioButton rbQuick, rbPrecise;
        Button btnBrowseA, btnBrowseB, btnCompare, btnCancel, btnCopy;
        TabControl tabs;
        ListView lvOnlyA, lvOnlyB, lvDiff;
        ProgressBar progress;
        Label lblStatus;
        CancellationTokenSource cts;
        List<Entry> entries;
        string dirA, dirB;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "文件夹对比";
            MinimumSize = new Size(980, 660);
            Size = new Size(1020, 680);
            StartPosition = FormStartPosition.CenterScreen;

            var la = new Label { Text = "目录 A：", Location = new Point(12, 14), AutoSize = true };
            txtA = new TextBox { Location = new Point(66, 10), Width = 600 };
            btnBrowseA = new Button { Text = "浏览…", Location = new Point(672, 8), Size = new Size(60, 25) };
            var lb = new Label { Text = "目录 B：", Location = new Point(12, 44), AutoSize = true };
            txtB = new TextBox { Location = new Point(66, 40), Width = 600 };
            btnBrowseB = new Button { Text = "浏览…", Location = new Point(672, 38), Size = new Size(60, 25) };
            btnBrowseA.Click += (s, e) => Pick(txtA);
            btnBrowseB.Click += (s, e) => Pick(txtB);

            var li = new Label { Text = "忽略（相对路径/目录名，逗号分隔）：", Location = new Point(12, 74), AutoSize = true };
            txtIgnore = new TextBox { Location = new Point(210, 70), Width = 320 };
            chkRecursive = new CheckBox { Text = "递归子目录", Checked = true, AutoSize = true, Location = new Point(540, 72) };
            var grp = new GroupBox { Text = "比对模式", Location = new Point(640, 64), Size = new Size(300, 42) };
            rbQuick = new RadioButton { Text = "快速（大小+时间）", Checked = true, AutoSize = true, Location = new Point(10, 16) };
            rbPrecise = new RadioButton { Text = "精确（MD5）", AutoSize = true, Location = new Point(150, 16) };
            grp.Controls.Add(rbQuick); grp.Controls.Add(rbPrecise);

            btnCompare = new Button { Text = "开始对比", Location = new Point(12, 112), Size = new Size(100, 30) };
            btnCancel = new Button { Text = "取消", Location = new Point(120, 112), Size = new Size(60, 30), Enabled = false };
            btnCopy = new Button { Text = "复制缺失文件 A→B", Location = new Point(190, 112), Size = new Size(150, 30), Enabled = false };
            btnCompare.Click += (s, e) => Compare();
            btnCancel.Click += (s, e) => cts?.Cancel();
            btnCopy.Click += (s, e) => CopyMissing();

            tabs = new TabControl { Location = new Point(12, 150), Size = new Size(930, 430), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            lvOnlyA = MakeList(new[] { "相对路径", "大小" });
            lvOnlyB = MakeList(new[] { "相对路径", "大小" });
            lvDiff = MakeList(new[] { "相对路径", "A 大小", "A 修改时间", "B 大小", "B 修改时间" });
            tabs.TabPages.Add(MakeTab("仅 A 有", lvOnlyA, ExportOnlyA));
            tabs.TabPages.Add(MakeTab("仅 B 有", lvOnlyB, ExportOnlyB));
            tabs.TabPages.Add(MakeTab("两边都有但不同", lvDiff, ExportDiff));

            progress = new ProgressBar { Location = new Point(12, 596), Size = new Size(700, 16), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            lblStatus = new Label { Text = "就绪", Location = new Point(12, 622), AutoSize = true, Anchor = AnchorStyles.Bottom | AnchorStyles.Left, ForeColor = Color.DimGray };

            Controls.AddRange(new Control[] { la, txtA, btnBrowseA, lb, txtB, btnBrowseB, li, txtIgnore, chkRecursive, grp,
                btnCompare, btnCancel, btnCopy, tabs, progress, lblStatus });
        }

        void Pick(TextBox target)
        {
            using (var dlg = new FolderBrowserDialog { Description = "选择目录" })
                if (dlg.ShowDialog() == DialogResult.OK) target.Text = dlg.SelectedPath;
        }

        ListView MakeList(string[] cols)
        {
            var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true };
            foreach (var c in cols) lv.Columns.Add(c, c.Length > 6 ? 180 : 320);
            return lv;
        }

        TabPage MakeTab(string title, ListView lv, EventHandler onExport)
        {
            var page = new TabPage(title);
            var btn = new Button { Text = "导出报告", Dock = DockStyle.Bottom, Height = 30 };
            btn.Click += onExport;
            lv.Dock = DockStyle.Fill;
            page.Controls.Add(lv);
            page.Controls.Add(btn);
            return page;
        }

        HashSet<string> ParseIgnore()
        {
            return txtIgnore.Text.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        List<string> ScanDir(string root)
        {
            var opt = chkRecursive.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var ignore = ParseIgnore();
            return Directory.EnumerateFiles(root, "*.*", opt).ToList();
        }

        bool Ignored(string rel, HashSet<string> ignore)
        {
            foreach (var seg in rel.Split('\\', '/'))
                if (ignore.Contains(seg)) return true;
            foreach (var g in ignore)
                if (rel.StartsWith(g, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        async void Compare()
        {
            dirA = txtA.Text.Trim().TrimEnd('\\');
            dirB = txtB.Text.Trim().TrimEnd('\\');
            if (dirA.Length == 0 || !Directory.Exists(dirA) || dirB.Length == 0 || !Directory.Exists(dirB))
            { MessageBox.Show("请选择两个有效目录", "提示"); return; }
            if (string.Equals(Path.GetFullPath(dirA), Path.GetFullPath(dirB), StringComparison.OrdinalIgnoreCase))
            { MessageBox.Show("两个目录不能相同", "提示"); return; }
            bool precise = rbPrecise.Checked;

            btnCompare.Enabled = false; btnCopy.Enabled = false; btnCancel.Enabled = true;
            lblStatus.Text = "枚举文件…";
            cts = new CancellationTokenSource();
            var token = cts.Token;
            try
            {
                var (filesA, filesB) = await Task.Run(() => Tuple.Create(ScanDir(dirA), ScanDir(dirB)));

                var ignore = ParseIgnore();
                var mapA = await Task.Run(() => BuildMap(dirA, filesA, ignore, token));
                var mapB = await Task.Run(() => BuildMap(dirB, filesB, ignore, token));

                // 精确模式先估总量，>500MB 需确认（两边都要读）
                if (precise)
                {
                    long total = mapA.Where(kv => mapB.ContainsKey(kv.Key)).Sum(kv => kv.Value.Item1) * 2;
                    if (total > 500L * 1024 * 1024)
                    {
                        var ok = (bool)Invoke((Func<bool>)(() => MessageBox.Show(
                            "精确对比需要读取约 " + FormatSize(total) + " 数据计算 MD5，可能耗时较长。是否继续？",
                            "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes));
                        if (!ok) { lblStatus.Text = "已取消"; return; }
                    }
                }

                var list = new List<Entry>();
                int processed = 0, totalWork = mapA.Count + mapB.Count;
                progress.Maximum = Math.Max(1, totalWork);
                await Task.Run(() =>
                {
                    foreach (var kv in mapA)
                    {
                        token.ThrowIfCancellationRequested();
                        var e = new Entry { Rel = kv.Key, InA = true, SizeA = kv.Value.Item1, TimeA = kv.Value.Item2 };
                        if (mapB.TryGetValue(kv.Key, out var b))
                        {
                            e.InB = true; e.SizeB = b.Item1; e.TimeB = b.Item2;
                            bool diff;
                            if (e.SizeA != e.SizeB) diff = true;
                            else if (!precise) diff = Math.Abs((e.TimeA - e.TimeB).TotalSeconds) > 1.0;
                            else { e.Md5A = Md5(Path.Combine(dirA, kv.Key)); e.Md5B = Md5(Path.Combine(dirB, kv.Key)); diff = e.Md5A != e.Md5B; }
                            e.Kind = diff ? "Diff" : "Same";
                        }
                        else e.Kind = "OnlyA";
                        lock (list) list.Add(e);
                        processed++;
                        if (processed % 50 == 0) ReportProgress(processed);
                    }
                    foreach (var kv in mapB)
                    {
                        token.ThrowIfCancellationRequested();
                        if (mapA.ContainsKey(kv.Key)) continue;
                        var e = new Entry { Rel = kv.Key, InB = true, SizeB = kv.Value.Item1, TimeB = kv.Value.Item2, Kind = "OnlyB" };
                        lock (list) list.Add(e);
                        processed++;
                        if (processed % 50 == 0) ReportProgress(processed);
                    }
                });
                entries = list;
                ShowResult();
            }
            catch (OperationCanceledException) { lblStatus.Text = "已取消"; }
            catch (Exception ex) { MessageBox.Show("对比失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); lblStatus.Text = "对比失败"; }
            finally { btnCompare.Enabled = true; btnCancel.Enabled = false; cts.Dispose(); cts = null; }
        }

        void ReportProgress(int p)
        {
            BeginInvoke((Action)(() => { progress.Value = Math.Min(p, progress.Maximum); lblStatus.Text = "对比中… " + p + "/" + progress.Maximum; }));
        }

        Dictionary<string, Tuple<long, DateTime>> BuildMap(string root, List<string> files, HashSet<string> ignore, CancellationToken token)
        {
            var map = new Dictionary<string, Tuple<long, DateTime>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files)
            {
                token.ThrowIfCancellationRequested();
                var rel = f.Substring(root.Length).TrimStart('\\', '/');
                if (Ignored(rel, ignore)) continue;
                try
                {
                    var info = new FileInfo(f);
                    map[rel] = Tuple.Create(info.Length, info.LastWriteTime);
                }
                catch { /* 无法访问的文件跳过 */ }
            }
            return map;
        }

        static string Md5(string path)
        {
            using (var md5 = MD5.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                return BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "");
        }

        static string FormatSize(long b)
        {
            if (b >= 1L << 30) return (b / 1073741824.0).ToString("F2") + " GB";
            if (b >= 1L << 20) return (b / 1048576.0).ToString("F1") + " MB";
            if (b >= 1L << 10) return (b / 1024.0).ToString("F1") + " KB";
            return b + " B";
        }

        void ShowResult()
        {
            lvOnlyA.Items.Clear(); lvOnlyB.Items.Clear(); lvDiff.Items.Clear();
            foreach (var e in entries.OrderBy(x => x.Rel, StringComparer.OrdinalIgnoreCase))
            {
                if (e.Kind == "OnlyA")
                {
                    var it = new ListViewItem(e.Rel);
                    it.SubItems.Add(FormatSize(e.SizeA));
                    lvOnlyA.Items.Add(it);
                }
                else if (e.Kind == "OnlyB")
                {
                    var it = new ListViewItem(e.Rel);
                    it.SubItems.Add(FormatSize(e.SizeB));
                    lvOnlyB.Items.Add(it);
                }
                else if (e.Kind == "Diff")
                {
                    var it = new ListViewItem(e.Rel);
                    it.SubItems.Add(FormatSize(e.SizeA));
                    it.SubItems.Add(e.TimeA.ToString("yyyy-MM-dd HH:mm:ss"));
                    it.SubItems.Add(FormatSize(e.SizeB));
                    it.SubItems.Add(e.TimeB.ToString("yyyy-MM-dd HH:mm:ss"));
                    it.ForeColor = Color.Firebrick;
                    lvDiff.Items.Add(it);
                }
            }
            btnCopy.Enabled = lvOnlyA.Items.Count > 0;
            lblStatus.Text = "完成：仅 A 有 " + lvOnlyA.Items.Count + " | 仅 B 有 " + lvOnlyB.Items.Count +
                " | 不同 " + lvDiff.Items.Count + " | 相同 " + entries.Count(x => x.Kind == "Same");
        }

        void CopyMissing()
        {
            var items = entries.Where(x => x.Kind == "OnlyA").OrderBy(x => x.Rel).ToList();
            if (items.Count == 0) { MessageBox.Show("没有仅 A 有的文件", "提示"); return; }
            string preview = "将把以下 " + items.Count + " 个仅 A 有的文件复制到 B 的对应相对路径：\n\n" +
                string.Join("\n", items.Take(15).Select(x => x.Rel)) + (items.Count > 15 ? "\n…" : "") +
                "\n\n是否继续？";
            if (MessageBox.Show(preview, "确认复制", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int ok = 0; var failed = new List<string>();
            foreach (var e in items)
            {
                try
                {
                    string target = Path.Combine(dirB, e.Rel);
                    var dir = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.Copy(Path.Combine(dirA, e.Rel), target, false); // 不覆盖已存在文件
                    ok++;
                }
                catch (Exception ex) { failed.Add(e.Rel + "：" + ex.Message); }
            }
            string report = "复制完成：成功 " + ok + " / 失败 " + failed.Count;
            if (failed.Count > 0) report += "\n\n失败明细：\n" + string.Join("\n", failed.Take(20)) + (failed.Count > 20 ? "\n…" : "");
            MessageBox.Show(report, "报告", MessageBoxButtons.OK, failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        void ExportOnlyA(object s, EventArgs e) { ExportEntries("OnlyA", "仅A有", en => en.Rel + "\t" + FormatSize(en.SizeA)); }
        void ExportOnlyB(object s, EventArgs e) { ExportEntries("OnlyB", "仅B有", en => en.Rel + "\t" + FormatSize(en.SizeB)); }
        void ExportDiff(object s, EventArgs e)
        {
            ExportEntries("Diff", "内容不同", en => en.Rel + "\tA: " + FormatSize(en.SizeA) + " " + en.TimeA.ToString("yyyy-MM-dd HH:mm:ss") +
                "\tB: " + FormatSize(en.SizeB) + " " + en.TimeB.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        void ExportEntries(string kind, string tag, Func<Entry, string> lineOf)
        {
            if (entries == null) { MessageBox.Show("请先执行对比", "提示"); return; }
            var list = entries.Where(x => x.Kind == kind).OrderBy(x => x.Rel, StringComparer.OrdinalIgnoreCase).ToList();
            if (list.Count == 0) { MessageBox.Show("该页没有内容", "提示"); return; }
            using (var dlg = new SaveFileDialog { Title = "导出报告", Filter = "文本文件|*.txt", FileName = "文件夹对比_" + tag + ".txt", DefaultExt = "txt" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("GeekHub 文件夹对比报告 - " + tag);
                    sb.AppendLine("目录 A：" + dirA);
                    sb.AppendLine("目录 B：" + dirB);
                    sb.AppendLine("模式：" + (rbPrecise.Checked ? "精确 (MD5)" : "快速（大小+时间）"));
                    sb.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine(new string('-', 60));
                    foreach (var en in list) sb.AppendLine(lineOf(en));
                    sb.AppendLine(new string('-', 60));
                    sb.AppendLine("共 " + list.Count + " 条");
                    File.WriteAllText(dlg.FileName, sb.ToString(), new System.Text.UTF8Encoding(true));
                    MessageBox.Show("已导出：" + dlg.FileName, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }
}
