using System;
using System.Collections.Generic;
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
    TextBox txtLPR, txtRate, txtAmount, txtDays;
    Label lblErr, lblCap, lblJudge, lblDetail;
    List<Button> quickList = new List<Button>();

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "民间借贷利率上限";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(620, 500);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "合同成立时一年期 LPR（%）：", Left = 24, Top = 28, Width = 230 };
        txtLPR = new TextBox { Left = 260, Top = 24, Width = 120, Text = "3.1" };
        var l2 = new Label { Text = "借款年利率（%）：", Left = 24, Top = 64, Width = 230 };
        txtRate = new TextBox { Left = 260, Top = 60, Width = 120, Text = "12.4" };
        var l3 = new Label { Text = "借款本金（元，可选）：", Left = 24, Top = 100, Width = 230 };
        txtAmount = new TextBox { Left = 260, Top = 96, Width = 120, Text = "100000" };
        var l4 = new Label { Text = "借款期限（天，可选）：", Left = 24, Top = 136, Width = 230 };
        txtDays = new TextBox { Left = 260, Top = 132, Width = 120, Text = "365" };
        // 常见月息档位快捷填入（1分=月1%，即年12%）
        var lblQuick = new Label { Left = 400, Top = 136, Width = 60, AutoSize = true, Text = "月息：" };
        int bx = 458;
        foreach (var q in new string[][] {
            new string[] { "1分", "12" }, new string[] { "1分5", "18" }, new string[] { "2分", "24" } })
        {
            var b = new Button { Left = bx, Top = 130, Width = 48, Height = 24, Font = new Font("Microsoft YaHei UI", 8F), Tag = q[1], Text = q[0] };
            b.Click += (s2, e2) => txtRate.Text = (string)((Button)s2).Tag;
            quickList.Add(b);
            bx += 50;
        }

        lblErr = new Label { Left = 24, Top = 164, Width = 560, ForeColor = Color.Red };
        lblCap = new Label { Left = 24, Top = 196, Width = 560, Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold), ForeColor = Color.DarkBlue };
        lblJudge = new Label { Left = 24, Top = 232, Width = 560, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold) };
        lblDetail = new Label { Left = 24, Top = 268, Width = 565, Height = 210 };

        foreach (var t in new TextBox[] { txtLPR, txtRate, txtAmount, txtDays })
            t.TextChanged += (s, e) => Calc();
        Load += (s, e) => LoadLast();

        Controls.AddRange(new Control[] { l1, txtLPR, l2, txtRate, l3, txtAmount, l4, txtDays, lblQuick, lblErr, lblCap, lblJudge, lblDetail });
        foreach (var b in quickList) Controls.Add(b);
        Calc();
    }

    void LoadLast()
    {
        try
        {
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "民间借贷利率上限", "last.txt");
            if (File.Exists(f))
            {
                string[] ls = File.ReadAllLines(f);
                if (ls.Length >= 2) { txtLPR.Text = ls[0]; txtRate.Text = ls[1]; }
            }
        }
        catch { }
    }

    void SaveLast()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "民间借贷利率上限");
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, "last.txt"), new string[] { txtLPR.Text.Trim(), txtRate.Text.Trim() });
        }
        catch { }
    }

    void Calc()
    {
        SaveLast();
        double lpr;
        if (!double.TryParse(txtLPR.Text.Trim(), out lpr) || lpr <= 0) { lblErr.Text = "请输入有效的一年期 LPR 数值（%）；可在全国银行间同业拆借中心网站查询最新值"; Clear(); return; }
        double rate;
        if (!double.TryParse(txtRate.Text.Trim(), out rate) || rate < 0) { lblErr.Text = "请输入有效的借款年利率（%）"; Clear(); return; }
        double cap = lpr * 4;
        lblErr.Text = "";
        lblCap.Text = string.Format("司法保护上限：一年期LPR {0}% × 4 = {1}%（月利率约 {2:N2}‰）", lpr, cap, cap / 12 * 10);
        if (rate > cap)
        {
            lblJudge.Text = string.Format("年利率 {0}% 超过司法保护上限 {1}%，超出部分不受法律保护", rate, cap);
            lblJudge.ForeColor = Color.Red;
        }
        else
        {
            lblJudge.Text = string.Format("年利率 {0}% 未超过司法保护上限 {1}%，属合法民间借贷利率", rate, cap);
            lblJudge.ForeColor = Color.Green;
        }
        string detail = "分段说明：\r\n" +
            string.Format("① {0}% 及以下：属于合法利率范围，借款人应依约支付利息。\r\n", cap) +
            string.Format("② 超过 {0}% 的部分：利息约定无效，借款人请求返还已支付的超过部分利息的，法院应予支持。\r\n", cap) +
            "③ 本上限适用于2020年8月20日之后成立的新借贷合同；此前成立的老合同按旧规（24%/36%两条线）处理。\r\n" +
            "④ LPR 为合同成立当月发布的一年期数值，借贷双方可在「全国银行间同业拆借中心」官网查询。\r\n" +
            "⑤ 法律另有规定的情形（如金融机构贷款）不适用本上限。";
        // 可选利息测算
        double amount, days;
        if (double.TryParse(txtAmount.Text.Trim(), out amount) && amount > 0 &&
            double.TryParse(txtDays.Text.Trim(), out days) && days > 0)
        {
            double interest = amount * rate / 100 * days / 365;
            double maxInterest = amount * cap / 100 * days / 365;
            detail += string.Format("\r\n测算：本金 {0:N2} 元、{1} 天，按 {2}% 计息约 {3:N2} 元；受保护上限内最多约 {4:N2} 元。",
                amount, (int)days, rate, interest, maxInterest);
        }
        lblDetail.Text = detail + "\r\n结果仅供参考，具体以法律规定为准。";
    }

    void Clear()
    {
        lblCap.Text = "";
        lblJudge.Text = "";
        lblDetail.Text = "";
    }
}
