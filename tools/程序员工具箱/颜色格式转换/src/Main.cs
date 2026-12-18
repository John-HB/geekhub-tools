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
    TextBox txtHex, txtR, txtG, txtB, txtHsl, txtHsv;
    Panel pnlPreview;
    Label lblErr;
    bool updating;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "颜色格式转换";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(640, 480);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "HEX：", Left = 24, Top = 32, Width = 60 };
        txtHex = new TextBox { Left = 90, Top = 28, Width = 200, Text = "#1E90FF" };
        var l2 = new Label { Text = "RGB：", Left = 24, Top = 72, Width = 60 };
        txtR = new TextBox { Left = 90, Top = 68, Width = 60, Text = "30" };
        txtG = new TextBox { Left = 158, Top = 68, Width = 60, Text = "144" };
        txtB = new TextBox { Left = 226, Top = 68, Width = 64, Text = "255" };
        var l3 = new Label { Text = "HSL：", Left = 24, Top = 112, Width = 60 };
        txtHsl = new TextBox { Left = 90, Top = 108, Width = 200, Text = "210°, 100%, 56%" };
        var l4 = new Label { Text = "HSV：", Left = 24, Top = 152, Width = 60 };
        txtHsv = new TextBox { Left = 90, Top = 148, Width = 200, Text = "210°, 88%, 100%" };

        pnlPreview = new Panel { Left = 330, Top = 28, Width = 270, Height = 142, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(30, 144, 255) };
        lblErr = new Label { Left = 90, Top = 184, Width = 500, ForeColor = Color.Red };

        // 复制按钮
        var b1 = new Button { Text = "复制HEX", Left = 90, Top = 214, Width = 90, Height = 28 };
        var b2 = new Button { Text = "复制RGB", Left = 188, Top = 214, Width = 90, Height = 28 };
        var b3 = new Button { Text = "复制HSL", Left = 286, Top = 214, Width = 90, Height = 28 };
        var b4 = new Button { Text = "复制HSV", Left = 384, Top = 214, Width = 90, Height = 28 };

        txtHex.TextChanged += (s, e) => FromHex();
        txtR.TextChanged += (s, e) => FromRgb();
        txtG.TextChanged += (s, e) => FromRgb();
        txtB.TextChanged += (s, e) => FromRgb();
        txtHsl.TextChanged += (s, e) => FromHsl();
        txtHsv.TextChanged += (s, e) => FromHsv();

        b1.Click += (s, e) => { try { Clipboard.SetText(txtHex.Text); } catch { } };
        b2.Click += (s, e) => { try { Clipboard.SetText(txtR.Text + ", " + txtG.Text + ", " + txtB.Text); } catch { } };
        b3.Click += (s, e) => { try { Clipboard.SetText(txtHsl.Text); } catch { } };
        b4.Click += (s, e) => { try { Clipboard.SetText(txtHsv.Text); } catch { } };

        var lblNote = new Label { Left = 24, Top = 260, Width = 580, Height = 180, ForeColor = Color.DimGray, Text =
            "说明：\r\n· HEX 支持 #RGB 与 #RRGGBB 两种写法。\r\n· HSL / HSV 输入格式：色相°, 饱和度%, 明度% 或 亮度%，逗号分隔，度符号可省略。\r\n· 任一格式修改后，其余格式实时联动。\r\n· RGB 范围 0-255，H 范围 0-360，S/L/V 范围 0-100。" };

        Controls.AddRange(new Control[] { l1, txtHex, l2, txtR, txtG, txtB, l3, txtHsl, l4, txtHsv, pnlPreview, lblErr, b1, b2, b3, b4, lblNote });
        FromHex();
    }

    // ---- HEX -> 其他 ----
    void FromHex()
    {
        if (updating) return;
        updating = true;
        try
        {
            string h = txtHex.Text.Trim().TrimStart('#');
            if (h.Length == 3)
            {
                h = "" + h[0] + h[0] + h[1] + h[1] + h[2] + h[2];
            }
            int r, g, b;
            if (h.Length != 6 || !TryHex2(h.Substring(0, 2), out r) || !TryHex2(h.Substring(2, 2), out g) || !TryHex2(h.Substring(4, 2), out b))
            {
                lblErr.Text = "HEX 格式错误，应为 #RRGGBB 或 #RGB（十六进制）";
                updating = false; return;
            }
            lblErr.Text = "";
            txtR.Text = r.ToString(); txtG.Text = g.ToString(); txtB.Text = b.ToString();
            UpdateAll(r, g, b, false);
        }
        finally { updating = false; }
    }

    bool TryHex2(string s, out int v) { return int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v); }

    // ---- RGB -> 其他 ----
    void FromRgb()
    {
        if (updating) return;
        updating = true;
        try
        {
            int r, g, b;
            if (!TryInt(txtR.Text, 0, 255, out r) || !TryInt(txtG.Text, 0, 255, out g) || !TryInt(txtB.Text, 0, 255, out b))
            { lblErr.Text = "RGB 各分量范围 0-255"; updating = false; return; }
            lblErr.Text = "";
            txtHex.Text = "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            UpdateAll(r, g, b, false);
        }
        finally { updating = false; }
    }

    // ---- HSL -> 其他 ----
    void FromHsl()
    {
        if (updating) return;
        updating = true;
        try
        {
            double h, s, l;
            if (!Parse3(txtHsl.Text, out h, out s, out l) || h < 0 || h > 360 || s < 0 || s > 100 || l < 0 || l > 100)
            { lblErr.Text = "HSL 格式：色相0-360, 饱和度0-100%, 亮度0-100%"; updating = false; return; }
            lblErr.Text = "";
            int r, g, b;
            HslToRgb(h / 360, s / 100, l / 100, out r, out g, out b);
            txtR.Text = r.ToString(); txtG.Text = g.ToString(); txtB.Text = b.ToString();
            txtHex.Text = "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            UpdateAll(r, g, b, false);
        }
        finally { updating = false; }
    }

    // ---- HSV -> 其他 ----
    void FromHsv()
    {
        if (updating) return;
        updating = true;
        try
        {
            double h, s, v;
            if (!Parse3(txtHsv.Text, out h, out s, out v) || h < 0 || h > 360 || s < 0 || s > 100 || v < 0 || v > 100)
            { lblErr.Text = "HSV 格式：色相0-360, 饱和度0-100%, 明度0-100%"; updating = false; return; }
            lblErr.Text = "";
            int r, g, b;
            HsvToRgb(h / 360, s / 100, v / 100, out r, out g, out b);
            txtR.Text = r.ToString(); txtG.Text = g.ToString(); txtB.Text = b.ToString();
            txtHex.Text = "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            UpdateAll(r, g, b, false);
        }
        finally { updating = false; }
    }

    // 汇总更新 HSL/HSV/预览（skipHsv: 无用占位）
    void UpdateAll(int r, int g, int b, bool dummy)
    {
        double h, s, l, v;
        RgbToHsl(r, g, b, out h, out s, out l);
        RgbToHsv(r, g, b, out h, out s, out v);
        txtHsl.Text = string.Format("{0:0}°, {1:0}%, {2:0}%", h * 360, s * 100, l * 100);
        txtHsv.Text = string.Format("{0:0}°, {1:0}%, {2:0}%", h * 360, s * 100, v * 100);
        pnlPreview.BackColor = Color.FromArgb(r, g, b);
    }

    bool TryInt(string s, int min, int max, out int v)
    {
        if (!int.TryParse(s.Trim(), out v) || v < min || v > max) return false;
        return true;
    }

    bool Parse3(string text, out double a, out double b, out double c)
    {
        a = b = c = 0;
        string t = text.Trim().TrimEnd('%');
        string[] parts = t.Split(new char[] { ',', '，' });
        if (parts.Length != 3) return false;
        parts[0] = parts[0].Trim().TrimEnd('°').Trim();
        parts[1] = parts[1].Trim();
        parts[2] = parts[2].Trim();
        double d1, d2, d3;
        if (!double.TryParse(parts[0], out d1) || !double.TryParse(parts[1], out d2) || !double.TryParse(parts[2], out d3)) return false;
        a = d1; b = d2; c = d3;
        return true;
    }

    // RGB -> HSL（0-1 区间）
    void RgbToHsl(int r, int g, int b, out double h, out double s, out double l)
    {
        double rr = r / 255.0, gg = g / 255.0, bb = b / 255.0;
        double max = Math.Max(rr, Math.Max(gg, bb)), min = Math.Min(rr, Math.Min(gg, bb));
        double d = max - min;
        l = (max + min) / 2;
        s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        if (d == 0) h = 0;
        else if (max == rr) h = ((gg - bb) / d % 6 + 6) % 6;
        else if (max == gg) h = (bb - rr) / d + 2;
        else h = (rr - gg) / d + 4;
        h /= 6;
    }

    // RGB -> HSV（0-1 区间）
    void RgbToHsv(int r, int g, int b, out double h, out double s, out double v)
    {
        double rr = r / 255.0, gg = g / 255.0, bb = b / 255.0;
        double max = Math.Max(rr, Math.Max(gg, bb)), min = Math.Min(rr, Math.Min(gg, bb));
        double d = max - min;
        v = max;
        s = max == 0 ? 0 : d / max;
        if (d == 0) h = 0;
        else if (max == rr) h = ((gg - bb) / d % 6 + 6) % 6;
        else if (max == gg) h = (bb - rr) / d + 2;
        else h = (rr - gg) / d + 4;
        h /= 6;
    }

    // HSL -> RGB
    void HslToRgb(double h, double s, double l, out int r, out int g, out int b)
    {
        if (s == 0) { r = g = b = (int)Math.Round(l * 255); return; }
        double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        double p = 2 * l - q;
        r = (int)Math.Round(Hue2Rgb(p, q, h + 1.0 / 3) * 255);
        g = (int)Math.Round(Hue2Rgb(p, q, h) * 255);
        b = (int)Math.Round(Hue2Rgb(p, q, h - 1.0 / 3) * 255);
    }

    double Hue2Rgb(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6) return p + (q - p) * 6 * t;
        if (t < 0.5) return q;
        if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
        return p;
    }

    // HSV -> RGB
    void HsvToRgb(double h, double s, double v, out int r, out int g, out int b)
    {
        double i = Math.Floor(h * 6);
        double f = h * 6 - i;
        double p = v * (1 - s);
        double q = v * (1 - f * s);
        double t = v * (1 - (1 - f) * s);
        switch ((int)i % 6)
        {
            case 0: r = (int)Math.Round(v * 255); g = (int)Math.Round(t * 255); b = (int)Math.Round(p * 255); break;
            case 1: r = (int)Math.Round(q * 255); g = (int)Math.Round(v * 255); b = (int)Math.Round(p * 255); break;
            case 2: r = (int)Math.Round(p * 255); g = (int)Math.Round(v * 255); b = (int)Math.Round(t * 255); break;
            case 3: r = (int)Math.Round(p * 255); g = (int)Math.Round(q * 255); b = (int)Math.Round(v * 255); break;
            case 4: r = (int)Math.Round(t * 255); g = (int)Math.Round(p * 255); b = (int)Math.Round(v * 255); break;
            default: r = (int)Math.Round(v * 255); g = (int)Math.Round(p * 255); b = (int)Math.Round(q * 255); break;
        }
    }
}
