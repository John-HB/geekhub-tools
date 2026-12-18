using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 咖啡冲煮计算：粉量↔水量联动（粉水比），水温研磨建议 + 咖啡因粗估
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
    private NumericUpDown numDose, numWater, numCustom;
    private ComboBox cboRatio, cboRoast;
    private Label lblResult, lblAdvice, lblCaffeine, lblHint;
    private bool linking;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "咖啡冲煮计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 540);
        Size = new Size(660, 560);

        var gb1 = new GroupBox { Text = "粉量与水量（任改一项，另一项联动）", Location = new Point(15, 12), Size = new Size(620, 160) };
        var l1 = new Label { Text = "粉量(克)：", AutoSize = true, Location = new Point(18, 34) };
        numDose = new NumericUpDown { Location = new Point(90, 30), Width = 90, Minimum = 1, Maximum = 200, DecimalPlaces = 1, Value = 15 };
        var l2 = new Label { Text = "粉水比：", AutoSize = true, Location = new Point(210, 34) };
        cboRatio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(275, 30), Width = 100 };
        cboRatio.Items.AddRange(new object[] { "1:15", "1:16", "1:17", "1:18", "自定义" });
        cboRatio.SelectedIndex = 1;
        var l3 = new Label { Text = "自定义比例 1：", AutoSize = true, Location = new Point(395, 34) };
        numCustom = new NumericUpDown { Location = new Point(490, 30), Width = 70, Minimum = 8, Maximum = 30, Value = 16, Enabled = false };
        var l4 = new Label { Text = "水量(ml)：", AutoSize = true, Location = new Point(18, 74) };
        numWater = new NumericUpDown { Location = new Point(90, 70), Width = 90, Minimum = 10, Maximum = 3000, DecimalPlaces = 0, Value = 240 };

        // 常见器具预设
        var lblPreset = new Label { Text = "器具预设：", AutoSize = true, Location = new Point(210, 74) };
        var flow = new FlowLayoutPanel { Location = new Point(280, 70), Size = new Size(280, 30), Anchor = AnchorStyles.Left };
        var presets = new[] { "手冲|15|1", "法压|18|0", "冷萃|20|3" };
        foreach (var p in presets)
        {
            var parts = p.Split('|');
            var b = new Button { Text = parts[0], Width = 66, Height = 26, Tag = parts };
            b.Click += (s, e) =>
            {
                var a = (string[])((Button)s).Tag;
                numDose.Value = decimal.Parse(a[1], CultureInfo.InvariantCulture);
                cboRatio.SelectedIndex = int.Parse(a[2], CultureInfo.InvariantCulture);
                cboRoast.SelectedIndex = 1;
            };
            flow.Controls.Add(b);
        }
        lblResult = new Label { Text = "", AutoSize = true, Location = new Point(18, 112), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };

        numDose.ValueChanged += (s, e) => Link(0);
        numWater.ValueChanged += (s, e) => Link(1);
        numCustom.ValueChanged += (s, e) => { if (cboRatio.SelectedIndex == 4) Link(2); };
        cboRatio.SelectedIndexChanged += (s, e) =>
        {
            numCustom.Enabled = cboRatio.SelectedIndex == 4;
            if (cboRatio.SelectedIndex != 4) Link(2);
        };
        gb1.Controls.AddRange(new Control[] { l1, numDose, l2, cboRatio, l3, numCustom, l4, numWater, lblPreset, flow, lblResult });

        var gb2 = new GroupBox { Text = "按烘焙度的冲煮建议", Location = new Point(15, 180), Size = new Size(620, 60) };
        var l5 = new Label { Text = "烘焙度：", AutoSize = true, Location = new Point(18, 26) };
        cboRoast = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(82, 22), Width = 100 };
        cboRoast.Items.AddRange(new object[] { "浅烘", "中烘", "中深烘", "深烘" });
        cboRoast.SelectedIndex = 1;
        cboRoast.SelectedIndexChanged += (s, e) => Advice();
        gb2.Controls.AddRange(new Control[] { l5, cboRoast });

        lblAdvice = new Label { Text = "", AutoSize = false, Location = new Point(20, 250), Size = new Size(610, 66), ForeColor = Color.DarkSlateBlue };
        lblCaffeine = new Label { Text = "", AutoSize = true, Location = new Point(20, 322), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(20, 352) };

        var lblNote = new Label
        {
            Text = "粉水比 = 水量 ÷ 粉量；注水量即成品液重，粉碗与滤杯容量不足时请按比例缩小。\r\n咖啡因按每克粉约 10mg 粗估，实际因豆种（罗布斯塔更高）与萃取率而异。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(20, 380),
            Size = new Size(600, 50)
        };

        Controls.AddRange(new Control[] { gb1, gb2, lblAdvice, lblCaffeine, lblHint, lblNote });
        Advice();
    }

    private double Ratio()
    {
        if (cboRatio.SelectedIndex == 4) return (double)numCustom.Value;
        return 15 + cboRatio.SelectedIndex;
    }

    // dir: 0=改粉量联动水量, 1=改水量联动粉量, 2=改比例联动水量
    private void Link(int dir)
    {
        if (linking) return;
        linking = true;
        double r = Ratio();
        if (dir == 0)
        {
            double w = Math.Round((double)numDose.Value * r);
            if (w >= (double)numWater.Minimum && w <= (double)numWater.Maximum) numWater.Value = (decimal)w;
            lblHint.Text = "";
        }
        else if (dir == 1)
        {
            double d = Math.Round((double)numWater.Value / r, 1);
            if (d >= (double)numDose.Minimum && d <= (double)numDose.Maximum) numDose.Value = (decimal)d;
            lblHint.Text = "";
        }
        else
        {
            double w = Math.Round((double)numDose.Value * r);
            if (w >= (double)numWater.Minimum && w <= (double)numWater.Maximum) numWater.Value = (decimal)w;
        }
        double dose = (double)numDose.Value, water = (double)numWater.Value;
        lblResult.Text = string.Format(CultureInfo.InvariantCulture,
            "{0:0.#} 克粉 × 1:{1:0.#} = {2:0} ml 水（成品约 {3:0} ml 液）", dose, r, water, water - dose * 2);
        double caf = dose * 10;
        lblCaffeine.Text = "咖啡因粗估：约 " + caf.ToString("0") + " mg（按 10mg/克粉，实际因豆种与萃取率而异）";
        linking = false;
    }

    private void Advice()
    {
        string s;
        switch (cboRoast.SelectedIndex)
        {
            case 0: s = "浅烘：水温 92~94°C，研磨度中细（比白砂糖略细），酸质明亮，注水轻柔分段，总时间可稍长；"; break;
            case 1: s = "中烘：水温 90~92°C，研磨度中等（白砂糖颗粒感），风味均衡，常规三段注水即可；"; break;
            case 2: s = "中深烘：水温 88~90°C，研磨度中粗，甜感与醇厚度优先，避免过度搅拌；"; break;
            default: s = "深烘：水温 86~88°C，研磨度较粗，深烘易萃出苦味，水温宁低勿高；"; break;
        }
        lblAdvice.Text = s + "\r\n建议粉水比：浅烘 1:15~1:16、中烘 1:16~1:17、深烘 1:17~1:18，可按口味微调。";
        Link(2);
    }
}
