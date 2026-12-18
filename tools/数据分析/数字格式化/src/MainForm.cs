using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox txtInput, txtOutput;
    CheckBox chkThousand, chkDigits, chkPercent, chkSci, chkMoney;
    NumericUpDown numDigits;
    RadioButton rbRound, rbTrunc;
    Label lblStatus;

    // 数字 token：整数/小数（含 .5、2.），可带正负号与科学计数法后缀
    static readonly Regex ReNum = new Regex(@"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?");
    static readonly Regex ReComma = new Regex(@"\B(?=(\d{3})+(?!\d))");

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "数字格式化";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(920, 620);
        MinimumSize = new Size(820, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    void BuildUI()
    {
        var gIn = new GroupBox { Text = "输入（每行一个数字，或含数字的文本）", Location = new Point(12, 12), Size = new Size(400, 460) };
        txtInput = new TextBox { Multiline = true, Location = new Point(10, 20), Size = new Size(380, 400), ScrollBars = ScrollBars.Vertical };
        gIn.Controls.Add(txtInput);
        Controls.Add(gIn);

        var gOpt = new GroupBox { Text = "格式选项", Location = new Point(424, 12), Size = new Size(180, 460) };
        chkThousand = new CheckBox { Text = "千分位", Location = new Point(16, 24), AutoSize = true, Checked = true, Parent = gOpt };

        chkDigits = new CheckBox { Text = "固定小数位", Location = new Point(16, 52), AutoSize = true, Checked = true, Parent = gOpt };
        numDigits = new NumericUpDown { Location = new Point(120, 50), Width = 44, Minimum = 0, Maximum = 6, Value = 2, Parent = gOpt };

        chkPercent = new CheckBox { Text = "百分比（×100 加 %）", Location = new Point(16, 80), AutoSize = true, Parent = gOpt };
        chkSci = new CheckBox { Text = "科学计数法", Location = new Point(16, 108), AutoSize = true, Parent = gOpt };
        chkMoney = new CheckBox { Text = "金额格式（¥ 前缀）", Location = new Point(16, 136), AutoSize = true, Parent = gOpt };

        rbRound = new RadioButton { Text = "四舍五入", Location = new Point(16, 170), AutoSize = true, Checked = true, Parent = gOpt };
        rbTrunc = new RadioButton { Text = "截断", Location = new Point(16, 196), AutoSize = true, Parent = gOpt };

        lblStatus = new Label { Location = new Point(16, 240), Size = new Size(150, 190), AutoSize = false, ForeColor = Color.DimGray };
        lblStatus.Text = "优先级：科学计数法 > 百分比 > 金额 > 普通。\r\n\r\n百分比先 ×100 再加 %。";
        gOpt.Controls.Add(lblStatus);
        Controls.Add(gOpt);

        var gOut = new GroupBox { Text = "输出", Location = new Point(616, 12), Size = new Size(290, 460) };
        txtOutput = new TextBox { Multiline = true, ReadOnly = true, Location = new Point(10, 20), Size = new Size(270, 400), ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        gOut.Controls.Add(txtOutput);
        Controls.Add(gOut);

        var btnFmt = new Button { Text = "格式化全部行", Location = new Point(12, 486), Width = 140, Height = 34 };
        btnFmt.Click += (s, e) => FormatAll();
        Controls.Add(btnFmt);

        var btnCopy = new Button { Text = "复制结果", Location = new Point(164, 486), Width = 120, Height = 34 };
        btnCopy.Click += (s, e) =>
        {
            if (txtOutput.Text.Length == 0) return;
            try { Clipboard.SetText(txtOutput.Text); lblStatus.Text = "已复制到剪贴板。"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
        };
        Controls.Add(btnCopy);

        lblStatus2 = new Label { Location = new Point(300, 494), Size = new Size(600, 24), AutoSize = false };
        Controls.Add(lblStatus2);
    }

    Label lblStatus2;

    string InsertCommas(string num)
    {
        int dot = num.IndexOf('.');
        string ip = dot >= 0 ? num.Substring(0, dot) : num;
        string rest = dot >= 0 ? num.Substring(dot) : "";
        return ReComma.Replace(ip, ",") + rest;
    }

    string FormatOne(string token)
    {
        double v;
        if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return token;
        if (double.IsNaN(v) || double.IsInfinity(v)) return token;

        int d = (int)numDigits.Value;
        double rv;
        if (rbRound.Checked)
            rv = Math.Round(v, d, MidpointRounding.AwayFromZero);
        else
            rv = Math.Truncate(v * Math.Pow(10, d)) / Math.Pow(10, d);

        if (chkSci.Checked)
            return rv.ToString(d == 0 ? "E0" : "E" + d, CultureInfo.InvariantCulture);

        string num;
        if (chkDigits.Checked) num = rv.ToString("F" + d, CultureInfo.InvariantCulture);
        else num = rv.ToString("0.######", CultureInfo.InvariantCulture);
        if (chkThousand.Checked) num = InsertCommas(num);

        if (chkPercent.Checked)
        {
            double p = Math.Round(v * 100, d, MidpointRounding.AwayFromZero);
            string p2 = chkDigits.Checked ? p.ToString("F" + d, CultureInfo.InvariantCulture) : p.ToString("0.######", CultureInfo.InvariantCulture);
            if (chkThousand.Checked) p2 = InsertCommas(p2);
            return p2 + "%";
        }
        if (chkMoney.Checked)
        {
            // 负数保留符号在前
            return v < 0 ? "-¥" + num.TrimStart('-') : "¥" + num;
        }
        return num;
    }

    void FormatAll()
    {
        try
        {
            var lines = txtInput.Text.Split(new[] { '\r', '\n' });
            var outLines = new string[lines.Length];
            int changed = 0, total = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Trim().Length == 0) { outLines[i] = ""; continue; }
                int before = 0;
                outLines[i] = ReNum.Replace(line, m =>
                {
                    before++;
                    return FormatOne(m.Value);
                });
                total += before;
                if (outLines[i] != line) changed++;
            }
            txtOutput.Text = string.Join("\r\n", outLines);
            lblStatus2.Text = "已处理 " + changed + " 行，共替换 " + total + " 个数字。";
            lblStatus.Text = "完成。";
        }
        catch (Exception ex) { MessageBox.Show("格式化失败：" + ex.Message, "错误"); }
    }
}
