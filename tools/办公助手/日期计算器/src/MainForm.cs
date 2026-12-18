using System;
using System.Globalization;
using System.Drawing;
using System.Windows.Forms;

namespace DateCalcTool
{
    internal class MainForm : Form
    {
        // —— ① 间隔计算 ——
        private readonly DateTimePicker dtpStart = new DateTimePicker();
        private readonly DateTimePicker dtpEnd = new DateTimePicker();
        private readonly TextBox txtGap = new TextBox();

        // —— ② 日期加减 ——
        private readonly DateTimePicker dtpBase = new DateTimePicker();
        private readonly TextBox txtAmount = new TextBox();
        private readonly ComboBox cboUnit = new ComboBox();
        private readonly CheckBox chkSkipWeekend = new CheckBox();
        private readonly TextBox txtAddResult = new TextBox();

        // —— ③ 倒数日 ——
        private readonly DateTimePicker dtpTarget = new DateTimePicker();
        private readonly TextBox txtCountdown = new TextBox();

        private static readonly string[] WeekNames = { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "日期计算器";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(520, 560);
            Size = new Size(560, 640);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildGapPage());
            tabs.TabPages.Add(BuildAddPage());
            tabs.TabPages.Add(BuildCountdownPage());
            Controls.Add(tabs);

            HookEvents();
            UpdateGap();
            UpdateAdd();
            UpdateCountdown();
        }

        private static DateTimePicker MakePicker(bool withTime)
        {
            var p = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = withTime ? "yyyy-MM-dd HH:mm:ss" : "yyyy-MM-dd",
                Width = withTime ? 180 : 150,
                ShowUpDown = false
            };
            return p;
        }

        private static Label MakeResultBox()
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10),
                AutoEllipsis = false,
                TextAlign = ContentAlignment.TopLeft,
                ForeColor = Color.Black
            };
        }

        private TabPage BuildGapPage()
        {
            var page = new TabPage("间隔计算");
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(12),
                AutoSize = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            dtpStart.Value = DateTime.Today;
            dtpEnd.Value = DateTime.Today.AddDays(30);
            txtGap.Multiline = true;
            txtGap.ReadOnly = true;
            txtGap.Height = 120;
            txtGap.BackColor = Color.White;
            txtGap.Dock = DockStyle.Fill;
            txtGap.Margin = new Padding(0, 12, 0, 0);
            layout.SetColumnSpan(txtGap, 2);

            layout.Controls.Add(new Label { Text = "开始日期时间：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            layout.Controls.Add(dtpStart, 1, 0);
            layout.Controls.Add(new Label { Text = "结束日期时间：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 1);
            layout.Controls.Add(dtpEnd, 1, 1);
            layout.Controls.Add(new Label { Text = "计算结果：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
            layout.Controls.Add(txtGap, 1, 3);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildAddPage()
        {
            var page = new TabPage("日期加减");
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(12)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            dtpBase.Value = DateTime.Today;
            txtAmount.Text = "10";
            cboUnit.Items.AddRange(new object[] { "天", "周", "月", "年" });
            cboUnit.SelectedIndex = 0;
            cboUnit.DropDownStyle = ComboBoxStyle.DropDownList;
            txtAddResult.Multiline = true;
            txtAddResult.ReadOnly = true;
            txtAddResult.Height = 80;
            txtAddResult.BackColor = Color.White;
            txtAddResult.Dock = DockStyle.Fill;
            txtAddResult.Margin = new Padding(0, 12, 0, 0);
            layout.SetColumnSpan(txtAddResult, 2);

            var row = 0;
            layout.Controls.Add(new Label { Text = "基准日期：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            layout.Controls.Add(dtpBase, 1, row++);
            layout.Controls.Add(new Label { Text = "加减数量：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            layout.Controls.Add(txtAmount, 1, row++);
            layout.Controls.Add(new Label { Text = "单位：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            layout.Controls.Add(cboUnit, 1, row++);
            chkSkipWeekend.Text = "跳过周末（仅对天/周生效，结果落在周末时顺延到下周一）";
            chkSkipWeekend.AutoSize = true;
            layout.SetColumnSpan(chkSkipWeekend, 2);
            layout.Controls.Add(chkSkipWeekend, 0, row++);
            layout.Controls.Add(new Label { Text = "结果：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            layout.Controls.Add(txtAddResult, 1, row);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildCountdownPage()
        {
            var page = new TabPage("倒数日");
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(12)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            dtpTarget.Value = DateTime.Today.AddDays(100);
            txtCountdown.Multiline = true;
            txtCountdown.ReadOnly = true;
            txtCountdown.Height = 80;
            txtCountdown.BackColor = Color.White;
            txtCountdown.Dock = DockStyle.Fill;
            txtCountdown.Margin = new Padding(0, 12, 0, 0);
            layout.SetColumnSpan(txtCountdown, 2);

            layout.Controls.Add(new Label { Text = "目标日期：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            layout.Controls.Add(dtpTarget, 1, 0);
            var btnToday = new Button { Text = "今天", AutoSize = true };
            btnToday.Click += (s, e) =>
            {
                dtpTarget.Value = DateTime.Today;
                dtpStart.Value = DateTime.Today;
                dtpEnd.Value = DateTime.Today;
                dtpBase.Value = DateTime.Today;
            };
            layout.Controls.Add(btnToday, 1, 1);
            layout.Controls.Add(new Label { Text = "结果：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
            layout.Controls.Add(txtCountdown, 1, 3);
            page.Controls.Add(layout);
            return page;
        }

        private void HookEvents()
        {
            dtpStart.ValueChanged += (s, e) => UpdateGap();
            dtpEnd.ValueChanged += (s, e) => UpdateGap();
            dtpBase.ValueChanged += (s, e) => UpdateAdd();
            txtAmount.TextChanged += (s, e) => UpdateAdd();
            cboUnit.SelectedIndexChanged += (s, e) => UpdateAdd();
            chkSkipWeekend.CheckedChanged += (s, e) => UpdateAdd();
            dtpTarget.ValueChanged += (s, e) => UpdateCountdown();
        }

        // 工作日只排除周六日
        private static int CountWorkdays(DateTime a, DateTime b)
        {
            var start = a.Date < b.Date ? a.Date : b.Date;
            var end = a.Date < b.Date ? b.Date : a.Date;
            int workdays = 0;
            for (var d = start; d <= end; d = d.AddDays(1))
                if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                    workdays++;
            return workdays;
        }

        private void UpdateGap()
        {
            try
            {
                var ts = dtpEnd.Value - dtpStart.Value;
                double absHours = Math.Abs(ts.TotalHours);
                double absMinutes = Math.Abs(ts.TotalMinutes);
                int absDays = (int)Math.Abs(ts.TotalDays);
                int workdays = CountWorkdays(dtpStart.Value, dtpEnd.Value);
                txtGap.Text = string.Format(
                    "相差总天数：{0:N0} 天\r\n工作日天数（排除周六日）：{1:N0} 天\r\n相差小时数：{2:N1} 小时\r\n相差分钟数：{3:N0} 分钟",
                    absDays, workdays, absHours, absMinutes);
            }
            catch (Exception ex)
            {
                txtGap.Text = "计算出错：" + ex.Message;
            }
        }

        // 天/周跳过周末：逐日推进，遇周末跳过
        private static DateTime AddDaysSkippingWeekend(DateTime date, int days)
        {
            var d = date;
            int step = Math.Abs(days);
            int sign = days >= 0 ? 1 : -1;
            for (int i = 0; i < step; i++)
            {
                d = d.AddDays(sign);
                while (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
                    d = d.AddDays(sign);
            }
            return d;
        }

        private void UpdateAdd()
        {
            try
            {
                long amount;
                if (!long.TryParse(txtAmount.Text.Trim(), out amount))
                {
                    txtAddResult.Text = "请输入有效的整数（可为负数表示往前推算）";
                    return;
                }
                DateTime result = dtpBase.Value.Date;
                switch (cboUnit.SelectedIndex)
                {
                    case 0: // 天
                        result = chkSkipWeekend.Checked
                            ? AddDaysSkippingWeekend(result, (int)amount)
                            : result.AddDays(amount);
                        break;
                    case 1: // 周
                        result = chkSkipWeekend.Checked
                            ? AddDaysSkippingWeekend(result, (int)amount * 7)
                            : result.AddDays(amount * 7);
                        break;
                    case 2: // 月
                        result = result.AddMonths((int)amount);
                        break;
                    case 3: // 年
                        result = result.AddYears((int)amount);
                        break;
                }
                if (chkSkipWeekend.Checked && (cboUnit.SelectedIndex == 2 || cboUnit.SelectedIndex == 3))
                    txtAddResult.Text = "注意：「跳过周末」仅对天/周单位生效。\r\n结果日期：" +
                        result.ToString("yyyy-MM-dd") + "（" + WeekNames[(int)result.DayOfWeek] + "）";
                else
                    txtAddResult.Text = "结果日期：" + result.ToString("yyyy-MM-dd") +
                        "（" + WeekNames[(int)result.DayOfWeek] + "）";
            }
            catch (ArgumentOutOfRangeException)
            {
                txtAddResult.Text = "计算结果超出日期范围（须在公元 1-9999 年之间），请减小数量。";
            }
            catch (Exception ex)
            {
                txtAddResult.Text = "计算出错：" + ex.Message;
            }
        }

        private void UpdateCountdown()
        {
            try
            {
                var days = (int)(dtpTarget.Value.Date - DateTime.Today).TotalDays;
                string rel;
                if (days > 0) rel = "还有 " + days + " 天";
                else if (days == 0) rel = "就是今天！";
                else rel = "已过去 " + (-days) + " 天";
                txtCountdown.Text = "目标日期：" + dtpTarget.Value.ToString("yyyy-MM-dd") +
                    "（" + WeekNames[(int)dtpTarget.Value.DayOfWeek] + "）\r\n距今天数：" + rel;
            }
            catch (Exception ex)
            {
                txtCountdown.Text = "计算出错：" + ex.Message;
            }
        }
    }
}
