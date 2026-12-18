using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DiffTool
{
    public class MainForm : Form
    {
        readonly TextBox txtLeft = new TextBox();
        readonly TextBox txtRight = new TextBox();
        readonly RichTextBox rtbResult = new RichTextBox();
        readonly Label lblStats = new Label();

        class DiffLine
        {
            public char Kind;   // '=' 相同，'-' 仅左侧，'+' 仅右侧
            public string Text;
            public int LeftNo;
            public int RightNo;
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "文本对比";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(840, 580);
            Size = new Size(1000, 700);

            var btnLoadL = new Button { Text = "载入左侧文件…", Size = new Size(120, 26), Location = new Point(10, 8) };
            var btnLoadR = new Button { Text = "载入右侧文件…", Size = new Size(120, 26), Location = new Point(136, 8) };
            var btnCompare = new Button { Text = "对比", Size = new Size(80, 26), Location = new Point(280, 8) };
            var btnSwap = new Button { Text = "交换左右", Size = new Size(80, 26), Location = new Point(368, 8) };
            var btnClear = new Button { Text = "清空", Size = new Size(70, 26), Location = new Point(456, 8) };

            InitEditor(txtLeft);
            InitEditor(txtRight);

            var tlp = new TableLayoutPanel
            {
                Location = new Point(10, 42),
                Size = new Size(964, 190),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                ColumnCount = 2,
                RowCount = 1
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlp.Controls.Add(txtLeft, 0, 0);
            tlp.Controls.Add(txtRight, 1, 0);

            var pnlResult = new Panel
            {
                Location = new Point(10, 244),
                Size = new Size(964, 386),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            rtbResult.Dock = DockStyle.Fill;
            rtbResult.ReadOnly = true;
            rtbResult.BackColor = Color.White;
            rtbResult.WordWrap = false;
            rtbResult.ScrollBars = RichTextBoxScrollBars.Both;
            rtbResult.Font = new Font("Consolas", 10F);
            lblStats.Dock = DockStyle.Bottom;
            lblStats.Height = 26;
            lblStats.TextAlign = ContentAlignment.MiddleLeft;
            lblStats.ForeColor = Color.DimGray;
            lblStats.Text = "相同 0 行 / 左侧独有 0 行 / 右侧独有 0 行";
            pnlResult.Controls.Add(rtbResult);
            pnlResult.Controls.Add(lblStats);

            btnLoadL.Click += delegate { LoadFile(true); };
            btnLoadR.Click += delegate { LoadFile(false); };
            btnCompare.Click += delegate { Compare(); };
            btnSwap.Click += delegate
            {
                string t = txtLeft.Text;
                txtLeft.Text = txtRight.Text;
                txtRight.Text = t;
                ClearResult();
            };
            btnClear.Click += delegate
            {
                txtLeft.Text = "";
                txtRight.Text = "";
                ClearResult();
            };

            Controls.Add(pnlResult);
            Controls.Add(tlp);
            Controls.AddRange(new Control[] { btnLoadL, btnLoadR, btnCompare, btnSwap, btnClear });

            txtLeft.Text = "GeekHub 开发工具箱\n版本 1.0.0\n支持 JSON 处理\n作者：GeekHub";
            txtRight.Text = "GeekHub 开发工具箱\n版本 1.1.0\n支持 JSON 处理\n新增正则测试器\n作者：GeekHub";
        }

        void InitEditor(TextBox txt)
        {
            txt.Multiline = true;
            txt.WordWrap = false;
            txt.ScrollBars = ScrollBars.Both;
            txt.Font = new Font("Consolas", 10F);
            txt.AcceptsTab = true;
            txt.AcceptsReturn = true;
            txt.Dock = DockStyle.Fill;
        }

        void LoadFile(bool left)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = left ? "载入左侧文件" : "载入右侧文件",
                Filter = "文本文件|*.txt;*.log;*.md;*.csv;*.json;*.xml;*.cs;*.ini;*.yaml|所有文件|*.*"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = ReadTextFile(dlg.FileName);
                    if (left) txtLeft.Text = text;
                    else txtRight.Text = text;
                    ClearResult();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("读取文件失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // 依次尝试 UTF-8 严格解码 → GB18030 → 系统默认编码
        static string ReadTextFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text;
            try { text = new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException)
            {
                try { text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                catch (ArgumentException) { text = Encoding.Default.GetString(bytes); }
            }
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            return text;
        }

        static string[] SplitLines(string s)
        {
            if (string.IsNullOrEmpty(s)) return new string[0];
            return s.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        }

        void Compare()
        {
            string[] a = SplitLines(txtLeft.Text);
            string[] b = SplitLines(txtRight.Text);
            if (a.Length == 0 && b.Length == 0)
            {
                MessageBox.Show("请先在两侧输入或载入要对比的文本", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            long cells = (long)a.Length * b.Length;
            if (cells > 150000000)
            {
                MessageBox.Show("两侧行数过大（LCS 对比表约需 " + (cells * 4.0 / 1048576.0).ToString("F0") + " MB 内存），无法进行逐行对比。\n建议截取关键片段后再试。",
                    "无法对比", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (a.Length > 2000 || b.Length > 2000 || cells > 4000000)
            {
                string msg = string.Format("左侧 {0} 行、右侧 {1} 行，逐行对比（LCS 算法）可能需要数秒。", a.Length, b.Length);
                if (cells > 16000000)
                    msg += string.Format("\n预计动态规划表占用内存约 {0:F0} MB。", cells * 4.0 / 1048576.0);
                msg += "\n是否继续？";
                if (MessageBox.Show(msg, "耗时提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button1) != DialogResult.Yes) return;
            }
            Cursor = Cursors.WaitCursor;
            try
            {
                Render(Diff(a, b));
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        // 手写 LCS：dp[i,j] 为 a[i..] 与 b[j..] 的最长公共子序列长度，再回溯出编辑序列
        List<DiffLine> Diff(string[] a, string[] b)
        {
            int n = a.Length, m = b.Length;
            var dp = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    dp[i, j] = a[i] == b[j] ? dp[i + 1, j + 1] + 1 : Math.Max(dp[i + 1, j], dp[i, j + 1]);

            var ops = new List<DiffLine>(n + m);
            int x = 0, y = 0;
            while (x < n && y < m)
            {
                if (a[x] == b[y])
                {
                    ops.Add(new DiffLine { Kind = '=', Text = a[x], LeftNo = x + 1, RightNo = y + 1 });
                    x++; y++;
                }
                else if (dp[x + 1, y] >= dp[x, y + 1])
                {
                    ops.Add(new DiffLine { Kind = '-', Text = a[x], LeftNo = x + 1 });
                    x++;
                }
                else
                {
                    ops.Add(new DiffLine { Kind = '+', Text = b[y], RightNo = y + 1 });
                    y++;
                }
            }
            while (x < n) { ops.Add(new DiffLine { Kind = '-', Text = a[x], LeftNo = x + 1 }); x++; }
            while (y < m) { ops.Add(new DiffLine { Kind = '+', Text = b[y], RightNo = y + 1 }); y++; }
            return ops;
        }

        void Render(List<DiffLine> ops)
        {
            var sb = new StringBuilder();
            var spans = new List<int[]>(); // start, len, kind
            int eq = 0, del = 0, ins = 0;
            foreach (DiffLine op in ops)
            {
                string line;
                if (op.Kind == '=') { line = string.Format("  L{0,-5} R{1,-5} | {2}", op.LeftNo, op.RightNo, op.Text); eq++; }
                else if (op.Kind == '-') { line = string.Format("- L{0,-5}         | {1}", op.LeftNo, op.Text); del++; }
                else { line = string.Format("+         R{0,-5} | {1}", op.RightNo, op.Text); ins++; }
                int start = sb.Length;
                sb.Append(line).Append('\n');
                spans.Add(new[] { start, line.Length + 1, op.Kind == '=' ? 0 : (op.Kind == '-' ? 1 : 2) });
            }
            rtbResult.Text = sb.ToString();
            Color eqBg = Color.FromArgb(243, 243, 243), delBg = Color.FromArgb(255, 205, 205), insBg = Color.FromArgb(205, 240, 205);
            Color eqFg = Color.FromArgb(140, 140, 140), delFg = Color.FromArgb(160, 30, 30), insFg = Color.FromArgb(20, 110, 30);
            for (int i = 0; i < spans.Count; i++)
            {
                int[] sp = spans[i];
                rtbResult.Select(sp[0], sp[1]);
                if (sp[2] == 0) { rtbResult.SelectionBackColor = eqBg; rtbResult.SelectionColor = eqFg; }
                else if (sp[2] == 1) { rtbResult.SelectionBackColor = delBg; rtbResult.SelectionColor = delFg; }
                else { rtbResult.SelectionBackColor = insBg; rtbResult.SelectionColor = insFg; }
            }
            rtbResult.Select(0, 0);
            lblStats.Text = string.Format("相同 {0} 行 / 左侧独有 {1} 行 / 右侧独有 {2} 行", eq, del, ins);
        }

        void ClearResult()
        {
            rtbResult.Clear();
            lblStats.Text = "相同 0 行 / 左侧独有 0 行 / 右侧独有 0 行";
        }
    }
}
