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
    ComboBox cmbLevel;
    TextBox txtSalary, txtAvg;
    TextBox txtResult;

    // 一次性伤残补助金月数表（1-10级：27/25/23/21/18/16/13/11/9/7）
    static readonly int[] Months = new int[] { 27, 25, 23, 21, 18, 16, 13, 11, 9, 7 };
    // 1-4级伤残津贴比例
    static readonly double[] AllowanceRate = new double[] { 0.90, 0.85, 0.80, 0.75 };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "工伤赔偿估算";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(640, 560);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "伤残等级：", Left = 24, Top = 30, Width = 130 };
        cmbLevel = new ComboBox { Left = 160, Top = 26, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
        for (int i = 1; i <= 10; i++) cmbLevel.Items.Add(i + " 级");
        cmbLevel.SelectedIndex = 9;

        var l2 = new Label { Text = "本人月工资(元)：", Left = 24, Top = 68, Width = 130 };
        txtSalary = new TextBox { Left = 160, Top = 64, Width = 160, Text = "6000" };
        var l3 = new Label { Text = "当地社平月工资(元)：", Left = 24, Top = 106, Width = 130 };
        txtAvg = new TextBox { Left = 160, Top = 102, Width = 160, Text = "8000" };

        var btnCalc = new Button { Text = "估算", Left = 360, Top = 62, Width = 100, Height = 30 };

        txtResult = new TextBox { Left = 24, Top = 146, Width = 580, Height = 370, Multiline = true, ReadOnly = true, BackColor = Color.White, ScrollBars = ScrollBars.Vertical, Font = new Font("Microsoft YaHei UI", 9F) };

        foreach (var t in new TextBox[] { txtSalary, txtAvg }) t.TextChanged += (s, e) => Calc();
        cmbLevel.SelectedIndexChanged += (s, e) => Calc();
        btnCalc.Click += (s, e) => Calc();

        Controls.AddRange(new Control[] { l1, cmbLevel, l2, txtSalary, l3, txtAvg, btnCalc, txtResult });
        Calc();
    }

    void Calc()
    {
        double salary, avg;
        if (!double.TryParse(txtSalary.Text.Trim(), out salary) || salary <= 0) { txtResult.Text = "请输入有效的本人月工资。"; return; }
        if (!double.TryParse(txtAvg.Text.Trim(), out avg) || avg <= 0) { txtResult.Text = "请输入有效的社平工资。"; return; }
        int level = cmbLevel.SelectedIndex + 1; // 1-10
        // 本人工资按社平工资60%-300%封顶托底
        double baseSalary = salary;
        string adjNote = "";
        if (baseSalary < avg * 0.6) { baseSalary = avg * 0.6; adjNote = "※ 本人工资低于社平工资60%，按60%计算基数。"; }
        if (baseSalary > avg * 3) { baseSalary = avg * 3; adjNote = "※ 本人工资超过社平工资300%，按300%封顶计算基数。"; }

        double grant = baseSalary * Months[level - 1];
        string s = "【一次性伤残补助金】\r\n";
        s += string.Format("{0} 级：{1} 个月 × {2:N2} 元 = {3:N2} 元\r\n{4}\r\n\r\n", level, Months[level - 1], baseSalary, grant, adjNote);

        if (level <= 4)
        {
            // 1-4级：保留劳动关系退出岗位，按月发伤残津贴
            double allowance = baseSalary * AllowanceRate[level - 1];
            s += "【伤残津贴（按月发放，1-4级）】\r\n";
            s += string.Format("{0} 级：{1:P0} × {2:N2} 元 = {3:N2} 元/月\r\n", level, AllowanceRate[level - 1], baseSalary, allowance);
            s += "（达到退休年龄并办理退休手续后停发伤残津贴，改发基本养老金）\r\n\r\n";
        }
        else
        {
            // 5-10级：解除劳动关系时的一次性工伤医疗补助金+一次性伤残就业补助金（各省标准不同）
            s += "【一次性工伤医疗补助金 / 一次性伤残就业补助金】\r\n";
            s += "由各省、自治区、直辖市规定具体标准，通常与社平工资和剩余月数挂钩。\r\n";
            // 提供粗略参考：医疗补助金 5-10级分别 18/14/12/10/8/6 个月社平；就业补助金 18/14/12/10/8/6 个月本人工资（以多数省份常见区间示意）
            int[] medM = { 0, 0, 0, 0, 18, 14, 12, 10, 8, 6 };
            int[] empM = { 0, 0, 0, 0, 36, 30, 20, 14, 8, 4 };
            double med = avg * medM[level - 1];
            double emp = baseSalary * empM[level - 1];
            s += string.Format("粗略示意（5-10级）：医疗补助金约 {0} 个月社平 ≈ {1:N2} 元；就业补助金约 {2} 个月工资 ≈ {3:N2} 元。\r\n（仅为区间示意，请以当地工伤保险实施办法为准）\r\n\r\n",
                medM[level - 1], med, empM[level - 1], emp);
        }

        s += "【其他常见项目（需据实主张）】\r\n";
        s += "· 医疗费：按工伤保险诊疗项目目录等实报实销。\r\n";
        s += "· 停工留薪期工资：原工资福利待遇不变，由单位按月支付。\r\n";
        s += "· 住院伙食补助费、异地就医交通食宿费：按当地标准。\r\n";
        s += "· 生活护理费（需护理依赖鉴定）：完全/大部分/部分不能自理分别为社平工资的 50%/40%/30%。\r\n";
        s += "· 辅助器具费：经确认按国家标准从工伤保险基金支付。\r\n\r\n";
        s += "说明：以上金额为按《工伤保险条例》主要项目的估算，未含各地差异项与浮动系数。\r\n";
        s += "结果仅供参考，具体以法律规定为准。";
        txtResult.Text = s;
    }
}
