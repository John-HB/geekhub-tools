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

    // 统一社会信用代码字符表（不含 I、O、S、V、Z）
    const string Charset = "0123456789ABCDEFGHJKLMNPQRTUWXY";
    static readonly int[] Weights = new int[] { 1, 3, 9, 27, 19, 26, 16, 17, 20, 29, 25, 13, 8, 24, 10, 30, 28 };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "信用代码校验";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(620, 430);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "18位统一社会信用代码：", Left = 24, Top = 30, Width = 170 };
        txtInput = new TextBox { Left = 200, Top = 26, Width = 240 };
        txtInput.Font = new Font("Consolas", 11F);
        var btnCheck = new Button { Text = "校验", Left = 455, Top = 24, Width = 90, Height = 30 };
        var btnMask = new Button { Text = "复制脱敏代码", Left = 455, Top = 62, Width = 90, Height = 26, Font = new Font("Microsoft YaHei UI", 8F) };
        btnMask.Click += (s, e) =>
        {
            string code = txtInput.Text.Trim().ToUpper();
            if (code.Length == 18)
                try { Clipboard.SetText(code.Substring(0, 4) + "**********" + code.Substring(14)); } catch { }
        };
        lblErr = new Label { Left = 200, Top = 62, Width = 250, ForeColor = Color.Red };
        txtResult = new TextBox { Left = 24, Top = 126, Width = 560, Height = 244, Multiline = true, ReadOnly = true, BackColor = Color.White, ScrollBars = ScrollBars.Vertical };

        btnCheck.Click += (s, e) => Check();
        txtInput.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Check(); };

        Controls.AddRange(new Control[] { l1, txtInput, btnCheck, btnMask, lblErr, txtResult });
    }

    void Check()
    {
        string code = txtInput.Text.Trim().ToUpper();
        lblErr.Text = "";
        if (code.Length == 0) { lblErr.Text = "请输入统一社会信用代码"; return; }
        if (code.Length != 18) { lblErr.Text = "长度错误：应为18位，实际 " + code.Length + " 位"; return; }
        for (int i = 0; i < 18; i++)
            if (Charset.IndexOf(code[i]) < 0) { lblErr.Text = "第 " + (i + 1) + " 位「" + code[i] + "」不在字符表中（不含 I/O/S/V/Z）"; return; }

        // 校验位算法：各字符值 × 权重求和，mod 31，取模值对应字符
        int sum = 0;
        for (int i = 0; i < 17; i++) sum += Charset.IndexOf(code[i]) * Weights[i];
        char expect = Charset[31 - sum % 31];
        bool ok = code[17] == expect;

        string dept = "", org = "";
        string c = code.Substring(0, 3);
        switch (c[0])
        {
            case '1': dept = "1 - 机构编制"; break;
            case '2': dept = "2 - 民政"; break;
            case '3': dept = "3 - 市场（工商）监管"; break;
            case '9': dept = "9 - 其他"; break;
            default: dept = c[0] + " - 其他登记管理部门"; break;
        }
        if (c[0] == '1')
        {
            if (c[1] == '1') org = "1 - 机关"; else if (c[1] == '2') org = "2 - 事业单位"; else if (c[1] == '3') org = "3 - 编办直接管理机构编制的群众团体"; else if (c[1] == '9') org = "9 - 其他"; else org = c[1] + " - 未知类别";
        }
        else if (c[0] == '2')
        {
            if (c[1] == '1') org = "1 - 社会团体"; else if (c[1] == '2') org = "2 - 民办非企业单位"; else if (c[1] == '3') org = "3 - 基金会"; else if (c[1] == '9') org = "9 - 其他"; else org = c[1] + " - 未知类别";
        }
        else if (c[0] == '3')
        {
            if (c[1] == '1') org = "1 - 企业"; else if (c[1] == '2') org = "2 - 个体工商户"; else if (c[1] == '3') org = "3 - 农民专业合作社"; else if (c[1] == '9') org = "9 - 其他"; else org = c[1] + " - 未知类别";
        }
        else org = c[1] + " - 由登记管理部门确定";

        string regionCode = code.Substring(2, 6);
        string regionLevel = regionCode == "100000" ? "国家级" : regionCode[0] == '1' ? "国家部委" : regionCode[1] == '0' ? "省级" : "省市县级";

        txtResult.Text =
            "校验结果：" + (ok ? "有效（校验位通过）" : "无效（第18位校验位错误，应为 " + expect + "）") + "\r\n" +
            "登记管理部门：" + dept + "\r\n" +
            "机构类别　　：" + org + "\r\n" +
            "登记管理机关行政区划码：" + regionCode + "（" + regionLevel + "）\r\n" +
            "主体标识码（第9-17位，即组织机构代码）：" + code.Substring(8, 9) + "\r\n" +
            "脱敏显示　　：" + code.Substring(0, 4) + "**********" + code.Substring(14) + "\r\n\r\n" +
            "结构说明：第1位登记管理部门、第2位机构类别、第3-8位登记管理机关行政区划码、" +
            "第9-17位主体标识码、第18位校验位。";
        if (ok) try { Clipboard.SetText(txtResult.Text); } catch { }
    }
}
