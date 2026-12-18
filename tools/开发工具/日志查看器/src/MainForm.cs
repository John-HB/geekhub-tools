using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LogViewer
{
    public class MainForm : Form
    {
        // 大文件只加载尾部；>5000 行只渲染前 5000 行
        const int MAX_RENDER_LINES = 5000;
        const int RENDER_ROW_H = 14;

        TextBox txtPath, txtTail, txtFilter, txtSearch;
        Button btnBrowse, btnOpen, btnPrev, btnNext;
        CheckBox chkFromStart, chkFollow, chkRegex, chkErr, chkWarn, chkInfo, chkDebug;
        RichTextBox rtb;
        Label lblStatus, lblEncoding;
        System.Windows.Forms.Timer debounce, followTimer;

        string filePath;
        Encoding enc = Encoding.UTF8;
        List<string> lines = new List<string>();   // 已加载的原始行
        List<string> shown = new List<string>();   // 过滤后的行
        StringBuilder pending = new StringBuilder(); // 自动跟随时的不完整行缓冲
        long lastOffset;                            // 已读到文件的字节位置
        long totalLines;
        long fileLen;
        int searchPos = -1;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "日志查看器";
            MinimumSize = new Size(900, 640);
            Size = new Size(1000, 700);
            StartPosition = FormStartPosition.CenterScreen;

            txtPath = new TextBox { Location = new Point(12, 14), Width = 680 };
            btnBrowse = new Button { Text = "浏览…", Location = new Point(700, 12), Size = new Size(60, 25) };
            btnOpen = new Button { Text = "打开", Location = new Point(766, 12), Size = new Size(60, 25) };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog { Title = "选择日志文件", Filter = "日志文件|*.log;*.txt|所有文件|*.*" })
                    if (dlg.ShowDialog() == DialogResult.OK) { txtPath.Text = dlg.FileName; OpenFile(); }
            };
            btnOpen.Click += (s, e) => OpenFile();

            var lblTail = new Label { Text = "尾部读取(MB)：", Location = new Point(12, 46), AutoSize = true };
            txtTail = new TextBox { Text = "5", Location = new Point(108, 42), Width = 50 };
            chkFromStart = new CheckBox { Text = "从头读取", AutoSize = true, Location = new Point(170, 43) };
            chkFollow = new CheckBox { Text = "自动跟随", AutoSize = true, Location = new Point(260, 43), Checked = true };
            lblEncoding = new Label { Text = "编码：-", AutoSize = true, Location = new Point(360, 46), ForeColor = Color.DimGray };

            var lblFilter = new Label { Text = "过滤：", Location = new Point(12, 78), AutoSize = true };
            txtFilter = new TextBox { Location = new Point(54, 74), Width = 300 };
            chkRegex = new CheckBox { Text = "正则", AutoSize = true, Location = new Point(360, 75) };
            chkErr = new CheckBox { Text = "ERROR", AutoSize = true, Location = new Point(430, 75), Checked = true, ForeColor = Color.Red };
            chkWarn = new CheckBox { Text = "WARN", AutoSize = true, Location = new Point(510, 75), Checked = true, ForeColor = Color.DarkOrange };
            chkInfo = new CheckBox { Text = "INFO", AutoSize = true, Location = new Point(580, 75), Checked = true, ForeColor = Color.Gray };
            chkDebug = new CheckBox { Text = "DEBUG", AutoSize = true, Location = new Point(640, 75), Checked = true, ForeColor = Color.LightGray };
            foreach (var c in new CheckBox[] { chkRegex, chkErr, chkWarn, chkInfo, chkDebug })
                c.CheckedChanged += (s, e) => DebouncedFilter();
            txtFilter.TextChanged += (s, e) => DebouncedFilter();

            rtb = new RichTextBox { Location = new Point(12, 104), Size = new Size(814, 500), ReadOnly = true, BackColor = Color.White,
                Font = new Font("Consolas", 9.75F), HideSelection = false, WordWrap = false };
            rtb.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            txtSearch = new TextBox { Location = new Point(12, 614), Width = 220, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            btnNext = new Button { Text = "下一个", Location = new Point(238, 612), Size = new Size(70, 26), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            btnPrev = new Button { Text = "上一个", Location = new Point(314, 612), Size = new Size(70, 26), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            btnNext.Click += (s, e) => Search(true);
            btnPrev.Click += (s, e) => Search(false);
            txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Search(true); e.SuppressKeyPress = true; } };

            lblStatus = new Label { Text = "总行数 - | 显示 - | 大小 -", Location = new Point(400, 618), AutoSize = true, ForeColor = Color.DimGray,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left };

            debounce = new System.Windows.Forms.Timer { Interval = 300 };
            debounce.Tick += (s, e) => { debounce.Stop(); ApplyFilter(); };
            followTimer = new System.Windows.Forms.Timer { Interval = 500 };
            followTimer.Tick += (s, e) => CheckFollow();

            Controls.AddRange(new Control[] { txtPath, btnBrowse, btnOpen, lblTail, txtTail, chkFromStart, chkFollow, lblEncoding,
                lblFilter, txtFilter, chkRegex, chkErr, chkWarn, chkInfo, chkDebug, rtb, txtSearch, btnNext, btnPrev, lblStatus });
        }

        async void OpenFile()
        {
            string path = txtPath.Text.Trim();
            if (path.Length == 0 || !File.Exists(path)) { MessageBox.Show("请选择有效的日志文件", "提示"); return; }
            var fi = new FileInfo(path);
            if (chkFromStart.Checked && fi.Length > 100L * 1024 * 1024)
            {
                MessageBox.Show("文件超过 100MB，不适合全量读取，建议取消「从头读取」改用尾部模式", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int tailMb = 5;
            int.TryParse(txtTail.Text.Trim(), out tailMb);
            tailMb = Math.Max(1, Math.Min(50, tailMb));

            filePath = path;
            btnOpen.Enabled = false;
            lblStatus.Text = "读取中…";
            try
            {
                var result = await Task.Run(() => LoadRegion(path, chkFromStart.Checked ? 0 : Math.Max(0, fi.Length - (long)tailMb * 1024 * 1024), enc));
                lines = result.Item2;
                totalLines = result.Item3;
                lastOffset = result.Item4;
                pending.Clear();
                searchPos = -1;
                lblEncoding.Text = "编码：" + enc.BodyName;
                fileLen = new FileInfo(path).Length;
                ApplyFilter();
                followTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = "读取失败";
            }
            finally { btnOpen.Enabled = true; }
        }

        // 读取 [startOffset, 文件末尾) 区域：返回(起始偏移, 行列表, 全文件总行数, 结束偏移)
        Tuple<long, List<string>, long, long> LoadRegion(string path, long start, Encoding probeEnc)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long end = fs.Length;
                fs.Seek(start, SeekOrigin.Begin);
                using (var ms = new MemoryStream())
                {
                    fs.CopyTo(ms);
                    byte[] region = ms.ToArray();
                    enc = DetectEncoding(path, region);
                    var list = new List<string>();
                    string text = enc.GetString(region);
                    if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1); // 去 BOM 字符
                    foreach (var l in text.Split('\n'))
                    {
                        var line = l.EndsWith("\r") ? l.Substring(0, l.Length - 1) : l;
                        if (line.Length > 0 || list.Count > 0) list.Add(line);
                    }
                    // 去掉可能截断产生的首尾空行噪音
                    while (list.Count > 0 && list[0].Length == 0) list.RemoveAt(0);
                    return Tuple.Create(start, list, CountLines(path), end);
                }
            }
        }

        // 编码判断：BOM → UTF-8 严格解码 → GBK 回退
        static Encoding DetectEncoding(string path, byte[] region)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var head = new byte[4];
                    int n = fs.Read(head, 0, 4);
                    if (n >= 3 && head[0] == 0xEF && head[1] == 0xBB && head[2] == 0xBF) return new UTF8Encoding(true);
                    if (n >= 2 && head[0] == 0xFF && head[1] == 0xFE) return Encoding.Unicode;
                    if (n >= 2 && head[0] == 0xFE && head[1] == 0xFF) return Encoding.BigEndianUnicode;
                }
            }
            catch { }
            try
            {
                var strict = new UTF8Encoding(false, true);
                strict.GetString(region);
                return new UTF8Encoding(false);
            }
            catch (DecoderFallbackException)
            {
                try { return Encoding.GetEncoding(936); }
                catch { return Encoding.Default; }
            }
        }

        // 全文件总行数：按字节流统计换行符，不解码
        static long CountLines(string path)
        {
            long count = 0;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var buf = new byte[1024 * 1024];
                    int n;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                        for (int i = 0; i < n; i++)
                            if (buf[i] == (byte)'\n') count++;
                    // 文件末尾不是换行符时，末行也算一行
                    if (fs.Length > 0)
                    {
                        fs.Seek(-1, SeekOrigin.End);
                        if (fs.ReadByte() != (byte)'\n') count++;
                    }
                }
            }
            catch { }
            return count;
        }

        string LevelOf(string line)
        {
            if (line.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0) return "ERROR";
            if (line.IndexOf("WARN", StringComparison.OrdinalIgnoreCase) >= 0) return "WARN";
            if (line.IndexOf("INFO", StringComparison.OrdinalIgnoreCase) >= 0) return "INFO";
            if (line.IndexOf("DEBUG", StringComparison.OrdinalIgnoreCase) >= 0) return "DEBUG";
            return null;
        }

        void DebouncedFilter()
        {
            debounce.Stop();
            if (lines.Count > 0) debounce.Start();
        }

        void ApplyFilter()
        {
            shown.Clear();
            string kw = txtFilter.Text;
            Regex re = null;
            if (chkRegex.Checked && kw.Length > 0)
            {
                try { re = new Regex(kw, RegexOptions.Compiled); }
                catch (ArgumentException ex) { lblStatus.Text = "正则表达式无效：" + ex.Message; return; }
            }
            foreach (var line in lines)
            {
                string lv = LevelOf(line);
                bool lvOk = lv == null ||
                    (lv == "ERROR" && chkErr.Checked) || (lv == "WARN" && chkWarn.Checked) ||
                    (lv == "INFO" && chkInfo.Checked) || (lv == "DEBUG" && chkDebug.Checked);
                if (!lvOk) continue;
                if (kw.Length > 0)
                {
                    if (re != null) { if (!re.IsMatch(line)) continue; }
                    else if (line.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0) continue;
                }
                shown.Add(line);
            }
            Render();
            UpdateStatus();
        }

        void Render()
        {
            SetRedraw(rtb, false);
            rtb.Clear();
            int cap = Math.Min(shown.Count, MAX_RENDER_LINES);
            for (int i = 0; i < cap; i++)
            {
                string line = shown[i];
                string lv = LevelOf(line);
                Color c = lv == "ERROR" ? Color.Red : lv == "WARN" ? Color.DarkOrange :
                          lv == "INFO" ? Color.Gray : lv == "DEBUG" ? Color.LightGray : Color.Black;
                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionLength = 0;
                rtb.SelectionColor = c;
                rtb.AppendText(line + "\n");
            }
            if (shown.Count > MAX_RENDER_LINES)
            {
                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionColor = Color.Blue;
                rtb.AppendText("\n…… 已加载 " + shown.Count + " 行，仅渲染前 " + MAX_RENDER_LINES + " 行，请用过滤缩小范围 ……\n");
            }
            rtb.SelectionStart = 0;
            rtb.SelectionColor = Color.Black;
            SetRedraw(rtb, true);
        }

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        static void SetRedraw(Control c, bool on)
        {
            SendMessage(c.Handle, 0x000B, (IntPtr)(on ? 1 : 0), IntPtr.Zero);
            if (on) { c.Invalidate(); c.Update(); }
        }

        void UpdateStatus()
        {
            lblStatus.Text = "总行数 " + totalLines + " | 显示 " + shown.Count + " 行 | 大小 " + FormatSize(fileLen);
        }

        static string FormatSize(long b)
        {
            if (b >= 1L << 30) return (b / 1073741824.0).ToString("F2") + " GB";
            if (b >= 1L << 20) return (b / 1048576.0).ToString("F1") + " MB";
            if (b >= 1L << 10) return (b / 1024.0).ToString("F1") + " KB";
            return b + " B";
        }

        // 自动跟随：每 500ms 检查文件变化；变长增量读，变短（轮转/清空）重读尾部
        async void CheckFollow()
        {
            if (filePath == null || !File.Exists(filePath)) return;
            long len;
            try { len = new FileInfo(filePath).Length; } catch { return; }
            if (len == lastOffset && pending.Length == 0) { fileLen = len; UpdateStatus(); return; }

            followTimer.Stop();
            try
            {
                bool truncated = len < lastOffset;
                long start = truncated ? Math.Max(0, len - 5L * 1024 * 1024) : lastOffset;
                var add = await Task.Run(() =>
                {
                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        fs.Seek(start, SeekOrigin.Begin);
                        using (var ms = new MemoryStream())
                        {
                            fs.CopyTo(ms);
                            return enc.GetString(ms.ToArray());
                        }
                    }
                });
                if (truncated) { lines.Clear(); pending.Clear(); totalLines = CountLines(filePath); }

                pending.Append(add);
                var raw = pending.ToString();
                pending.Clear();
                int lastNl = raw.LastIndexOf('\n');
                if (lastNl < raw.Length - 1) // 尾部不完整行留待下次
                {
                    pending.Append(raw.Substring(lastNl + 1));
                    raw = raw.Substring(0, lastNl + 1);
                }
                foreach (var l in raw.Split('\n'))
                {
                    var line = l.EndsWith("\r") ? l.Substring(0, l.Length - 1) : l;
                    if (line.Length > 0) lines.Add(line);
                }
                lastOffset = len;
                fileLen = len;
                ApplyFilter();
            }
            catch (Exception ex)
            {
                lblStatus.Text = "跟随读取失败：" + ex.Message;
            }
            finally { followTimer.Start(); }
        }

        // 搜索定位：下一个/上一个，命中行滚动到可见并高亮
        void Search(bool forward)
        {
            string word = txtSearch.Text;
            if (word.Length == 0 || shown.Count == 0) return;
            string text = rtb.Text;
            int idx;
            StringComparison cmp = StringComparison.OrdinalIgnoreCase;
            if (forward)
            {
                idx = text.IndexOf(word, searchPos + 1 < 0 ? 0 : searchPos + 1, cmp);
                if (idx < 0) idx = text.IndexOf(word, 0, cmp); // 回绕
            }
            else
            {
                idx = searchPos <= 0 ? -1 : text.LastIndexOf(word, searchPos - 1, searchPos, cmp);
                if (idx < 0) idx = text.LastIndexOf(word, cmp); // 回绕
            }
            if (idx < 0) { lblStatus.Text = "未找到：" + word; return; }
            searchPos = idx;
            rtb.SelectionBackColor = Color.White;
            rtb.Select(idx, word.Length);
            rtb.SelectionBackColor = Color.Yellow;
            rtb.ScrollToCaret();
            rtb.Invalidate();
        }
    }
}
