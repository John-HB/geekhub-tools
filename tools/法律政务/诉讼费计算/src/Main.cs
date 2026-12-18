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
    TextBox txtAmount;
    Label lblErr, lblFee, lblHalf;
    TextBox txtDetail;

    // 分段：[上限(万元，-1=不限), 比率%, 常数元]
    static readonly double[,] Seg = new double[,] {
        { 1, 0, 50 },
        { 10, 2.5, -200 },
        { 20, 2, 300 },
        { 50, 1.5, 1300 },
        { 100, 1, 3800 },
        { 200, 0.9, 4800 },
        { 500, 0.8, 6800 },
        { 1000, 0.7, 11800 },
        { -1, 0.6, 21800 }
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "诉讼费计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(620, 460);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "诉讼标的额(元)：", Left = 24, Top = 30, Width = 120 };
        txtAmount = new TextBox { Left = 150, Top = 26, Width = 180, Text = "100000" };
        var btnCalc = new Button { Text = "计算", Left = 350, Top = 24, Width = 90, Height = 28 };
        var btnCopy = new Button { Text = "复制结果", Left = 450, Top = 24, Width = 90, Height = 28 };
        btnCopy.Click += (s, e) =>
        {
            if (lblFee.Text.Length > 0)
                try { Clipboard.SetText(lblFee.Text + "\r\n" + lblHalf.Text); } catch { }
        };

        lblErr = new Label { Left = 150, Top = 60, Width = 420, ForeColor = Color.Red };
        lblFee = new Label { Left = 24, Top = 96, Width = 560, Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), ForeColor = Color.DarkBlue };
        lblHalf = new Label { Left = 24, Top = 132, Width = 560, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };

        txtDetail = new TextBox { Left = 24, Top = 170, Width = 560, Height = 250, Multiline = true, ReadOnly = true, BackColor = Color.White, ScrollBars = ScrollBars.Vertical };

        txtAmount.TextChanged += (s, e) => Calc();
        btnCalc.Click += (s, e) => Calc();
        Controls.AddRange(new Control[] { l1, txtAmount, btnCalc, btnCopy, lblErr, lblFee, lblHalf, txtDetail });
        Calc();
    }

    void Calc()
    {
        double amt;
        if (!double.TryParse(txtAmount.Text.Trim(), out amt) || amt <= 0) { lblErr.Text = "请输入有效的诉讼标的额（大于0的数字）"; lblFee.Text = ""; lblHalf.Text = ""; txtDetail.Text = ""; return; }
        lblErr.Text = "";
        double fee;
        string segDesc;
        if (amt <= 10000) { fee = 50; segDesc = "不超过1万元：固定 50 元"; }
        else
        {
            int i = 0;
            while (i < Seg.GetLength(0) - 1 && amt > Seg[i, 0] * 10000) i++;
            fee = amt * Seg[i, 1] / 100 + Seg[i, 2];
            double lo = Seg[i - 1, 0] * 10000, hi = Seg[i, 0] < 0 ? -1 : Seg[i, 0] * 10000;
            segDesc = string.Format(hi < 0 ? "超过1000万元部分：{0}% × {1:N0} + {2}" : "适用区间 {3:N0} - {4:N0}：{0}% × {1:N0} + {2}",
                Seg[i, 1], amt, Seg[i, 2], lo, hi);
        }
        lblFee.Text = string.Format("案件受理费：{0:N2} 元", Math.Round(fee, 2));
        lblHalf.Text = string.Format("适用简易程序减半：{0:N2} 元；调解/撤诉减半：{1:N2} 元", fee / 2, fee / 2);
        // 财产保全费参考：≤1000元固定30元；1000-10万 1%+20；>10万 0.5%+520，上限5000
        double preserve;
        if (amt <= 1000) preserve = 30;
        else if (amt <= 100000) preserve = amt * 0.01 + 20;
        else preserve = Math.Min(amt * 0.005 + 520, 5000);
        txtDetail.Text =
            "计算方式：" + segDesc + "\r\n" +
            string.Format("财产保全费参考：{0:N2} 元（上限5000元）\r\n\r\n", preserve) +
            "财产案件受理费分段标准（《诉讼费用交纳办法》第13条）：\r\n" +
            "· 不超过1万元：50元\r\n" +
            "· 1万-10万元：2.5% - 200\r\n" +
            "· 10万-20万元：2% + 300\r\n" +
            "· 20万-50万元：1.5% + 1300\r\n" +
            "· 50万-100万元：1% + 3800\r\n" +
            "· 100万-200万元：0.9% + 4800\r\n" +
            "· 200万-500万元：0.8% + 6800\r\n" +
            "· 500万-1000万元：0.7% + 11800\r\n" +
            "· 超过1000万元：0.6% + 21800\r\n\r\n" +
            "说明：\r\n" +
            "① 以上为财产案件受理费，不含保全费、执行费、鉴定费等其他费用。\r\n" +
            "② 适用简易程序审理或调解结案、撤诉的，减半交纳。\r\n" +
            "③ 管辖异议不成立的异议申请费 100 元另行交纳。\r\n" +
            "④ 非财产案件（如人格权纠纷）按件收费。\r\n" +
            "⑤ 非财产案件参考：侵害人格权案件每件 100-500 元；劳动争议案件每件 10 元；其他非财产案件每件 50-100 元。\r\n" +
            "⑥ 执行费另行计算：无执行金额的每件 50-500 元；有执行金额的按比例累进，上限不限。\r\n" +
            "⑦ 申请费（保全、支付令、公示催告等）单独交纳，见「财产保全费参考」。\r\n" +
            "结果仅供参考，具体以法律规定为准。";
    }
}
