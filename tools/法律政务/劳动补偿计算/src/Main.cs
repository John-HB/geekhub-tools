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
    DateTimePicker dtpIn, dtpOut;
    TextBox txtSalary, txtAvgSalary;
    CheckBox chkCap;
    TextBox txtResult;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "劳动补偿计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(620, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "入职日期：", Left = 24, Top = 28, Width = 90 };
        dtpIn = new DateTimePicker { Left = 120, Top = 24, Width = 150, Format = DateTimePickerFormat.Short };
        var l2 = new Label { Text = "离职日期：", Left = 300, Top = 28, Width = 90 };
        dtpOut = new DateTimePicker { Left = 395, Top = 24, Width = 150, Format = DateTimePickerFormat.Short };
        dtpOut.Value = DateTime.Today;

        var l3 = new Label { Text = "离职前12个月平均月薪(元)：", Left = 24, Top = 66, Width = 210 };
        txtSalary = new TextBox { Left = 240, Top = 62, Width = 140, Text = "10000" };

        chkCap = new CheckBox { Left = 24, Top = 98, Width = 320, Text = "月薪超过当地社平工资3倍，按3倍封顶" };
        var l4 = new Label { Text = "当地上年度职工月平均工资(元)：", Left = 350, Top = 99, Width = 220 };
        txtAvgSalary = new TextBox { Left = 460, Top = 96, Width = 110, Text = "8000", Enabled = false };
        chkCap.CheckedChanged += (s, e) => txtAvgSalary.Enabled = chkCap.Checked;

        var btnCalc = new Button { Text = "计算", Left = 120, Top = 134, Width = 100, Height = 30 };
        var btnCopy = new Button { Text = "复制结果", Left = 240, Top = 134, Width = 100, Height = 30 };
        btnCopy.Click += (s, e) => { if (txtResult.Text.Length > 0) try { Clipboard.SetText(txtResult.Text); } catch { } };
        txtResult = new TextBox { Left = 24, Top = 178, Width = 550, Height = 260, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, BackColor = Color.White };

        Controls.AddRange(new Control[] { l1, dtpIn, l2, dtpOut, l3, txtSalary, chkCap, l4, txtAvgSalary, btnCalc, btnCopy, txtResult });

        btnCalc.Click += (s, e) => Calc();
        Calc();
    }

    void Calc()
    {
        double salary;
        if (!double.TryParse(txtSalary.Text.Trim(), out salary) || salary <= 0)
        {
            txtResult.Text = "请输入有效的平均月薪（大于0的数字）。";
            return;
        }
        if (dtpOut.Value.Date <= dtpIn.Value.Date)
        {
            txtResult.Text = "离职日期必须晚于入职日期。";
            return;
        }
        // 计算工作年限：满一年为一年，剩余部分按月折算
        DateTime start = dtpIn.Value.Date, end = dtpOut.Value.Date;
        int years = end.Year - start.Year, months = end.Month - start.Year * 0 - start.Month, days = end.Day - start.Day;
        int totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);
        if (end.Day < start.Day) totalMonths--; // 未满整月减一

        double n; // 补偿月数
        if (totalMonths >= 12) n = totalMonths / 12;
        else if (totalMonths >= 6) n = 1;
        else n = 0.5;
        // 满6个月以上不满1年按1年；不满6个月按半个月工资——注意法定为"六个月以上不满一年的，按一年计算"即1个月；不满六个月的按半个月
        if (totalMonths < 6) n = 0.5;

        double baseSalary = salary;
        string capNote = "";
        if (chkCap.Checked)
        {
            double avg;
            if (!double.TryParse(txtAvgSalary.Text.Trim(), out avg) || avg <= 0)
            {
                txtResult.Text = "请输入有效的社平工资。";
                return;
            }
            double cap = avg * 3;
            if (salary > cap)
            {
                baseSalary = cap;
                capNote = string.Format("\r\n※ 月薪 {0:N2} 元超过社平工资3倍（{1:N2} 元），按 3 倍封顶计算，且补偿年限最高不超过12年。", salary, cap);
                if (n > 12) n = 12;
            }
        }

        double nAmount = n * baseSalary;
        double n1Amount = (n + 1) * baseSalary;
        double n2Amount = 2 * n * baseSalary;

        int yy = totalMonths / 12, mm = totalMonths % 12;
        string note = "N（经济补偿）按劳动者在本单位工作的年限计算：每满一年支付一个月工资；六个月以上不满一年的，按一年计算，支付一个月工资；不满六个月的，支付半个月工资。\r\n月工资是指劳动者在劳动合同解除或终止前十二个月的平均工资，包含计时/计件工资、奖金、津贴和补贴等货币性收入。\r\n劳动者月工资高于当地上年度职工月平均工资三倍的，按三倍支付，且补偿年限最高不超过十二年。\r\n\r\n2N 与 N+1 的关系：违法解除支付 2N 后无需再支付代通知金；协商一致解除且单位提出的按 N 支付。";
        txtResult.Text =
            string.Format("工作年限：{0} 年 {1} 个月（共 {2} 个月）\r\n", yy, mm, totalMonths) +
            string.Format("计算基数：{0:N2} 元/月{1}\r\n\r\n", baseSalary, capNote) +
            string.Format("N  （经济补偿，每满1年1个月）：{0} 个月 × {1:N2} = {2:N2} 元\r\n", n, baseSalary, nAmount) +
            string.Format("N+1（含1个月代通知金）      ：{0} 个月 × {1:N2} = {2:N2} 元\r\n", n + 1, baseSalary, n1Amount) +
            string.Format("2N （违法解除赔偿金）        ：{0} 个月 × {1:N2} = {2:N2} 元\r\n", 2 * n, baseSalary, n2Amount) +
            "\r\n说明：N+1 仅适用于《劳动合同法》第40条规定的无过失性辞退且未提前30日书面通知的情形；" +
            "2N 适用于违法解除劳动合同的赔偿金（不再另付代通知金）。\r\n\r\n" +
            note + "\r\n" +
            "结果仅供参考，具体以法律规定为准。";
    }
}
