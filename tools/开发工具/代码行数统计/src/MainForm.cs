using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LineCounter
{
    // 单个语言的统计结果
    public class LangStat
    {
        public string Lang;
        public int Files;
        public long Total, Code, Blank, Comment;
    }

    public class MainForm : Form
    {
        TextBox txtDir, txtIgnore, txtMap;
        CheckBox chkRecursive;
        Button btnBrowse, btnRun, btnExport, btnCancel;
        ListView list;
        Label lblStatus;
        CancellationTokenSource cts;
        List<LangStat> lastResult;

        const string DEFAULT_MAP = "C#=.cs\nJava=.java\nPython=.py\nJavaScript=.js\nTypeScript=.ts\nHTML=.html\nCSS=.css\nC/C++=.c.cpp.h.hpp\nGo=.go\nRust=.rs\nPHP=.php\nRuby=.rb\nSQL=.sql\nShell=.sh\nJSON=.json\nXML=.xml\nMarkdown=.md";
        const string DEFAULT_IGNORE = ".git,node_modules,dist,bin,obj,vendor";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "代码行数统计";
            Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            MinimumSize = new System.Drawing.Size(860, 660);
            Size = new System.Drawing.Size(920, 700);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new System.Windows.Forms.Label { Text = "目录：", Location = new System.Drawing.Point(12, 14), AutoSize = true };
            txtDir = new TextBox { Location = new System.Drawing.Point(56, 10), Width = 640 };
            btnBrowse = new Button { Text = "浏览…", Location = new System.Drawing.Point(702, 8), Size = new System.Drawing.Size(64, 25) };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { Description = "选择要统计的代码目录" })
                    if (dlg.ShowDialog() == DialogResult.OK) txtDir.Text = dlg.SelectedPath;
            };

            chkRecursive = new CheckBox { Text = "包含子目录（递归）", Checked = true, AutoSize = true, Location = new System.Drawing.Point(778, 10) };

            var lblIgnore = new System.Windows.Forms.Label { Text = "忽略目录（逗号分隔）：", Location = new System.Drawing.Point(12, 44), AutoSize = true };
            txtIgnore = new TextBox { Text = DEFAULT_IGNORE, Location = new System.Drawing.Point(150, 40), Width = 470 };
            btnRun = new Button { Text = "统计", Location = new System.Drawing.Point(630, 38), Size = new System.Drawing.Size(70, 26) };
            btnExport = new Button { Text = "导出CSV", Location = new System.Drawing.Point(708, 38), Size = new System.Drawing.Size(80, 26), Enabled = false };
            btnCancel = new Button { Text = "取消", Location = new System.Drawing.Point(796, 38), Size = new System.Drawing.Size(60, 26), Enabled = false };
            btnRun.Click += (s, e) => Run();
            btnExport.Click += (s, e) => ExportCsv();
            btnCancel.Click += (s, e) => cts?.Cancel();

            var lblMap = new System.Windows.Forms.Label { Text = "语言→扩展名（可编辑，每行 语言=.ext1.ext2）：", Location = new System.Drawing.Point(12, 72), AutoSize = true };
            txtMap = new TextBox { Text = DEFAULT_MAP, Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new System.Drawing.Point(12, 92), Width = 240, Height = 130 };

            list = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, Location = new System.Drawing.Point(264, 92), Size = new System.Drawing.Size(590, 500), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            list.Columns.Add("语言", 110);
            list.Columns.Add("文件数", 70);
            list.Columns.Add("总行数", 90);
            list.Columns.Add("代码行", 90);
            list.Columns.Add("空行", 70);
            list.Columns.Add("注释行", 80);
            list.Columns.Add("占比", 260);

            lblStatus = new System.Windows.Forms.Label { Text = "就绪", Location = new System.Drawing.Point(12, 232), AutoSize = true, Anchor = AnchorStyles.Bottom | AnchorStyles.Left, ForeColor = System.Drawing.Color.DimGray };

            Controls.AddRange(new Control[] { lblDir, txtDir, btnBrowse, chkRecursive, lblIgnore, txtIgnore, btnRun, btnExport, btnCancel, lblMap, txtMap, list, lblStatus });
            lblStatus.Location = new System.Drawing.Point(12, 600);
            lblMap.Height = 1; // 占位，实际 lblMap 自动大小
        }

        Dictionary<string, string> ParseMap()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in txtMap.Text.Split('\n'))
            {
                var line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var lang = line.Substring(0, eq).Trim();
                var exts = line.Substring(eq + 1).Trim();
                foreach (var ext in exts.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var e = ext.Trim().ToLowerInvariant();
                    if (e.Length > 0 && !map.ContainsKey(e)) map[e] = lang;
                }
            }
            return map;
        }

        async void Run()
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0 || !Directory.Exists(dir)) { MessageBox.Show("请选择有效目录", "提示"); return; }
            var map = ParseMap();
            if (map.Count == 0) { MessageBox.Show("语言→扩展名映射为空，请检查配置", "提示"); return; }
            var ignores = txtIgnore.Text.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(x => x.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
            bool recursive = chkRecursive.Checked;

            // 先枚举文件清单（不读内容），>10000 需确认
            List<string> files;
            try { files = EnumerateFiles(dir, ignores, recursive).ToList(); }
            catch (Exception ex) { MessageBox.Show("枚举文件失败：" + ex.Message, "错误"); return; }
            if (files.Count == 0) { MessageBox.Show("目录下没有匹配的文件", "提示"); return; }
            if (files.Count > 10000 && MessageBox.Show(
                    "共 " + files.Count + " 个文件，统计可能耗时较长，是否继续？", "确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            btnRun.Enabled = false; btnExport.Enabled = false; btnCancel.Enabled = true;
            lblStatus.Text = "统计中… 0/" + files.Count;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            var sorted = files.Where(f =>
            {
                    // 过滤非映射内扩展名在后台做，先按扩展名分组
                var ext = Path.GetExtension(f);
                return ext.Length > 0 && map.ContainsKey(ext.Substring(1));
            }).ToList();
            try
            {
                var result = await Task.Run(() => CountAll(sorted, map, token));
                lastResult = result;
                ShowResult(result);
                btnExport.Enabled = true;
            }
            catch (OperationCanceledException) { lblStatus.Text = "已取消"; }
            catch (Exception ex)
            {
                MessageBox.Show("统计失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = "统计失败";
            }
            finally
            {
                btnRun.Enabled = true; btnCancel.Enabled = false;
                cts.Dispose(); cts = null;
            }
        }

        static IEnumerable<string> EnumerateFiles(string root, HashSet<string> ignores, bool recursive)
        {
            var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            foreach (var f in Directory.EnumerateFiles(root, "*.*", option))
            {
                if (ignores.Count > 0)
                {
                    bool skip = false;
                    var rel = f.Substring(root.Length);
                    foreach (var seg in rel.Split('\\', '/'))
                    {
                        if (ignores.Contains(seg)) { skip = true; break; }
                    }
                    if (skip) continue;
                }
                yield return f;
            }
        }

        List<LangStat> CountAll(List<string> files, Dictionary<string, string> map, CancellationToken token)
        {
            var stats = new Dictionary<string, LangStat>();
            int done = 0, failed = 0;
            foreach (var f in files)
            {
                token.ThrowIfCancellationRequested();
                string lang = map[Path.GetExtension(f).Substring(1).ToLowerInvariant()];
                if (!stats.TryGetValue(lang, out var st)) st = stats[lang] = new LangStat { Lang = lang };
                st.Files++;
                try
                {
                    foreach (var raw in ReadLinesSafe(f))
                    {
                        st.Total++;
                        var t = raw.TrimStart();
                        if (raw.Trim().Length == 0) st.Blank++;
                        else if (t.StartsWith("//") || t.StartsWith("#") || t.StartsWith("--") || t.StartsWith("/*") || t.StartsWith("*") || t.StartsWith("<!--")) st.Comment++;
                        else st.Code++;
                    }
                }
                catch { failed++; st.Files--; st.Total = Math.Max(0, st.Total); }
                done++;
                if (done % 200 == 0)
                    BeginInvoke((Action)(() => lblStatus.Text = "统计中… " + done + "/" + files.Count + (failed > 0 ? "，读取失败 " + failed : "")));
            }
            return stats.Values.OrderByDescending(x => x.Total).ToList();
        }

        // 编码自适应：UTF-8（含 BOM）优先，非法字节回退 GBK
        static IEnumerable<string> ReadLinesSafe(string path)
        {
            try
            {
                using (var reader = new StreamReader(path, new UTF8Encoding(false, true), true))
                    return ReadAll(reader);
            }
            catch (DecoderFallbackException)
            {
                using (var reader = new StreamReader(path, Encoding.GetEncoding(936)))
                    return ReadAll(reader);
            }
        }

        static List<string> ReadAll(StreamReader reader)
        {
            var result = new List<string>();
            string line;
            while ((line = reader.ReadLine()) != null) result.Add(line);
            return result;
        }

        void ShowResult(List<LangStat> stats)
        {
            list.Items.Clear();
            long grand = stats.Sum(x => x.Total);
            foreach (var st in stats)
            {
                double pct = grand > 0 ? st.Total * 100.0 / grand : 0;
                int bars = (int)Math.Round(pct / 2); // 50 格上限
                var item = new ListViewItem(new[] {
                    st.Lang, st.Files.ToString(),
                    st.Total.ToString("N0"), st.Code.ToString("N0"), st.Blank.ToString("N0"), st.Comment.ToString("N0"),
                    new string('█', bars) + " " + pct.ToString("F1") + "%"
                });
                list.Items.Add(item);
            }
            var sum = new LangStat { Lang = "合计", Files = stats.Sum(x => x.Files), Total = grand,
                Code = stats.Sum(x => x.Code), Blank = stats.Sum(x => x.Blank), Comment = stats.Sum(x => x.Comment) };
            var totalItem = new ListViewItem(new[] {
                "合计", sum.Files.ToString(), sum.Total.ToString("N0"), sum.Code.ToString("N0"),
                sum.Blank.ToString("N0"), sum.Comment.ToString("N0"), grand > 0 ? "100%" : ""
            });
            totalItem.BackColor = System.Drawing.Color.Gainsboro;
            list.Items.Add(totalItem);
            lblStatus.Text = "完成：" + stats.Count + " 种语言 / " + sum.Files + " 个文件 / " + sum.Total.ToString("N0") + " 行";
        }

        void ExportCsv()
        {
            if (lastResult == null || lastResult.Count == 0) return;
            using (var dlg = new SaveFileDialog { Title = "导出 CSV", Filter = "CSV 文件|*.csv", FileName = "代码行数统计.csv", DefaultExt = "csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("语言,文件数,总行数,代码行,空行,注释行");
                    foreach (var st in lastResult)
                        sb.AppendLine(string.Join(",", st.Lang, st.Files, st.Total, st.Code, st.Blank, st.Comment));
                    long grand = lastResult.Sum(x => x.Total);
                    sb.AppendLine(string.Join(",", "合计", lastResult.Sum(x => x.Files), grand,
                        lastResult.Sum(x => x.Code), lastResult.Sum(x => x.Blank), lastResult.Sum(x => x.Comment)));
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); // 带 BOM 便于 Excel 识别
                    MessageBox.Show("已导出：" + dlg.FileName, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
