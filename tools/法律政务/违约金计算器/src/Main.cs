using System;
using System.Drawing;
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
    RadioButton rbRatio, rbDaily;
    TextBox txtAmount, txtRatio;
    TextBox txtDailyAmount, txtDays, txtDailyRate;
    DateTimePicker dtpStart, dtpEnd;
    Label lblResult, lblErr;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "违约金计算器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(560, 440);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        rbRatio = new RadioButton { Left = 24, Top = 20, Width = 300, Text = "模式一：合同金额 × 约定比例（%）", Checked = true };
        var la = new Label { Text = "合同金额(元)：", Left = 44, Top = 52, Width = 110 };
        txtAmount = new TextBox { Left = 160, Top = 48, Width = 150, Text = "100000" };
        var lb = new Label { Text = "约定比例(%)：", Left = 44, Top = 84, Width = 110 };
        txtRatio = new TextBox { Left = 160, Top = 80, Width = 150, Text = "10" };

        rbDaily = new RadioButton { Left = 24, Top = 120, Width = 400, Text = "模式二：每日万分之X × 逾期天数" };
        var lc = new Label { Text = "合同金额(元)：", Left = 44, Top = 152, Width = 110 };
        txtDailyAmount = new TextBox { Left = 160, Top = 148, Width = 150, Text = "100000" };
        var ld = new Label { Text = "日利率(万分之)：", Left = 44, Top = 184, Width = 110 };
        txtDailyRate = new TextBox { Left = 160, Top = 180, Width = 150, Text = "5" };
        var le = new Label { Text = "逾期天数：", Left = 44, Top = 216, Width = 110 };
        txtDays = new TextBox { Left = 160, Top = 212, Width = 150, Text = "30" };
        // 便捷：按起止日期自动计算逾期天数
        var lStart = new Label { Text = "起算日：", Left = 330, Top = 216, Width = 60, AutoSize = true };
        dtpStart = new DateTimePicker { Left = 392, Top = 212, Width = 100, Format = DateTimePickerFormat.Short };
        var lEnd = new Label { Text = "截止日：", Left = 498, Top = 216, Width = 60, AutoSize = true };
        dtpEnd = new DateTimePicker { Left = 560, Top = 212, Width = 100, Format = DateTimePickerFormat.Short };
        var btnSpan = new Button { Text = "按日期算天数", Left = 330, Top = 244, Width = 110, Height = 26, Font = new Font("Microsoft YaHei UI", 8F) };
        btnSpan.Click += (s, e) =>
        {
            int days = (int)(dtpEnd.Value.Date - dtpStart.Value.Date).TotalDays;
            if (days > 0) { txtDays.Text = days.ToString(); lblErr.Text = ""; }
            else lblErr.Text = "截止日必须晚于起算日";
        };

        var btnCalc = new Button { Text = "计算", Left = 44, Top = 254, Width = 100, Height = 30 };
        var btnCopy = new Button { Text = "复制结果", Left = 152, Top = 254, Width = 100, Height = 30 };
        btnCopy.Click += (s, e) =>
        {
            if (lblResult.Text.Length > 0 && lblResult.Tag != null)
                try { Clipboard.SetText(lblResult.Tag.ToString() + "\r\n" + lblResult.Text); } catch { }
        };
        lblErr = new Label { Left = 160, Top = 258, Width = 360, ForeColor = Color.Red };
        lblResult = new Label { Left = 24, Top = 306, Width = 500, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.DarkBlue };

        rbRatio.CheckedChanged += (s, e) => UpdateEnable();
        rbDaily.CheckedChanged += (s, e) => UpdateEnable();
        foreach (var t in new TextBox[] { txtAmount, txtRatio, txtDailyAmount, txtDailyRate, txtDays })
        {
            t.TextChanged += (s, e) => Calc();
        }
        btnCalc.Click += (s, e) => Calc();

        Controls.AddRange(new Control[] { rbRatio, la, txtAmount, lb, txtRatio, rbDaily, lc, txtDailyAmount, ld, txtDailyRate, le, txtDays, lStart, dtpStart, lEnd, dtpEnd, btnSpan, btnCalc, btnCopy, lblErr, lblResult });
        UpdateEnable();
        Calc();
    }

    void UpdateEnable()
    {
        bool ratio = rbRatio.Checked;
        txtAmount.Enabled = txtRatio.Enabled = ratio;
        txtDailyAmount.Enabled = txtDailyRate.Enabled = txtDays.Enabled = !ratio;
        Calc();
    }

    void Calc()
    {
        lblErr.Text = "";
        double amount;
        if (rbRatio.Checked)
        {
            if (!Parse(txtAmount.Text, out amount) || amount <= 0) { lblErr.Text = "请输入有效的合同金额"; return; }
            double r;
            if (!Parse(txtRatio.Text, out r) || r <= 0) { lblErr.Text = "请输入有效的比例"; return; }
            ShowResult(amount, string.Format("模式一：{0:N2} × {1}% = {2:N2} 元", amount, r, amount * r / 100), amount * r / 100);
        }
        else
        {
            if (!Parse(txtDailyAmount.Text, out amount) || amount <= 0) { lblErr.Text = "请输入有效的合同金额"; return; }
            double rate;
            if (!Parse(txtDailyRate.Text, out rate) || rate <= 0) { lblErr.Text = "请输入有效的日利率"; return; }
            double days;
            if (!Parse(txtDays.Text, out days) || days <= 0) { lblErr.Text = "请输入有效的逾期天数"; return; }
            double v = amount * rate / 10000 * days;
            ShowResult(amount, string.Format("模式二：{0:N2} × 万分之{1} × {2} 天 = {3:N2} 元", amount, rate, (int)days, v), v);
        }
    }

    bool Parse(string s, out double v)
    {
        return double.TryParse(s.Trim(), out v);
    }

    void ShowResult(double amount, string desc, double value)
    {
        lblResult.Text = string.Format("违约金：{0:N2} 元", value);
        lblResult.Tag = desc;
        // 违约金过高的司法提示
        double y = value / amount * 100;
        lblErr.Text = y > 30 ? "注意：违约金超过造成损失的30%，一般认为过高，可请求法院适当减少。" : "";
    }
}
