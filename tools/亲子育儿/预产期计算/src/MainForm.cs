using System;
using System.Drawing;
using System.Windows.Forms;

namespace DueDate
{
    public class MainForm : Form
    {
        DateTimePicker dtpLmp;
        TextBox txtCycle;
        Label lblMsg, lblEdd, lblRemain, lblWeek, lblStage, lblTip;
        ListView lvMile;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "预产期计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(620, 700);
            MinimumSize = new Size(600, 660);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "末次月经第一天：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            dtpLmp = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130 };
            dtpLmp.Value = DateTime.Today.AddDays(-30);
            p1.Controls.Add(dtpLmp);
            p1.Controls.Add(new Label { Text = "月经周期(天)：", AutoSize = true, Margin = new Padding(14, 6, 0, 0) });
            txtCycle = new TextBox { Text = "28", Width = 60 };
            p1.Controls.Add(txtCycle);
            p1.Controls.Add(new Label { Text = "（默认 28，范围 21-45）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p1);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            var pnRes = new Panel { Width = 560, Height = 190, Margin = new Padding(0, 8, 0, 0) };
            lblEdd = R(0, 15F, Color.DarkGreen);
            lblRemain = R(36, 10.5F, Color.Black);
            lblWeek = R(62, 12F, Color.DarkSlateBlue);
            lblStage = R(94, 10F, Color.Black);
            lblTip = R(120, 9F, Color.Gray);
            lblTip.Width = 550; lblTip.Height = 64;
            pnRes.Controls.AddRange(new Control[] { lblTip, lblStage, lblWeek, lblRemain, lblEdd });
            root.Controls.Add(pnRes);

            root.Controls.Add(new Label { Text = "关键节点推算：", AutoSize = true, Margin = new Padding(0, 10, 0, 2) });
            lvMile = new ListView { Width = 560, Height = 212, View = View.Details, FullRowSelect = true };
            lvMile.Columns.Add("孕周", 110);
            lvMile.Columns.Add("项目", 290);
            lvMile.Columns.Add("推算日期", 140);
            root.Controls.Add(lvMile);

            root.Controls.Add(new Label
            {
                Text = "算法：280 天法（Naegele），预产期 = 末次月经 + 280 天 +（周期-28）天；孕周自末次月经第一天起算。\r\n结果仅供参考，请以医院超声核对后的孕周与预产期为准。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            dtpLmp.ValueChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtCycle.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        ListViewItem Mk(string wk, string item, DateTime d)
        {
            var it = new ListViewItem(wk);
            it.SubItems.Add(item);
            it.SubItems.Add(d.ToString("yyyy-MM-dd"));
            return it;
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblEdd.Text = ""; lblRemain.Text = ""; lblWeek.Text = ""; lblStage.Text = ""; lblTip.Text = "";
            lvMile.BeginUpdate();
            lvMile.Items.Clear();

            int cyc;
            if (!int.TryParse(txtCycle.Text.Trim(), out cyc) || cyc < 21 || cyc > 45)
            {
                lblMsg.Text = "月经周期请输入 21-45 之间的整数";
                lvMile.EndUpdate();
                return;
            }
            DateTime lmp = dtpLmp.Value.Date;
            if (lmp > DateTime.Today)
            {
                lblMsg.Text = "末次月经日期不能晚于今天";
                lvMile.EndUpdate();
                return;
            }

            int adj = cyc - 28;
            DateTime edd = lmp.AddDays(280 + adj);
            int days = (int)(DateTime.Today - lmp).TotalDays;
            if (days < 0) days = 0;

            lblEdd.Text = "预产期：" + edd.ToString("yyyy年M月d日") + (adj == 0 ? "" : "（周期 " + cyc + " 天，已" + (adj > 0 ? "+" : "") + adj + " 天修正）");
            int remain = 280 + adj - days;
            lblRemain.Text = days > 280 + adj
                ? "已超过推算预产期 " + (-remain) + " 天，请尽快就医确认"
                : "距预产期还有 " + remain + " 天（约 " + Math.Round(remain / 7.0, 1) + " 周）";

            int wk = days / 7, dy = days % 7;
            lblWeek.Text = days == 0
                ? "当前：孕 0 周（刚从末次月经起算）"
                : string.Format("当前孕周：孕 {0} 周 + {1} 天（已孕 {2} 天）", wk, dy, days);

            string stage, tip;
            if (days < 91)
            {
                stage = "阶段：孕早期（第 1-12 周）｜胚胎器官形成关键期";
                tip = "提示：每天补充叶酸 0.4mg；慎用药物、远离烟酒；6-8 周 B 超确认胎心并建档；腹痛出血及时就医。";
            }
            else if (days < 196)
            {
                stage = "阶段：孕中期（第 13-27 周）｜胎儿快速发育，相对稳定";
                tip = "提示：注意补钙补铁；15-20 周唐氏筛查，20-24 周系统超声（大排畸），24-28 周糖耐量检查；开始感知并数胎动。";
            }
            else
            {
                stage = "阶段：孕晚期（第 28 周起）｜冲刺与待产准备";
                tip = "提示：28 周后每 2 周产检、36 周后每周产检；坚持数胎动；备好待产包；规律宫缩/破水/见红及时住院。";
            }
            lblStage.Text = stage;
            lblTip.Text = tip;

            lvMile.Items.Add(Mk("6-8周", "首次 B 超（确认胎心、宫内孕）并建档", lmp.AddDays(42)));
            lvMile.Items.Add(Mk("11-13⁺⁶周", "NT 检查 / 早期唐氏筛查", lmp.AddDays(77)));
            lvMile.Items.Add(Mk("15-20周", "中期唐氏筛查 / 无创 DNA", lmp.AddDays(105)));
            lvMile.Items.Add(Mk("20-24周", "系统超声（大排畸）", lmp.AddDays(140)));
            lvMile.Items.Add(Mk("24-28周", "妊娠期糖尿病筛查（OGTT 糖耐）", lmp.AddDays(168)));
            lvMile.Items.Add(Mk("28周起", "转入围产保健：每 2 周产检、数胎动", lmp.AddDays(196)));
            lvMile.Items.Add(Mk("36周起", "每周产检、评估分娩方式", lmp.AddDays(252)));
            lvMile.Items.Add(Mk("37-42周", "足月待产（预产期 " + edd.ToString("yyyy-MM-dd") + "）", lmp.AddDays(259)));
            lvMile.EndUpdate();
        }
    }
}
