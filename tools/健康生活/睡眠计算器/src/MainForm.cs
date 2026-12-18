using System;
using System.Drawing;
using System.Windows.Forms;

namespace SleepCalc
{
    public class MainForm : Form
    {
        RadioButton rbNow, rbWake;
        DateTimePicker dtpWake;
        NumericUpDown numBuffer;
        ListView lv;
        Label lblBase;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "睡眠计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 520);
            MinimumSize = new Size(520, 460);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var pnMode = new GroupBox { Text = "模式", AutoSize = true, Width = 480, Padding = new Padding(8) };
            var flp = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            rbNow = new RadioButton { Text = "① 现在入睡，算起床时间", Checked = true, AutoSize = true };
            rbWake = new RadioButton { Text = "② 需要几点起床，算入睡时间", AutoSize = true };
            rbNow.CheckedChanged += (s, e) => Recalc();
            rbWake.CheckedChanged += (s, e) => Recalc();
            flp.Controls.Add(rbNow);
            flp.Controls.Add(rbWake);
            pnMode.Controls.Add(flp);
            root.Controls.Add(pnMode);

            var pnInput = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            dtpWake = new DateTimePicker { Format = DateTimePickerFormat.Time, ShowUpDown = true, Width = 120, Value = DateTime.Today.AddHours(7) };
            dtpWake.ValueChanged += (s, e) => Recalc();
            pnInput.Controls.Add(new Label { Text = "起床时间：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            pnInput.Controls.Add(dtpWake);
            pnInput.Controls.Add(new Label { Text = "    入睡缓冲(分钟)：", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            numBuffer = new NumericUpDown { Minimum = 0, Maximum = 120, Value = 15, Width = 60 };
            numBuffer.ValueChanged += (s, e) => Recalc();
            pnInput.Controls.Add(numBuffer);
            var btnNow = new Button { Text = "立即刷新（按当前时间）", AutoSize = true };
            btnNow.Click += (s, e) => Recalc();
            pnInput.Controls.Add(btnNow);
            var btnCopy = new Button { Text = "复制结果", AutoSize = true };
            btnCopy.Click += (s, e) =>
            {
                try
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (ListViewItem it in lv.Items)
                    {
                        var parts = new System.Collections.Generic.List<string> { it.Text };
                        foreach (ListViewItem.ListViewSubItem sub in it.SubItems)
                            parts.Add(sub.Text);
                        sb.AppendLine(string.Join("  ", parts));
                    }
                    Clipboard.SetText(sb.ToString());
                    MessageBox.Show("结果已复制到剪贴板。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("复制失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            pnInput.Controls.Add(btnCopy);
            root.Controls.Add(pnInput);

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, Margin = new Padding(0, 8, 0, 0) };
            lv.Columns.Add("档位", 110);
            lv.Columns.Add("睡眠周期", 90);
            lv.Columns.Add("睡眠时长", 110);
            lv.Columns.Add("时间", 150);
            root.Controls.Add(lv);

            var lblTips = new Label
            {
                AutoSize = true,
                ForeColor = Color.Gray,
                Margin = new Padding(0, 8, 0, 0),
                Text = "说明：按 90 分钟睡眠周期 + 15 分钟入睡缓冲估算。\r\n" +
                       "在周期结束点醒来会更轻松，绿色为推荐的 5 周期（7.5 小时）档。\r\n" +
                       "午休建议 20-30 分钟或完整 1 个周期（90 分钟），避免在深睡中被打断。"
            };
            root.Controls.Add(lblTips);

            Controls.Add(root);

            lblBase = new Label();
            Recalc();
        }

        void Recalc()
        {
            lv.Items.Clear();
            int fallAsleep = (int)numBuffer.Value; // 入睡缓冲（分钟）
            const int cycle = 90;                  // 一个睡眠周期（分钟）
            string modeText = rbNow.Checked
                ? "模式①：现在入睡（" + DateTime.Now.ToString("HH:mm") + "），含 " + fallAsleep + " 分钟入睡缓冲"
                : "模式②：起床时间 " + dtpWake.Value.ToString("HH:mm") + "，反推入睡时间";
            var head = new ListViewItem(modeText);
            head.ForeColor = Color.DarkSlateBlue;
            lv.Items.Add(head);

            if (rbNow.Checked)
            {
                DateTime baseTime = DateTime.Now.AddMinutes(fallAsleep);
                lv.Columns[3].Text = "建议起床时间";
                for (int k = 6; k >= 4; k--)
                    AddRow(k + " 个周期", k, baseTime.AddMinutes(cycle * k), true);
            }
            else
            {
                DateTime wake = dtpWake.Value;
                DateTime baseTime = wake.AddMinutes(-fallAsleep);
                lv.Columns[3].Text = "建议入睡时间";
                for (int k = 6; k >= 4; k--)
                    AddRow(k + " 个周期", k, baseTime.AddMinutes(-cycle * k), false);
            }
        }

        void AddRow(string gear, int cycles, DateTime t, bool isWake)
        {
            var row = new ListViewItem(gear);
            row.SubItems.Add(cycles + " × 90分钟");
            row.SubItems.Add(string.Format("{0:F1} 小时", cycles * 1.5));
            row.SubItems.Add(isWake
                ? t.ToString("HH:mm") + (t.Date > DateTime.Now.Date ? "（次日）" : "")
                : t.ToString("HH:mm") + (t.Date < DateTime.Now.Date || (t.Date == DateTime.Now.Date && t < DateTime.Now) ? "（今晚）" : ""));
            if (cycles == 5) row.BackColor = Color.FromArgb(235, 248, 235); // 推荐 7.5 小时档
            lv.Items.Add(row);
        }
    }
}
