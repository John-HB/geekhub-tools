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
    TextBox txtSalary;
    TextBox txtBaseMin, txtBaseMax;
    // 比例输入（%）：[险种][单位/个人]
    NumericUpDown[,] pct = new NumericUpDown[6, 2];
    string[] names = { "养老保险", "医疗保险", "失业保险", "工伤保险", "生育保险", "公积金" };
    double[,] def = { { 16, 8 }, { 8, 2 }, { 0.5, 0.5 }, { 0.5, 0 }, { 1, 0 }, { 8, 8 } };
    ListView lv;
    Label lblErr, lblTotal;
    TextBox txtResult;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "五险一金计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(700, 600);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "月工资基数(元)：", Left = 24, Top = 26, Width = 120 };
        txtSalary = new TextBox { Left = 150, Top = 22, Width = 120, Text = "10000" };
        var l2 = new Label { Text = "基数下限：", Left = 300, Top = 26, Width = 70 };
        txtBaseMin = new TextBox { Left = 375, Top = 22, Width = 90, Text = "4000" };
        var l3 = new Label { Text = "上限：", Left = 475, Top = 26, Width = 45 };
        txtBaseMax = new TextBox { Left = 525, Top = 22, Width = 90, Text = "21000" };

        // 比例输入区
        for (int i = 0; i < 6; i++)
        {
            var ln = new Label { Text = names[i] + "：", Left = 24, Top = 62 + i * 30, Width = 90 };
            var lu = new Label { Text = "单位%", Left = 130, Top = 66 + i * 30, Width = 45 };
            pct[i, 0] = new NumericUpDown { Left = 178, Top = 62 + i * 30, Width = 65, DecimalPlaces = 1, Minimum = 0, Maximum = 30, Increment = 0.5M, Value = (decimal)def[i, 0] };
            var lp = new Label { Text = "个人%", Left = 252, Top = 66 + i * 30, Width = 45 };
            pct[i, 1] = new NumericUpDown { Left = 300, Top = 62 + i * 30, Width = 65, DecimalPlaces = 1, Minimum = 0, Maximum = 30, Increment = 0.5M, Value = (decimal)def[i, 1] };
            Controls.AddRange(new Control[] { ln, lu, pct[i, 0], lp, pct[i, 1] });
            if (i == 5)
            {
                // 公积金比例范围提示
                var lh = new Label { Text = "（公积金比例 5%-12%）", Left = 375, Top = 66 + i * 30, Width = 180, ForeColor = Color.Gray };
                Controls.Add(lh);
            }
        }

        lv = new ListView { Left = 395, Top = 62, Width = 280, Height = 190, View = View.Details, FullRowSelect = true };
        lv.Columns.Add("险种", 80);
        lv.Columns.Add("单位部分", 95);
        lv.Columns.Add("个人部分", 95);
        lblErr = new Label { Left = 24, Top = 258, Width = 640, ForeColor = Color.Red };
        lblTotal = new Label { Left = 24, Top = 284, Width = 640, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };

        txtResult = new TextBox { Left = 24, Top = 320, Width = 650, Height = 230, Multiline = true, ReadOnly = true, BackColor = Color.White, ScrollBars = ScrollBars.Vertical };

        foreach (Control c in Controls)
        {
            var n = c as NumericUpDown;
            if (n != null) n.ValueChanged += (s, e) => Calc();
            var t = c as TextBox;
            if (t != null) t.TextChanged += (s, e) => Calc();
        }
        Load += (s, e) => LoadSettings();

        Controls.AddRange(new Control[] { l1, txtSalary, l2, txtBaseMin, l3, txtBaseMax, lv, lblErr, lblTotal, txtResult });
        Calc();
    }

    void LoadSettings()
    {
        try
        {
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "五险一金计算", "settings.txt");
            if (File.Exists(f))
            {
                string[] ls = File.ReadAllLines(f);
                for (int i = 0; i < 6 && i < ls.Length; i++)
                {
                    string[] kv = ls[i].Split(',');
                    if (kv.Length == 2)
                    {
                        double u, p;
                        if (double.TryParse(kv[0], out u)) pct[i, 0].Value = (decimal)Math.Min(Math.Max(u, 0), 30);
                        if (double.TryParse(kv[1], out p)) pct[i, 1].Value = (decimal)Math.Min(Math.Max(p, 0), 30);
                    }
                }
            }
        }
        catch { }
    }

    void SaveSettings()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "五险一金计算");
            Directory.CreateDirectory(dir);
            string[] ls = new string[6];
            for (int i = 0; i < 6; i++) ls[i] = pct[i, 0].Value + "," + pct[i, 1].Value;
            File.WriteAllLines(Path.Combine(dir, "settings.txt"), ls);
        }
        catch { }
    }

    void Calc()
    {
        SaveSettings();
        double salary, minB, maxB;
        if (!double.TryParse(txtSalary.Text.Trim(), out salary) || salary <= 0) { lblErr.Text = "请输入有效的月工资基数"; return; }
        if (!double.TryParse(txtBaseMin.Text.Trim(), out minB) || minB < 0) { lblErr.Text = "请输入有效的基数下限"; return; }
        if (!double.TryParse(txtBaseMax.Text.Trim(), out maxB) || maxB <= 0) { lblErr.Text = "请输入有效的基数上限"; return; }
        double basev = Math.Min(Math.Max(salary, minB), maxB);
        lblErr.Text = basev != salary ? string.Format("基数已按上下限调整：{0:N0} → {1:N0} 元", salary, basev) : "";

        lv.Items.Clear();
        double unitTotal = 0, personTotal = 0;
        string detail = "";
        for (int i = 0; i < 6; i++)
        {
            double u = basev * (double)pct[i, 0].Value / 100;
            double p = basev * (double)pct[i, 1].Value / 100;
            unitTotal += u; personTotal += p;
            var it = new ListViewItem(names[i]);
            it.SubItems.Add(u.ToString("N2"));
            it.SubItems.Add(p.ToString("N2"));
            lv.Items.Add(it);
            detail += string.Format("{0,-6}：单位 {1,10:N2} 元（{2,5}%）  个人 {3,10:N2} 元（{4,5}%）\r\n",
                names[i], u, pct[i, 0].Value, p, pct[i, 1].Value);
        }
        lblTotal.Text = string.Format("单位合计：{0:N2} 元/月    个人合计：{1:N2} 元/月    实发工资约：{2:N2} 元", unitTotal, personTotal, salary - personTotal);
        txtResult.Text = "基数：" + basev.ToString("N2") + " 元/月\r\n\r\n" + detail +
            string.Format("\r\n合计：单位 {0:N2} + 个人 {1:N2} = {2:N2} 元/月\r\n个人部分从工资代扣，实发约 {3:N2} 元。\r\n\r\n说明：各地比例与基数上下限不同，请按当地标准调整比例后再计算；工伤保险、生育保险个人不缴费。\r\n结果仅供参考，具体以当地社保政策为准。",
            unitTotal, personTotal, unitTotal + personTotal, salary - personTotal);
    }
}
