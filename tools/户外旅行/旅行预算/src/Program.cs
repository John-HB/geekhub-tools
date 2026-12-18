using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 旅行预算：天数人数 + 每日分项 → 总预算/人均/占比，经济舒适双档
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private NumericUpDown numDays, numPeople, numBig;
    private NumericUpDown numHotel, numMeal, numTrans, numTicket, numShop;
    private ListView lv;
    private Label lblSummary;

    private static readonly string[] ItemNames = { "住宿", "餐饮", "交通", "门票", "购物" };

    private NumericUpDown[] ItemInputs()
    {
        return new[] { numHotel, numMeal, numTrans, numTicket, numShop };
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "旅行预算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(700, 620);
        Size = new Size(720, 640);

        var gbBase = new GroupBox { Text = "基础信息", Location = new Point(15, 12), Size = new Size(655, 50) };
        var l1 = new Label { Text = "天数：", AutoSize = true, Location = new Point(16, 20) };
        numDays = new NumericUpDown { Location = new Point(60, 16), Width = 60, Minimum = 1, Maximum = 365, Value = 5 };
        var l2 = new Label { Text = "人数：", AutoSize = true, Location = new Point(150, 20) };
        numPeople = new NumericUpDown { Location = new Point(194, 16), Width = 60, Minimum = 1, Maximum = 50, Value = 2 };
        var lBig = new Label { Text = "大交通等一次性支出（每人）：", AutoSize = true, Location = new Point(280, 20) };
        numBig = new NumericUpDown { Location = new Point(462, 16), Width = 80, Minimum = 0, Maximum = 1000000, Value = 1000 };
        gbBase.Controls.AddRange(new Control[] { l1, numDays, l2, numPeople, lBig, numBig });

        var gbDay = new GroupBox { Text = "每人每日预算（元）", Location = new Point(15, 70), Size = new Size(655, 88) };
        int x = 16;
        var names = new[] { "住宿", "餐饮", "交通", "门票", "购物" };
        var defaults = new[] { 300, 150, 100, 100, 50 };
        var inputs = new NumericUpDown[5];
        for (int i = 0; i < 5; i++)
        {
            var l = new Label { Text = names[i] + "：", AutoSize = true, Location = new Point(x, 38) };
            inputs[i] = new NumericUpDown { Location = new Point(x + 40, 34), Width = 70, Minimum = 0, Maximum = 100000, Value = defaults[i] };
            gbDay.Controls.Add(l);
            gbDay.Controls.Add(inputs[i]);
            x += 125;
        }
        numHotel = inputs[0]; numMeal = inputs[1]; numTrans = inputs[2]; numTicket = inputs[3]; numShop = inputs[4];

        var btnCalc = new Button { Text = "计算预算", Location = new Point(15, 166), Size = new Size(140, 36), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        btnCalc.Click += (s, e) => Calc();
        lblSummary = new Label { Text = "", AutoSize = true, Location = new Point(170, 176), ForeColor = Color.RoyalBlue, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };

        lv = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lv.SetBounds(15, 212, ClientSize.Width - 30, ClientSize.Height - 212 - 16);
        lv.Columns.Add("项目", 110);
        lv.Columns.Add("每日标准", 110);
        lv.Columns.Add("每日经济(×0.8)", 120);
        lv.Columns.Add("每日舒适(×1.5)", 120);
        lv.Columns.Add("占总预算比", 110);

        var lblTip = new Label
        {
            Text = "提示：金额为每人每日预算；经济档 ×0.8、舒适档 ×1.5 为参考系数，旺季请自行上浮。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        lblTip.Location = new Point(15, ClientSize.Height - 14);

        var btnCopySum = new Button { Text = "复制汇总", Location = new Point(15, 166), Size = new Size(80, 36) };
        btnCopySum.Click += (s, e) =>
        {
            if (lblSummary.Text.Length == 0) return;
            try { Clipboard.SetText(lblSummary.Text); lblSummary.Text += "　✔已复制"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };
        Controls.AddRange(new Control[] { gbBase, gbDay, btnCalc, btnCopySum, lblSummary, lv, lblTip });
    }

    private void Calc()
    {
        lv.Items.Clear();
        int days = (int)numDays.Value;
        int people = (int)numPeople.Value;
        var inputs = ItemInputs();
        double totalStd = 0;

        for (int i = 0; i < 5; i++)
        {
            double d = (double)inputs[i].Value;
            totalStd += d;
            var item = new ListViewItem(ItemNames[i]);
            item.SubItems.Add("¥" + d.ToString("0.##"));
            item.SubItems.Add("¥" + (d * 0.8).ToString("0.##"));
            item.SubItems.Add("¥" + (d * 1.5).ToString("0.##"));
            lv.Items.Add(item);
        }

        double big = (double)numBig.Value;
        double dailyAll = totalStd * days * people;         // 每日分项全程全员
        double totalAll = dailyAll + big * people;          // 加上大交通等一次性支出
        string[] rows =
        {
            "每人每日合计", "全程每人合计（含大交通）", "全员总预算", "人均总预算"
        };
        var std = new[] { totalStd, totalStd * days + big, totalAll, people > 0 ? totalAll / people : 0 };
        for (int i = 0; i < rows.Length; i++)
        {
            var item = new ListViewItem(rows[i]) { ForeColor = Color.DarkSlateBlue };
            item.SubItems.Add(i < 3 ? "¥" + std[i].ToString("0.##") : "—");
            item.SubItems.Add("¥" + (std[i] * 0.8).ToString("0.##"));
            item.SubItems.Add("¥" + (std[i] * 1.5).ToString("0.##"));
            item.SubItems.Add("—");
            lv.Items.Add(item);
        }

        // 分项占比（含大交通，按标准档全程总预算）
        for (int i = 0; i < 5; i++)
        {
            double d = (double)inputs[i].Value * days * people;
            lv.Items[i].SubItems[4].Text = totalAll > 0 ? (d * 100.0 / totalAll).ToString("0.0") + "%" : "—";
        }
        var bigItem = new ListViewItem("大交通等一次性") { ForeColor = Color.DarkSlateBlue };
        bigItem.SubItems.Add("—");
        bigItem.SubItems.Add("—");
        bigItem.SubItems.Add("—");
        bigItem.SubItems.Add(totalAll > 0 ? (big * people * 100.0 / totalAll).ToString("0.0") + "%" : "—");
        lv.Items.Insert(0, bigItem);

        lblSummary.Text = string.Format(CultureInfo.InvariantCulture,
            "{0} 天 {1} 人 ｜ 总预算 ¥{2:0}（经济 ¥{3:0} / 舒适 ¥{4:0}），人均 ¥{5:0}",
            days, people, totalAll, totalAll * 0.8, totalAll * 1.5, people > 0 ? totalAll / people : 0);
    }
}
