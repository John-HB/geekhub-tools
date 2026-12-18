using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 经纬度工具：度分秒↔十进制互转 + Haversine 两点距离
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private NumericUpDown numD, numM;
    private NumericUpDown numS;
    private ComboBox cboDir1;
    private TextBox txtOut1;
    private TextBox txtDec;
    private ComboBox cboDir2;
    private TextBox txtOut2;
    private TextBox txtLat1, txtLon1, txtLat2, txtLon2;
    private Label lblDist, lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "经纬度工具";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(620, 660);
        Size = new Size(640, 680);

        // 第一组：度分秒 → 十进制
        var gb1 = new GroupBox { Text = "度分秒 → 十进制", Location = new Point(15, 12), Size = new Size(600, 130) };
        var l1 = new Label { Text = "度：", AutoSize = true, Location = new Point(18, 32) };
        numD = new NumericUpDown { Location = new Point(52, 28), Width = 70, Minimum = 0, Maximum = 179 };
        var l2 = new Label { Text = "分：", AutoSize = true, Location = new Point(140, 32) };
        numM = new NumericUpDown { Location = new Point(174, 28), Width = 70, Minimum = 0, Maximum = 59 };
        var l3 = new Label { Text = "秒：", AutoSize = true, Location = new Point(262, 32) };
        numS = new NumericUpDown { Location = new Point(296, 28), Width = 90, Minimum = 0, Maximum = 59.999M, DecimalPlaces = 3 };
        var l4 = new Label { Text = "方向：", AutoSize = true, Location = new Point(18, 66) };
        cboDir1 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(64, 62), Width = 120 };
        cboDir1.Items.AddRange(new object[] { "北纬 N", "南纬 S", "东经 E", "西经 W" });
        cboDir1.SelectedIndex = 0;
        var btn1 = new Button { Text = "转换", Location = new Point(404, 26), Width = 80 };
        btn1.Click += (s, e) => DmsToDec();
        var btnCopy1 = new Button { Text = "复制结果", Location = new Point(494, 26), Width = 80 };
        btnCopy1.Click += (s, e) => CopyText(txtOut1.Text);
        txtOut1 = new TextBox { ReadOnly = true, Location = new Point(18, 96), Width = 300, BackColor = Color.White };
        gb1.Controls.AddRange(new Control[] { l1, numD, l2, numM, l3, numS, l4, cboDir1, btn1, btnCopy1, txtOut1 });

        // 第二组：十进制 → 度分秒
        var gb2 = new GroupBox { Text = "十进制 → 度分秒", Location = new Point(15, 150), Size = new Size(600, 130) };
        var l5 = new Label { Text = "十进制度（如 31.2357）：", AutoSize = true, Location = new Point(18, 32) };
        txtDec = new TextBox { Location = new Point(18, 52), Width = 200 };
        var l6 = new Label { Text = "方向：", AutoSize = true, Location = new Point(240, 56) };
        cboDir2 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(286, 52), Width = 120 };
        cboDir2.Items.AddRange(new object[] { "北纬 N", "南纬 S", "东经 E", "西经 W" });
        cboDir2.SelectedIndex = 0;
        var btn2 = new Button { Text = "转换", Location = new Point(424, 50), Width = 80 };
        btn2.Click += (s, e) => DecToDms();
        var btnCopy2 = new Button { Text = "复制结果", Location = new Point(18, 92), Width = 100 };
        btnCopy2.Click += (s, e) => CopyText(txtOut2.Text);
        txtOut2 = new TextBox { ReadOnly = true, Location = new Point(130, 92), Width = 440, BackColor = Color.White };
        gb2.Controls.AddRange(new Control[] { l5, txtDec, l6, cboDir2, btn2, btnCopy2, txtOut2 });

        // 第三组：两点距离
        var gb3 = new GroupBox { Text = "两点球面距离（Haversine）", Location = new Point(15, 288), Size = new Size(600, 170) };
        var la = new Label { Text = "点1 纬度：", AutoSize = true, Location = new Point(18, 32) };
        txtLat1 = new TextBox { Location = new Point(92, 28), Width = 130 };
        var lb = new Label { Text = "经度：", AutoSize = true, Location = new Point(240, 32) };
        txtLon1 = new TextBox { Location = new Point(292, 28), Width = 130 };
        var lc = new Label { Text = "点2 纬度：", AutoSize = true, Location = new Point(18, 66) };
        txtLat2 = new TextBox { Location = new Point(92, 62), Width = 130 };
        var ld = new Label { Text = "经度：", AutoSize = true, Location = new Point(240, 66) };
        txtLon2 = new TextBox { Location = new Point(292, 62), Width = 130 };
        var btn3 = new Button { Text = "计算距离", Location = new Point(440, 45), Width = 90 };
        btn3.Click += (s, e) => Distance();
        var btnCopy3 = new Button { Text = "复制结果", Location = new Point(440, 82), Width = 90 };
        btnCopy3.Click += (s, e) => CopyText(lblDist.Text.Replace("两点距离约 ", ""));
        lblDist = new Label { Text = "两点距离约 —", AutoSize = true, Location = new Point(18, 104), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        gb3.Controls.AddRange(new Control[] { la, txtLat1, lb, txtLon1, lc, txtLat2, ld, txtLon2, btn3, btnCopy3, lblDist });

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(20, 466), Size = new Size(590, 22) };

        Controls.AddRange(new Control[] { gb1, gb2, gb3, lblHint });
    }

    private void CopyText(string s)
    {
        if (s == null || s.Length == 0) { lblHint.Text = "没有可复制的结果"; return; }
        try
        {
            Clipboard.SetText(s);
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "已复制";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
    }

    private void DmsToDec()
    {
        lblHint.Text = "";
        double v = (double)numD.Value + (double)numM.Value / 60.0 + (double)numS.Value / 3600.0;
        if (cboDir1.SelectedIndex == 1 || cboDir1.SelectedIndex == 3) v = -v;
        txtOut1.Text = v.ToString("0.000000", CultureInfo.InvariantCulture);
    }

    private void DecToDms()
    {
        lblHint.ForeColor = Color.Firebrick;
        double v;
        if (!double.TryParse(txtDec.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
        {
            lblHint.Text = "请输入合法的十进制度数";
            return;
        }
        if (Math.Abs(v) > 180)
        {
            lblHint.Text = "数值超出范围（纬度 ±90，经度 ±180）";
            return;
        }
        if (v < 0 && cboDir2.SelectedIndex == 0) cboDir2.SelectedIndex = 1;
        double abs = Math.Abs(v);
        int d = (int)Math.Floor(abs);
        double mf = (abs - d) * 60.0;
        int m = (int)Math.Floor(mf);
        double s = Math.Round((mf - m) * 60.0, 1);
        if (s >= 60.0) { s -= 60.0; m++; if (m >= 60) { m -= 60; d++; } }
        txtOut2.Text = d + "° " + m + "′ " + s.ToString("0.0", CultureInfo.InvariantCulture) + "″（" + cboDir2.Text + "）";
        lblHint.Text = "";
    }

    // Haversine 公式，R=6371.0088 km
    private void Distance()
    {
        lblHint.ForeColor = Color.Firebrick;
        double la1, lo1, la2, lo2;
        if (!TryLatLon(txtLat1.Text, txtLon1.Text, out la1, out lo1, "点1")) return;
        if (!TryLatLon(txtLat2.Text, txtLon2.Text, out la2, out lo2, "点2")) return;
        lblHint.Text = "";

        double rad = Math.PI / 180.0;
        double dLat = (la2 - la1) * rad;
        double dLon = (lo2 - lo1) * rad;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(la1 * rad) * Math.Cos(la2 * rad) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        double km = 6371.0088 * c;
        lblDist.Text = "两点距离约 " + km.ToString("0.00", CultureInfo.InvariantCulture) + " 公里（" + (km * 1000).ToString("0") + " 米）";
    }

    private bool TryLatLon(string latS, string lonS, out double lat, out double lon, string tag)
    {
        lat = lon = 0;
        if (!double.TryParse(latS.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lat))
        {
            lblHint.Text = tag + "纬度不合法";
            return false;
        }
        if (!double.TryParse(lonS.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lon))
        {
            lblHint.Text = tag + "经度不合法";
            return false;
        }
        if (Math.Abs(lat) > 90 || Math.Abs(lon) > 180)
        {
            lblHint.Text = tag + "坐标超出范围（纬度 ±90，经度 ±180）";
            return false;
        }
        return true;
    }
}
