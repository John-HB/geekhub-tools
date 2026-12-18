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
    TextBox txtInput;
    Label lblErr;
    TextBox txtResult;
    Button btnCopy;
    Button btnMask;

    // 省级行政区前两位表（GB/T 2260 省级代码）
    static readonly string[] Provinces = new string[] {
        "北京","天津","河北","山西","内蒙古","辽宁","吉林","黑龙江","上海","江苏",
        "浙江","安徽","福建","江西","山东","河南","湖北","湖南","广东","广西",
        "海南","重庆","四川","贵州","云南","西藏","陕西","甘肃","青海","宁夏",
        "新疆","台湾","香港","澳门"
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "身份证校验器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(600, 460);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "18位身份证号：", Left = 24, Top = 30, Width = 120 };
        txtInput = new TextBox { Left = 150, Top = 26, Width = 260 };
        txtInput.Font = new Font("Consolas", 11F);

        var btnCheck = new Button { Text = "校验", Left = 430, Top = 24, Width = 90, Height = 30 };
        lblErr = new Label { Left = 150, Top = 62, Width = 420, ForeColor = Color.Red };
        btnMask = new Button { Text = "复制脱敏号码", Left = 24, Top = 96, Width = 130, Height = 30 };
        btnCopy = new Button { Text = "复制解析结果", Left = 170, Top = 96, Width = 130, Height = 30 };

        txtResult = new TextBox { Left = 24, Top = 140, Width = 540, Height = 280, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, BackColor = Color.White };

        btnCheck.Click += (s, e) => Check();
        txtInput.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Check(); };
        btnMask.Click += (s, e) => MaskedCopy();
        btnCopy.Click += (s, e) => { if (txtResult.Text.Length > 0) Clipboard.SetText(txtResult.Text); };

        Controls.AddRange(new Control[] { l1, txtInput, btnCheck, lblErr, btnMask, btnCopy, txtResult });
    }

    void MaskedCopy()
    {
        string id = txtInput.Text.Trim().ToUpper();
        if (id.Length != 18) { lblErr.Text = "请先输入18位身份证号"; return; }
        try { Clipboard.SetText(id.Substring(0, 6) + "********" + id.Substring(14)); } catch { }
    }

    void Check()
    {
        string id = txtInput.Text.Trim().ToUpper();
        lblErr.Text = "";
        if (id.Length == 0) { lblErr.Text = "请输入身份证号码"; return; }
        if (id.Length != 18) { lblErr.Text = "长度错误：应为18位，实际 " + id.Length + " 位"; return; }
        // 前17位必须为数字
        for (int i = 0; i < 17; i++)
            if (!char.IsDigit(id[i])) { lblErr.Text = "第 " + (i + 1) + " 位「" + id[i] + "」不是数字"; return; }
        // 校验位为数字或X
        if (id[17] != 'X' && !char.IsDigit(id[17])) { lblErr.Text = "第 18 位校验位只能为数字或 X"; return; }
        // 出生日期有效性
        int y = int.Parse(id.Substring(6, 4)), m = int.Parse(id.Substring(10, 2)), d = int.Parse(id.Substring(12, 2));
        DateTime birth;
        try { birth = new DateTime(y, m, d); }
        catch { lblErr.Text = "出生日期非法：" + id.Substring(6, 8); return; }
        if (birth > DateTime.Today) { lblErr.Text = "出生日期晚于今天"; return; }
        // 省份
        int prov;
        if (!int.TryParse(id.Substring(0, 2), out prov) || prov < 11 || prov > 65)
        { lblErr.Text = "前两位省级行政区代码非法：" + id.Substring(0, 2); return; }
        // GB11643 校验位算法
        int[] w = new int[] { 7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2 };
        char[] code = new char[] { '1', '0', 'X', '9', '8', '7', '6', '5', '4', '3', '2' };
        int sum = 0;
        for (int i = 0; i < 17; i++) sum += (id[i] - '0') * w[i];
        char expect = code[sum % 11];
        if (id[17] != expect) { lblErr.Text = "校验位错误：第18位应为 " + expect + "，实际为 " + id[17]; return; }

        string province = Provinces[prov - 11];
        string gender = (id[16] - '0') % 2 == 1 ? "男" : "女";
        int age = DateTime.Today.Year - birth.Year;
        if (DateTime.Today < birth.AddYears(age)) age--;

        txtResult.Text =
            "校验结果：有效（GB 11643 校验位通过）\r\n" +
            "行政区划：省级 " + id.Substring(0, 2) + "（" + province + "）  县级 " + id.Substring(0, 6) + "\r\n" +
            "出生日期：" + birth.ToString("yyyy年MM月dd日") + "（" + age + " 岁）\r\n" +
            "性　　别：" + gender + "（第17位 " + id[16] + "，奇数男/偶数女）\r\n" +
            "顺序码　：" + id.Substring(14, 3) + "\r\n" +
            "脱　　敏：" + id.Substring(0, 6) + "********" + id.Substring(14) + "\r\n" +
            "出生地示例：仅能确定省级行政区，完整地址需县级区划码表。";
        try { Clipboard.SetText(txtResult.Text); } catch { }
    }
}
