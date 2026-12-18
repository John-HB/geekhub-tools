using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.DurationSum
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序遇到未处理的异常：\r\n" + e.Exception.Message, "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序遇到严重异常：\r\n" + (ex != null ? ex.Message : "未知错误"), "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private readonly TextBox txtInput = new TextBox();
        private readonly ListView lst = new ListView();
        private readonly Label lblSummary = new Label();
        private bool populating;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "时长求和统计";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(720, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "粘贴时长（每行一条）", Location = new Point(16, 16), Size = new Size(150, 23) });
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "支持 hh:mm:ss、mm:ss、纯秒、1h20m30s；行内空格后视为备注", AutoSize = true, Location = new Point(170, 16) });

            txtInput.Multiline = true;
            txtInput.ScrollBars = ScrollBars.Vertical;
            txtInput.Location = new Point(16, 44);
            txtInput.Size = new Size(300, 360);
            txtInput.Text = "";
            Controls.Add(txtInput);

            lst.View = View.Details;
            lst.CheckBoxes = true;
            lst.FullRowSelect = true;
            lst.GridLines = true;
            lst.Location = new Point(330, 44);
            lst.Size = new Size(375, 360);
            lst.Columns.Add("#", 36);
            lst.Columns.Add("原始输入", 150);
            lst.Columns.Add("解析为", 110);
            lst.Columns.Add("秒", 65);
            lst.ItemCheck += (s, e) => { if (!populating) Recalc(); };
            Controls.Add(lst);

            var btnCalc = new Button { Text = "统计", Location = new Point(16, 414), Size = new Size(90, 30) };
            btnCalc.Click += (s, e) => ParseAll();
            Controls.Add(btnCalc);

            var btnCopy = new Button { Text = "复制总和", Location = new Point(116, 414), Size = new Size(90, 30) };
            btnCopy.Click += (s, e) => CopySum();
            Controls.Add(btnCopy);

            var btnClear = new Button { Text = "清空", Location = new Point(206, 414), Size = new Size(70, 30) };
            btnClear.Click += (s, e) => ClearAll();
            Controls.Add(btnClear);

            lblSummary.Location = new Point(300, 414);
            lblSummary.Size = new Size(405, 32);
            lblSummary.BackColor = Color.WhiteSmoke;
            lblSummary.Text = "尚未统计";
            Controls.Add(lblSummary);
        }

        private void ParseAll()
        {
            populating = true;
            lst.Items.Clear();
            int row = 0;
            foreach (string raw in txtInput.Lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                row++;
                long? sec = ParseDuration(line);
                var it = new ListViewItem(row.ToString(CultureInfo.InvariantCulture));
                it.SubItems.Add(line);
                if (sec.HasValue)
                {
                    it.SubItems.Add(Fmt(sec.Value));
                    it.SubItems.Add(sec.Value.ToString(CultureInfo.InvariantCulture));
                    it.Tag = sec.Value;
                }
                else
                {
                    it.SubItems.Add("无法解析");
                    it.SubItems.Add("-");
                    it.ForeColor = Color.Firebrick;
                    it.Tag = null;
                }
                lst.Items.Add(it);
            }
            populating = false;
            Recalc();
        }

        private void Recalc()
        {
            long sum = 0;
            int count = 0;
            int bad = 0;
            foreach (ListViewItem it in lst.Items)
            {
                if (it.Tag == null) { bad++; continue; }
                if (it.Checked) continue; // 勾选 = 排除
                sum += Convert.ToInt64(it.Tag, CultureInfo.InvariantCulture);
                count++;
            }
            lblSummary.Text = "总和：" + Fmt(sum) + "    平均：" + (count > 0 ? Fmt((long)Math.Round((double)sum / count)) : "-") + "    参与条数：" + count
                + (bad > 0 ? "（解析失败 " + bad + " 行，红字显示）" : "");
        }

        private void CopySum()
        {
            long sum = 0;
            int count = 0;
            foreach (ListViewItem it in lst.Items)
            {
                if (it.Tag == null || it.Checked) continue;
                sum += Convert.ToInt64(it.Tag, CultureInfo.InvariantCulture);
                count++;
            }
            if (count == 0)
            {
                MessageBox.Show("当前没有参与统计的行。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Clipboard.SetText(Fmt(sum)); } catch { }
        }

        private void ClearAll()
        {
            if (txtInput.Text.Length > 0 &&
                MessageBox.Show("确定清空输入与统计结果吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            txtInput.Text = "";
            populating = true;
            lst.Items.Clear();
            populating = false;
            lblSummary.Text = "尚未统计";
        }

        // 手写时长解析：hh:mm:ss / mm:ss / 纯秒 / 1h20m30s
        private static long? ParseDuration(string raw)
        {
            string s = raw.Trim();
            if (s.Length == 0) return null;
            int sp = s.IndexOfAny(new[] { ' ', '\t' });
            if (sp >= 0) s = s.Substring(0, sp).Trim(); // 忽略行内备注
            if (s.Length == 0) return null;
            s = s.Replace("：", ":");

            if (s.IndexOf(':') >= 0)
            {
                string[] parts = s.Split(':');
                if (parts.Length > 3) return null;
                long sec = 0;
                for (int i = 0; i < parts.Length; i++)
                {
                    long v;
                    if (!long.TryParse(parts[parts.Length - 1 - i].Trim(), out v) || v < 0) return null;
                    sec += v * (long)Math.Pow(60, i);
                }
                return sec;
            }

            long total = 0;
            long num = 0;
            bool hasNum = false;
            bool anyUnit = false;
            foreach (char c in s)
            {
                if (c >= '0' && c <= '9')
                {
                    num = num * 10 + (c - '0');
                    hasNum = true;
                    continue;
                }
                char u = char.ToLowerInvariant(c);
                long mult = u == 'h' ? 3600 : u == 'm' ? 60 : u == 's' ? 1 : 0;
                if (mult == 0 || !hasNum) return null;
                total += num * mult;
                num = 0;
                hasNum = false;
                anyUnit = true;
            }
            if (hasNum) total += num; // 末尾不带单位的数字按秒
            if (!anyUnit && num == 0 && total == 0 && !hasNum) return null;
            return total;
        }

        private static string Fmt(long s)
        {
            long h = s / 3600, m = (s % 3600) / 60, ss = s % 60;
            return h + ":" + m.ToString("00", CultureInfo.InvariantCulture) + ":" + ss.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
