using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RegexTesterTool
{
    public class MainForm : Form
    {
        const int MaxMatches = 5000;      // 列表与高亮的上限，防止空匹配爆炸
        const int MaxHighlight = 20000;

        readonly TextBox txtPattern = new TextBox();
        readonly CheckBox chkI = new CheckBox();
        readonly CheckBox chkM = new CheckBox();
        readonly CheckBox chkS = new CheckBox();
        readonly CheckBox chkN = new CheckBox();
        readonly TextBox txtText = new TextBox();
        readonly RichTextBox rtbResult = new RichTextBox();
        readonly ListBox lstMatches = new ListBox();
        readonly ListView lvGroups = new ListView();
        readonly TextBox txtReplace = new TextBox();
        readonly RichTextBox rtbPreview = new RichTextBox();
        readonly Label lblError = new Label();
        readonly Label lblMatchInfo = new Label();
        readonly Timer debounce = new Timer();
        List<Match> matches = new List<Match>();
        Regex curRegex;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "正则测试器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(880, 620);
            Size = new Size(980, 720);

            var lblPat = new Label { Text = "正则模式：", AutoSize = true, Location = new Point(10, 13) };
            txtPattern.SetBounds(82, 9, 860, 23);
            txtPattern.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtPattern.Font = new Font("Consolas", 10F);

            chkI.SetBounds(82, 38, 20, 22); chkI.Text = "忽略大小写 (i)"; chkI.AutoSize = true;
            chkM.SetBounds(200, 38, 20, 22); chkM.Text = "多行模式 (m)"; chkM.AutoSize = true;
            chkS.SetBounds(310, 38, 20, 22); chkS.Text = "单行模式 (s)"; chkS.AutoSize = true;
            chkN.SetBounds(445, 38, 20, 22); chkN.Text = "仅显式命名分组 (n)"; chkN.AutoSize = true;

            var lblText = new Label { Text = "测试文本：", AutoSize = true, Location = new Point(10, 68) };
            txtText.SetBounds(82, 64, 860, 104);
            txtText.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtText.Multiline = true;
            txtText.WordWrap = false;
            txtText.ScrollBars = ScrollBars.Both;
            txtText.Font = new Font("Consolas", 10F);
            txtText.AcceptsTab = true;
            txtText.AcceptsReturn = true;

            lblMatchInfo.AutoSize = true;
            lblMatchInfo.Location = new Point(10, 178);
            lblMatchInfo.Text = "匹配结果：";

            rtbResult.SetBounds(10, 198, 560, 240);
            rtbResult.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            rtbResult.ReadOnly = true;
            rtbResult.BackColor = Color.White;
            rtbResult.WordWrap = false;
            rtbResult.Font = new Font("Consolas", 10F);

            lstMatches.SetBounds(580, 198, 370, 132);
            lstMatches.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lstMatches.Font = new Font("Consolas", 9F);
            lstMatches.IntegralHeight = false;

            lvGroups.SetBounds(580, 334, 370, 104);
            lvGroups.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            lvGroups.View = View.Details;
            lvGroups.FullRowSelect = true;
            lvGroups.Columns.Add("组名", 80);
            lvGroups.Columns.Add("值", 160);
            lvGroups.Columns.Add("索引", 55);
            lvGroups.Columns.Add("长度", 55);

            var lblRep = new Label { Text = "替换为：", AutoSize = true, Location = new Point(10, 449) };
            txtReplace.SetBounds(82, 445, 860, 23);
            txtReplace.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtReplace.Font = new Font("Consolas", 10F);

            var lblPrev = new Label { Text = "替换预览：", AutoSize = true, Location = new Point(10, 480) };
            rtbPreview.SetBounds(82, 476, 860, 116);
            rtbPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rtbPreview.ReadOnly = true;
            rtbPreview.BackColor = Color.White;
            rtbPreview.WordWrap = false;
            rtbPreview.Font = new Font("Consolas", 10F);

            lblError.SetBounds(82, 600, 860, 44);
            lblError.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblError.ForeColor = Color.Firebrick;
            lblError.Text = "";

            Controls.AddRange(new Control[]
            {
                lblPat, txtPattern, chkI, chkM, chkS, chkN,
                lblText, txtText, lblMatchInfo,
                rtbResult, lstMatches, lvGroups,
                lblRep, txtReplace, lblPrev, rtbPreview, lblError
            });

            txtPattern.Text = "1[358]\\d{9}|ORD-\\d{4,}";
            txtText.Text = "订单 ORD-20261125-001 已发货\r\n联系电话 13812345678\r\n备用号码 139-8765-4321\r\n邮箱 test@example.com\r\n到货日期 2026-12-01";
            txtReplace.Text = "[已脱敏]";

            debounce.Interval = 300;
            debounce.Tick += delegate { debounce.Stop(); Analyze(); };
            txtPattern.TextChanged += Schedule;
            txtText.TextChanged += Schedule;
            txtReplace.TextChanged += Schedule;
            chkI.CheckedChanged += Schedule;
            chkM.CheckedChanged += Schedule;
            chkS.CheckedChanged += Schedule;
            chkN.CheckedChanged += Schedule;
            lstMatches.SelectedIndexChanged += delegate { ShowGroups(lstMatches.SelectedIndex); };

            // RichTextBox 高亮需要句柄，放到 Load 之后执行
            Load += delegate { Analyze(); };
        }

        void Schedule(object sender, EventArgs e)
        {
            debounce.Stop();
            debounce.Start();
        }

        void Analyze()
        {
            matches = new List<Match>();
            curRegex = null;
            lstMatches.Items.Clear();
            lvGroups.Items.Clear();
            rtbResult.Clear();
            rtbPreview.Clear();
            lblError.Text = "";

            string pattern = txtPattern.Text;
            if (pattern.Length == 0)
            {
                lblMatchInfo.Text = "匹配结果：请输入正则模式";
                rtbResult.Text = txtText.Text;
                return;
            }

            RegexOptions opt = RegexOptions.None;
            if (chkI.Checked) opt |= RegexOptions.IgnoreCase;
            if (chkM.Checked) opt |= RegexOptions.Multiline;
            if (chkS.Checked) opt |= RegexOptions.Singleline;
            if (chkN.Checked) opt |= RegexOptions.ExplicitCapture;

            Regex rx;
            try { rx = new Regex(pattern, opt, TimeSpan.FromSeconds(2)); }
            catch (ArgumentException ex)
            {
                lblMatchInfo.Text = "匹配结果：模式无效";
                lblError.Text = "正则表达式错误：" + ex.Message;
                return;
            }
            curRegex = rx;

            string text = txtText.Text;
            int pos = 0;
            bool timeout = false;
            while (matches.Count < MaxMatches)
            {
                Match m;
                try { m = rx.Match(text, pos); }
                catch (RegexMatchTimeoutException) { timeout = true; break; }
                if (!m.Success) break;
                matches.Add(m);
                // 空匹配时前进 1 位，避免死循环
                pos = m.Index + (m.Length == 0 ? 1 : m.Length);
                if (pos > text.Length) break;
            }
            bool truncated = false;
            if (!timeout && matches.Count >= MaxMatches && pos <= text.Length)
            {
                try { truncated = rx.Match(text, pos).Success; }
                catch (RegexMatchTimeoutException) { truncated = true; }
            }

            // 高亮：两种底色交替，便于区分相邻匹配
            rtbResult.Text = text;
            if (text.Length > 0)
            {
                rtbResult.SelectAll();
                rtbResult.SelectionBackColor = Color.White;
                Color c1 = Color.FromArgb(255, 232, 132);
                Color c2 = Color.FromArgb(178, 223, 178);
                int hiEnd = Math.Min(matches.Count, MaxHighlight);
                for (int i = 0; i < hiEnd; i++)
                {
                    Match m = matches[i];
                    if (m.Length > 0)
                    {
                        rtbResult.Select(m.Index, m.Length);
                        rtbResult.SelectionBackColor = (i % 2 == 0) ? c1 : c2;
                    }
                }
                rtbResult.Select(0, 0);
            }

            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                string val = m.Length == 0 ? "(空匹配)" : DisplayText(m.Value, 42);
                lstMatches.Items.Add(string.Format("[{0}] {1}  @{2}({3})", i + 1, val, m.Index, m.Length));
            }

            lblMatchInfo.Text = string.Format("匹配结果：共 {0} 处{1}{2}",
                matches.Count,
                truncated ? string.Format("（仅显示前 {0} 处）", MaxMatches) : "",
                timeout ? "；匹配超时，结果不完整" : "");
            if (timeout)
                lblError.Text = "匹配超时（超过 2 秒）：正则可能存在灾难性回溯，请简化模式或缩小文本范围。";

            UpdatePreview(rx, text);
        }

        void ShowGroups(int idx)
        {
            lvGroups.Items.Clear();
            if (idx < 0 || idx >= matches.Count || curRegex == null) return;
            Match m = matches[idx];
            foreach (string name in curRegex.GetGroupNames())
            {
                Group g = m.Groups[name];
                var item = new ListViewItem(name == "0" ? "0（整体）" : name);
                if (g.Success)
                {
                    string v = g.Value.Length == 0 ? "(空)" : DisplayText(g.Value, 80);
                    item.SubItems.Add(v);
                    item.SubItems.Add(g.Index.ToString());
                    item.SubItems.Add(g.Length.ToString());
                }
                else
                {
                    item.SubItems.Add("(未参与匹配)");
                    item.SubItems.Add("-");
                    item.SubItems.Add("-");
                }
                lvGroups.Items.Add(item);
            }
        }

        void UpdatePreview(Regex rx, string text)
        {
            try
            {
                string rep = rx.Replace(text, txtReplace.Text);
                if (rep.Length > 20000) rep = rep.Substring(0, 20000) + "\n…（预览已截断）";
                rtbPreview.Text = rep;
                rtbPreview.SelectAll();
                rtbPreview.SelectionColor = Color.Black;
                rtbPreview.Select(0, 0);
            }
            catch (ArgumentException ex)
            {
                rtbPreview.Text = "替换表达式错误：" + ex.Message;
                rtbPreview.SelectAll();
                rtbPreview.SelectionColor = Color.Firebrick;
                rtbPreview.Select(0, 0);
            }
            catch (RegexMatchTimeoutException)
            {
                rtbPreview.Text = "替换超时（超过 2 秒），请简化正则模式。";
                rtbPreview.SelectAll();
                rtbPreview.SelectionColor = Color.Firebrick;
                rtbPreview.Select(0, 0);
            }
        }

        static string DisplayText(string s, int max)
        {
            if (s.Length > max) s = s.Substring(0, max) + "…";
            return s.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }
    }
}
