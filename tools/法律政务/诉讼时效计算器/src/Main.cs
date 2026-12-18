using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("发生错误：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("发生未处理异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    DateTimePicker dtpStart;
    ComboBox cmbType;
    NumericUpDown numGrace;
    Label lblResult, lblRemain, lblTip;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "诉讼时效计算器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(560, 440);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var lbl1 = new Label { Text = "起算日期：", Left = 24, Top = 28, Width = 90 };
        dtpStart = new DateTimePicker { Left = 120, Top = 24, Width = 160, Format = DateTimePickerFormat.Short };
        dtpStart.Value = DateTime.Today;

        var lbl2 = new Label { Text = "时效类型：", Left = 24, Top = 66, Width = 90 };
        cmbType = new ComboBox { Left = 120, Top = 62, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbType.Items.AddRange(new object[] { "普通诉讼时效（3年）", "短期诉讼时效（1年）", "最长诉讼时效（20年）" });
        cmbType.SelectedIndex = 0;

        var btnCalc = new Button { Text = "计算", Left = 120, Top = 104, Width = 100, Height = 30 };
        var btnCopy = new Button { Text = "复制结果", Left = 240, Top = 104, Width = 100, Height = 30 };
        var lblGrace = new Label { Left = 360, Top = 66, Width = 110, AutoSize = true, Text = "宽限天数(可选)：" };
        numGrace = new NumericUpDown { Left = 470, Top = 62, Width = 60, Minimum = 0, Maximum = 3650, Value = 0 };
        numGrace.ValueChanged += (s, e) => Calc();
        btnCopy.Click += (s, e) =>
        {
            if (lblResult.Text.Length > 0)
                try { Clipboard.SetText(lblResult.Text + "\r\n" + lblRemain.Text); } catch { }
        };

        lblResult = new Label { Left = 24, Top = 160, Width = 500, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkBlue };
        lblRemain = new Label { Left = 24, Top = 196, Width = 500, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        lblTip = new Label { Left = 24, Top = 236, Width = 504, Height = 110, ForeColor = Color.DimGray };
        var lblRef = new Label { Left = 24, Top = 330, Width = 504, Height = 46, ForeColor = Color.DimGray, Font = new Font("Microsoft YaHei UI", 8F), Text = "常见适用参考：借款合同、买卖合同等适用普通3年时效；身体受到伤害要求赔偿、出售质量不合格商品未声明等适用短期1年时效；自权利受损超过20年的，法院不予保护，但可申请延长。\r\n中断示例：发出催款函、对方承诺还款、提交起诉状或仲裁申请，均可导致诉讼时效中断并重新计算；建议保留催告与签收凭证作为中断证据。" };

        btnCalc.Click += (s, e) => Calc();
        dtpStart.ValueChanged += (s, e) => Calc();
        cmbType.SelectedIndexChanged += (s, e) => Calc();

        Controls.AddRange(new Control[] { lbl1, dtpStart, lbl2, cmbType, lblGrace, numGrace, btnCalc, btnCopy, lblResult, lblRemain, lblTip, lblRef });

        Load += (s, e) => LoadLast();
        Calc();
    }

    void LoadLast()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "诉讼时效计算器");
            string file = Path.Combine(dir, "last.txt");
            if (File.Exists(file))
            {
                DateTime d;
                if (DateTime.TryParse(File.ReadAllLines(file)[0], out d)) { dtpStart.Value = d; }
                int t;
                if (int.TryParse(File.ReadAllLines(file)[1], out t) && t >= 0 && t < cmbType.Items.Count) cmbType.SelectedIndex = t;
            }
        }
        catch { /* 忽略读取失败 */ }
        SaveLast();
    }

    void SaveLast()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "诉讼时效计算器");
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, "last.txt"), new string[] { dtpStart.Value.ToString("yyyy-MM-dd"), cmbType.SelectedIndex.ToString() });
        }
        catch { /* 忽略写入失败 */ }
    }

    void Calc()
    {
        SaveLast();
        int years = cmbType.SelectedIndex == 1 ? 1 : cmbType.SelectedIndex == 2 ? 20 : 3;
        DateTime start = dtpStart.Value.Date;
        // 宽限天数：如给予对方的履行宽限期，从宽限期届满后起算
        start = start.AddDays((int)numGrace.Value);
        // 期间届满日：起算日对应日的前一天（按民法典按年计算的期间，到期月的对应日为届满日）
        DateTime end = start.AddYears(years).AddDays(-1);
        int remain = (int)(end - DateTime.Today).TotalDays;
        lblResult.Text = "届满日期：" + end.ToString("yyyy年MM月dd日");
        if (remain >= 0)
        {
            lblRemain.Text = string.Format("剩余 {0} 天（约 {1} 个月）", remain, remain / 30);
            lblRemain.ForeColor = remain <= 30 ? Color.Red : Color.Green;
        }
        else
        {
            lblRemain.Text = string.Format("已超过 {0} 天", -remain);
            lblRemain.ForeColor = Color.Red;
        }
        lblTip.Text = "注意事项：\r\n① 诉讼时效自权利人知道或应当知道权利受损及义务人之日起算。\r\n② 存在中断情形（催告、义务人同意履行、提起诉讼/仲裁）的，中断后重新起算，本工具未计入。\r\n③ 不可抗力、无民事行为能力人无代理人等中止情形，自原因消除之日起满六个月届满。\r\n④ 未成年人遭受性侵害的赔偿请求权，自年满十八周岁之日起算。\r\n结果仅供参考，具体以法律规定为准。";
    }
}
