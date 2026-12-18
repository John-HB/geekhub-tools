using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 日出日落计算：NOAA 简化算法，输出日出/日落/昼长（近似 ±2 分钟）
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
    private TextBox txtLat, txtLon;
    private DateTimePicker dtp;
    private ComboBox cboTz;
    private Label lblRise, lblSet, lblLen, lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "日出日落计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(600, 480);
        Size = new Size(620, 500);

        var gb1 = new GroupBox { Text = "地点与日期", Location = new Point(15, 12), Size = new Size(580, 120) };
        var l1 = new Label { Text = "纬度（-90~90）：", AutoSize = true, Location = new Point(18, 32) };
        txtLat = new TextBox { Location = new Point(130, 28), Width = 110, Text = "39.9042" };
        var l2 = new Label { Text = "经度（-180~180）：", AutoSize = true, Location = new Point(270, 32) };
        txtLon = new TextBox { Location = new Point(392, 28), Width = 110, Text = "116.4074" };
        var l3 = new Label { Text = "日期：", AutoSize = true, Location = new Point(18, 68) };
        dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(130, 64), Width = 110 };
        var l4 = new Label { Text = "时区（UTC±）：", AutoSize = true, Location = new Point(270, 68) };
        cboTz = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(372, 64), Width = 80 };
        for (int i = -12; i <= 14; i++) cboTz.Items.Add(i.ToString("+0;-0"));
        cboTz.SelectedIndex = 20; // 默认 UTC+8（-12..14 共 27 项，+8 在索引 20）

        // 常用城市快捷填充
        var lblCity = new Label { Text = "常用城市：", AutoSize = true, Location = new Point(18, 96) };
        var flow = new FlowLayoutPanel { Location = new Point(95, 90), Size = new Size(400, 28), Anchor = AnchorStyles.Left };
        var cities = new[] { "北京|39.9042|116.4074", "上海|31.2304|121.4737", "广州|23.1291|113.2644", "成都|30.5728|104.0668", "拉萨|29.6520|91.1721", "乌鲁木齐|43.8256|87.6168" };
        foreach (var c in cities)
        {
            var parts = c.Split('|');
            var b = new Button { Text = parts[0], Width = 62, Height = 25, Tag = parts };
            b.Click += (s, e) =>
            {
                var p = (string[])((Button)s).Tag;
                txtLat.Text = p[1];
                txtLon.Text = p[2];
            };
            flow.Controls.Add(b);
        }
        var btn = new Button { Text = "计 算", Location = new Point(470, 62), Width = 90 };
        btn.Click += (s, e) => Calc();
        gb1.Controls.AddRange(new Control[] { l1, txtLat, l2, txtLon, l3, dtp, l4, cboTz, lblCity, flow, btn });

        var gb2 = new GroupBox { Text = "结果（当地时间）", Location = new Point(15, 140), Size = new Size(580, 150) };
        lblRise = ResultLabel(new Point(18, 34));
        lblSet = ResultLabel(new Point(18, 68));
        lblLen = ResultLabel(new Point(18, 102));
        gb2.Controls.AddRange(new Control[] { lblRise, lblSet, lblLen });

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(20, 300), Size = new Size(560, 40) };
        var lblNote = new Label
        {
            Text = "采用 NOAA 简化算法，结果为近似值（约 ±2 分钟），未考虑海拔与大气折射细节。\r\n极圈附近可能出现极昼 / 极夜，届时会给出提示。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(20, 344),
            Size = new Size(560, 50)
        };

        Controls.AddRange(new Control[] { gb1, gb2, lblHint, lblNote });
    }

    private static Label ResultLabel(Point p)
    {
        return new Label { Text = "", AutoSize = true, Location = p, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
    }

    private static int DayOfYear(DateTime d)
    {
        return d.DayOfYear;
    }

    private static string FmtTime(double minutes)
    {
        int t = (int)Math.Round(minutes);
        int wrap = ((t % 1440) + 1440) % 1440;
        return (wrap / 60).ToString("00") + ":" + (wrap % 60).ToString("00") + (t < 0 || t >= 1440 ? "（±1 天）" : "");
    }

    private void Calc()
    {
        lblHint.ForeColor = Color.Firebrick;
        double lat, lon;
        if (!double.TryParse(txtLat.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lat) || Math.Abs(lat) > 90)
        {
            lblHint.Text = "纬度不合法（±90 以内）";
            return;
        }
        if (!double.TryParse(txtLon.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lon) || Math.Abs(lon) > 180)
        {
            lblHint.Text = "经度不合法（±180 以内）";
            return;
        }
        lblHint.Text = "";
        int tz = cboTz.SelectedIndex - 12; // 项序 0..26 对应 -12..+14

        // NOAA 简化算法
        int doy = DayOfYear(dtp.Value.Date);
        double gamma = 2 * Math.PI / 365.0 * (doy - 1 + 0.5);
        double eqtime = 229.18 * (0.000075 + 0.001868 * Math.Cos(gamma) - 0.032077 * Math.Sin(gamma)
                                  - 0.014615 * Math.Cos(2 * gamma) - 0.040849 * Math.Sin(2 * gamma));
        double decl = 0.006918 - 0.399912 * Math.Cos(gamma) + 0.070257 * Math.Sin(gamma)
                      - 0.006758 * Math.Cos(2 * gamma) + 0.000907 * Math.Sin(2 * gamma)
                      - 0.002697 * Math.Cos(3 * gamma) + 0.00148 * Math.Sin(3 * gamma);

        double latR = lat * Math.PI / 180.0;
        double cosArg = Math.Cos(1.5853) / (Math.Cos(latR) * Math.Cos(decl)) - Math.Tan(latR) * Math.Tan(decl); // 90.833° 折射修正
        if (cosArg > 1)
        {
            lblRise.Text = "日出：—（极夜，太阳不升起）";
            lblSet.Text = "日落：—（极夜）";
            lblLen.Text = "昼长：0 小时 0 分钟";
            return;
        }
        if (cosArg < -1)
        {
            lblRise.Text = "日出：—（极昼，太阳不落下）";
            lblSet.Text = "日落：—（极昼）";
            lblLen.Text = "昼长：24 小时 0 分钟";
            return;
        }
        double haDeg = Math.Acos(cosArg) * 180.0 / Math.PI;

        double sunriseUtc = 720 - 4 * (lon + haDeg) - eqtime;
        double sunsetUtc = 720 - 4 * (lon - haDeg) - eqtime;
        double sunrise = sunriseUtc + tz * 60;
        double sunset = sunsetUtc + tz * 60;
        double lenMin = Math.Max(0, sunsetUtc - sunriseUtc);

        lblRise.Text = "日出：" + FmtTime(sunrise);
        lblSet.Text = "日落：" + FmtTime(sunset);
        int len = (int)Math.Round(lenMin);
        lblLen.Text = "昼长：" + (len / 60) + " 小时 " + len % 60 + " 分钟";
    }
}
