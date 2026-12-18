using System;
using System.Drawing;
using System.Text;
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
    TextBox txtChar, txtCodepoint, txtResult;
    FlowLayoutPanel pnlSymbols;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "Unicode字符查询";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(640, 560);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "输入字符：", Left = 24, Top = 28, Width = 80 };
        txtChar = new TextBox { Left = 110, Top = 24, Width = 140, Font = new Font("Segoe UI Symbol", 12F) };
        txtChar.MaxLength = 4;
        var l2 = new Label { Text = "输入码点：", Left = 300, Top = 28, Width = 80 };
        txtCodepoint = new TextBox { Left = 380, Top = 24, Width = 160 };
        txtCodepoint.Font = new Font("Consolas", 10F);
        var lHint = new Label { Text = "支持 U+0041 / 65 / 0x41", Left = 300, Top = 56, Width = 240, ForeColor = Color.Gray, AutoSize = true };

        txtResult = new TextBox { Left = 24, Top = 88, Width = 580, Height = 210, Multiline = true, ReadOnly = true, BackColor = Color.White, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 10F) };
        var btnCopy = new Button { Text = "复制查询结果", Left = 24, Top = 306, Width = 130, Height = 28 };

        var l3 = new Label { Text = "常用符号（点击复制）：", Left = 24, Top = 344, Width = 160, AutoSize = true };
        pnlSymbols = new FlowLayoutPanel { Left = 24, Top = 368, Width = 580, Height = 160, BorderStyle = BorderStyle.FixedSingle, AutoScroll = true };

        btnCopy.Click += (s, e) => { if (txtResult.Text.Length > 0) try { Clipboard.SetText(txtResult.Text); } catch { } };
        txtChar.TextChanged += (s, e) => QueryChar(s, e);
        txtCodepoint.TextChanged += (s, e) => QueryCodepoint(s, e);

        string[] syms = { "©", "®", "™", "°", "±", "×", "÷", "→", "←", "↑", "↓", "≥", "≤", "≠", "≈", "∞", "√", "∑", "∏", "∫", "∈", "∉", "⊂", "⊇", "∪", "∩", "∀", "∃", "∅", "∴", "∵", "α", "β", "γ", "δ", "π", "σ", "Ω", "μ", "λ", "θ", "№", "§", "¶", "†", "‡", "•", "·", "‰", "℃", "℉", "½", "¼", "¾", "¹", "²", "³", "㎡", "㏄", "√", "✓", "✗", "★", "☆", "♀", "♂" };
        foreach (string sy in syms)
        {
            var b = new Button { Text = sy, Width = 34, Height = 30, Tag = sy };
            b.Click += (s2, e2) => { try { Clipboard.SetText((string)((Button)s2).Tag); Text = "Unicode字符查询（已复制 " + ((Button)s2).Tag + "）"; } catch { } };
            pnlSymbols.Controls.Add(b);
        }

        Controls.AddRange(new Control[] { l1, txtChar, l2, txtCodepoint, lHint, txtResult, btnCopy, l3, pnlSymbols });
    }

    void QueryChar(object sender, EventArgs e)
    {
        string t = txtChar.Text;
        if (t.Length == 0) { txtResult.Text = ""; return; }
        var sb = new StringBuilder();
        for (int i = 0; i < t.Length; i++)
        {
            int cp = char.ConvertToUtf32(t, i);
            string ch = char.ConvertFromUtf32(cp);
            sb.AppendLine("字符：" + ch);
            sb.AppendLine("Unicode 码点：U+" + cp.ToString("X4").ToUpper());
            sb.AppendLine("十进制码点：" + cp);
            sb.AppendLine("UTF-8 字节：" + BytesHex(Encoding.UTF8.GetBytes(ch)));
            sb.AppendLine("HTML 实体（十进制）：" + "&#" + cp + ";");
            sb.AppendLine("HTML 实体（十六进制）：" + "&#x" + cp.ToString("X").ToLower() + ";");
            // URL 编码（UTF-8 百分号转义）
            var url = new StringBuilder();
            foreach (byte bt in Encoding.UTF8.GetBytes(ch)) url.Append('%' + bt.ToString("X2"));
            sb.AppendLine("URL 编码：" + url);
            sb.AppendLine();
        }
        txtResult.Text = sb.ToString();
        txtCodepoint.TextChanged -= QueryCodepoint;
        txtCodepoint.Text = "U+" + char.ConvertToUtf32(t, 0).ToString("X4");
        txtCodepoint.TextChanged += QueryCodepoint;
    }

    string BytesHex(byte[] data)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < data.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(data[i].ToString("X2"));
        }
        return sb.ToString();
    }

    void QueryCodepoint(object sender, EventArgs e)
    {
        string t = txtCodepoint.Text.Trim();
        if (t.Length == 0) return;
        int cp = -1;
        if (t.StartsWith("U+", StringComparison.OrdinalIgnoreCase) || t.StartsWith("\\u") || t.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            int.TryParse(t.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out cp);
        else if (t.StartsWith("\\U", StringComparison.OrdinalIgnoreCase))
            int.TryParse(t.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out cp);
        else if (int.TryParse(t, out cp)) { /* 十进制 */ }
        if (cp < 0 || cp > 0x10FFFF || (cp >= 0xD800 && cp <= 0xDFFF))
        {
            txtResult.Text = "码点非法：有效范围 0-0x10FFFF，且不能为代理区（0xD800-0xDFFF）";
            return;
        }
        string ch = char.ConvertFromUtf32(cp);
        txtChar.TextChanged -= QueryChar;
        txtChar.Text = ch;
        txtChar.TextChanged += QueryChar;
        QueryChar(null, EventArgs.Empty);
    }
}
