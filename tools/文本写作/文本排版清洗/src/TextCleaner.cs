using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace TextCleaner
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtInput, _txtPreview;
        List<CheckBox> _checks = new List<CheckBox>();
        Label _lblStats;

        static readonly string[] RuleNames =
        {
            "全角数字/字母 → 半角",
            "英文语境标点 → 全角标点（中文语境）",
            "连续空格 → 单个空格",
            "3 个以上连续空行 → 1 个空行",
            "去行首行尾空白",
            "中文与英文/数字之间加空格（盘古之白）",
            "段首缩进两个全角空格"
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "文本排版清洗";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(980, 620);

            var left = new Panel { Dock = DockStyle.Left, Width = 280, Padding = new Padding(8) };
            var lblRules = new Label { Text = "清洗规则（勾选生效）：", Dock = DockStyle.Top, Height = 24 };
            var panelChecks = new Panel { Dock = DockStyle.Fill };
            for (int i = 0; i < RuleNames.Length; i++)
            {
                var chk = new CheckBox { Text = RuleNames[i], AutoSize = true, Location = new Point(4, 4 + i * 26), Checked = i >= 2 };
                _checks.Add(chk);
                panelChecks.Controls.Add(chk);
            }
            var btnRun = new Button { Text = "预览清洗结果", Dock = DockStyle.Bottom, Height = 38, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White };
            var btnOpen = new Button { Text = "打开 txt 文件", Dock = DockStyle.Bottom, Height = 30 };
            left.Controls.Add(panelChecks);
            left.Controls.Add(lblRules);
            left.Controls.Add(btnOpen);
            left.Controls.Add(btnRun);
            panelChecks.BringToFront();
            lblRules.BringToFront();

            var split = new SplitContainer { Dock = DockStyle.Fill };
            _txtInput = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10F), WordWrap = false, Text = "这是一段测试文本，含全角数字１２３与English。\r\n行首  有多余    空格。\r\n\r\n\r\n\r\n连续空行很多。" };
            _txtPreview = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10F), ReadOnly = true, BackColor = Color.White, WordWrap = false };
            var lblIn = new Label { Dock = DockStyle.Top, Height = 22, Text = "原始文本：", ForeColor = Color.Gray };
            var lblOut = new Label { Dock = DockStyle.Top, Height = 22, Text = "清洗预览：", ForeColor = Color.Gray };
            split.Panel1.Controls.Add(_txtInput);
            split.Panel1.Controls.Add(lblIn);
            split.Panel2.Controls.Add(_txtPreview);
            split.Panel2.Controls.Add(lblOut);
            lblIn.BringToFront();
            lblOut.BringToFront();

            _lblStats = new Label { Dock = DockStyle.Bottom, Height = 26, ForeColor = Color.FromArgb(40, 90, 160), Text = "勾选规则后点「预览清洗结果」" };
            var btnCopy = new Button { Dock = DockStyle.Bottom, Height = 32, Text = "复制结果" };
            var btnApply = new Button { Dock = DockStyle.Bottom, Height = 32, Text = "应用回输入框" };

            Controls.Add(split);
            Controls.Add(left);
            Controls.Add(btnApply);
            Controls.Add(btnCopy);
            Controls.Add(_lblStats);
            btnApply.BringToFront();
            btnCopy.BringToFront();
            _lblStats.BringToFront();

            btnRun.Click += (s, e) => Preview();
            btnOpen.Click += (s, e) => Open();
            btnCopy.Click += (s, e) => { if (_txtPreview.Text.Length > 0) { Clipboard.SetText(_txtPreview.Text); _lblStats.Text = "已复制到剪贴板"; } };
            btnApply.Click += (s, e) => { if (_txtPreview.Text.Length > 0 && !_txtPreview.Text.StartsWith("未勾选")) { _txtInput.Text = _txtPreview.Text; } };
            Preview();
        }

        void Open()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt;*.md|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    try { _txtInput.Text = new UTF8Encoding(false, true).GetString(bytes); }
                    catch { _txtInput.Text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                    Preview();
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
            }
        }

        void Preview()
        {
            string text = _txtInput.Text;
            if (text.Length == 0) { _txtPreview.Text = "（输入为空）"; _lblStats.Text = ""; return; }
            if (!_checks.Any(c => c.Checked))
            {
                _txtPreview.Text = "未勾选任何规则";
                _lblStats.Text = "";
                return;
            }

            var stats = new int[RuleNames.Length];
            string r = text;

            if (_checks[0].Checked) r = FullWidthToHalf(r, stats, 0);
            if (_checks[1].Checked) r = HalfPunctToFull(r, stats, 1);
            if (_checks[2].Checked) r = Replace(r, "[ \t]{2,}", " ", stats, 2);
            if (_checks[3].Checked) r = Replace(r, "(\r?\n){3,}", "\r\n\r\n", stats, 3);
            if (_checks[4].Checked)
            {
                var lines = r.Replace("\r\n", "\n").Split('\n');
                int cnt = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    var trimmed = lines[i].Trim(' ', '\t', '\u3000');
                    if (trimmed != lines[i]) cnt++;
                    lines[i] = trimmed;
                }
                stats[4] = cnt;
                r = string.Join("\r\n", lines);
            }
            if (_checks[5].Checked) r = Pangu(r, stats, 5);
            if (_checks[6].Checked)
            {
                var lines = r.Replace("\r\n", "\n").Split('\n');
                int cnt = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Length > 0 && !lines[i].StartsWith("\u3000"))
                    {
                        lines[i] = "\u3000\u3000" + lines[i];
                        cnt++;
                    }
                }
                stats[6] = cnt;
                r = string.Join("\r\n", lines);
            }

            _txtPreview.Text = r;
            var sb = new StringBuilder("命中统计：");
            for (int i = 0; i < RuleNames.Length; i++)
            {
                if (_checks[i].Checked) sb.Append(RuleNames[i].Split('（')[0].Split('（')[0]).Append("×").Append(stats[i]).Append("  ");
            }
            _lblStats.Text = sb.ToString();
        }

        string Replace(string input, string pattern, string replacement, int[] stats, int idx)
        {
            var m = Regex.Matches(input, pattern);
            stats[idx] = m.Count;
            return Regex.Replace(input, pattern, replacement);
        }

        static string FullWidthToHalf(string s, int[] stats, int idx)
        {
            int cnt = 0;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                char o = c;
                if (c >= 0xFF01 && c <= 0xFF5E) o = (char)(c - 0xFEE0);
                else if (c == 0x3000) o = ' ';
                if (o != c && (char.IsDigit(o) || (o >= 'A' && o <= 'Z') || (o >= 'a' && o <= 'z') || o == ' ')) cnt++;
                sb.Append(o);
            }
            stats[idx] = cnt;
            return sb.ToString();
        }

        static string HalfPunctToFull(string s, int[] stats, int idx)
        {
            // 仅替换「前后均为中文」语境的英文标点，避免破坏代码/URL
            var map = new[] { ',', '.', ':', ';', '?', '!' };
            var full = new[] { "，", "。", "：", "；", "？", "！" };
            int cnt = 0;
            var sb = new StringBuilder(s);
            for (int i = 0; i < sb.Length; i++)
            {
                int m = Array.IndexOf(map, sb[i]);
                if (m < 0) continue;
                char prev = i > 0 ? sb[i - 1] : ' ';
                char next = i < sb.Length - 1 ? sb[i + 1] : ' ';
                if (IsCjk(prev) && (IsCjk(next) || char.IsWhiteSpace(next) || i == sb.Length - 1))
                {
                    sb[i] = full[m][0];
                    cnt++;
                }
            }
            stats[idx] = cnt;
            return sb.ToString();
        }

        static bool IsCjk(char c) { return c >= 0x4E00 && c <= 0x9FFF; }

        static string Pangu(string s, int[] stats, int idx)
        {
            int before = s.Length;
            string r = Regex.Replace(s, @"([\u4e00-\u9fff])([A-Za-z0-9@#$%&+=*_/])", "$1 $2");
            r = Regex.Replace(r, @"([A-Za-z0-9@#$%&+=*_/])([\u4e00-\u9fff])", "$1 $2");
            stats[idx] = s.Length == r.Length ? 0 : (r.Length - s.Length);
            return r;
        }
    }
}
