using System;
using System.Drawing;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    NumericUpDown lat;
    DateTimePicker day;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "天文观测计划";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("观测地纬度 (°N)", 20, 22, 100, 23));
        lat = Kit.Number(37.5m, -60, 70, 1, 124, 19, 90); Controls.Add(lat);
        Controls.Add(Kit.Label("观测日期", 230, 22, 70, 23));
        day = Kit.DatePicker(DateTime.Today, 304, 19, 130); Controls.Add(day);
        err = Kit.ErrorLabel(20, 56, 780); Controls.Add(err);
        Controls.Add(Kit.Button("生成观测计划", 20, 84, 130, Calc));
        res = Kit.Label("", 20, 124, 780, 30);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 162, 780, true);
        detail.Height = 456;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double phi = (double)lat.Value * Math.PI / 180.0;
        DateTime d = day.Value.Date;
        int n = d.DayOfYear;
        double declDeg = 23.44 * Math.Sin(2 * Math.PI * (284 + n) / 365.0);
        double decl = declDeg * Math.PI / 180.0;
        double cosH = -Math.Tan(phi) * Math.Tan(decl);
        string rise, set, dayLen;
        double hours = 0;
        if (cosH >= 1) { rise = "极夜"; set = "极夜"; dayLen = "0 小时"; }
        else if (cosH <= -1) { rise = "极昼"; set = "极昼"; dayLen = "24 小时"; }
        else
        {
            double h = Math.Acos(cosH) * 180 / Math.PI;
            hours = h * 2 / 15.0;
            double sunrise = 12 - hours / 2;
            double sunset = 12 + hours / 2;
            rise = Fmt(sunrise);
            set = Fmt(sunset);
            dayLen = hours.ToString("0.0") + " 小时";
        }
        DateTime refNew = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
        double cycles = ((d - refNew.Date).TotalDays) / 29.530588853;
        double frac = cycles - Math.Floor(cycles);
        double illum = (1 - Math.Cos(2 * Math.PI * frac)) / 2 * 100;
        string moon = frac < 0.06 || frac > 0.94 ? "新月" : frac < 0.19 ? "蛾眉月" : frac < 0.31 ? "上弦月" : frac < 0.44 ? "盈凸月" :
            frac < 0.56 ? "满月" : frac < 0.69 ? "亏凸月" : frac < 0.81 ? "下弦月" : "残月";
        res.Text = d.ToString("yyyy-MM-dd") + "  日出 " + rise + "  日落 " + set + "  月相 " + moon + "（亮面 " + illum.ToString("0") + "%）";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、太阳与月相");
        sb.AppendLine("  太阳赤纬约 " + declDeg.ToString("0.0") + "°，昼长 " + dayLen + "。");
        sb.AppendLine("  日出约 " + rise + "，日落约 " + set + "（按当地平太阳时估算，未计入经度与时区修正，实际以本地天文年历为准）。");
        sb.AppendLine("  月相：" + moon + "，亮面占比约 " + illum.ToString("0") + "%。");
        sb.AppendLine();
        sb.AppendLine("二、观测窗口");
        double astroStart = 0, astroEnd = 0;
        if (cosH < 1 && cosH > -1)
        {
            astroEnd = 12 - hours / 2 - 1.5;
            astroStart = 12 + hours / 2 + 1.5;
            sb.AppendLine("  天文暗夜约 " + Fmt(astroStart < 12 ? astroStart + 24 : astroStart) + " 至 次日 " + Fmt(astroEnd) + "（日落/日出后各扣 1.5 小时暮光）。");
        }
        else sb.AppendLine("  该纬度当日为极昼或极夜，不适合常规深空观测。");
        sb.AppendLine("  月光影响：" + (illum > 60 ? "亮面超过 60%，深空天体对比度下降明显，建议主攻月球、行星与双星，或用窄带滤镜。" :
            (illum > 25 ? "中等月光，深空可拍但需避开月亮方向，优先亮天体。" : "月光干扰小，适合深空天体与银河。")));
        sb.AppendLine();
        sb.AppendLine("三、当月推荐目标");
        int m = d.Month;
        sb.AppendLine("  春季（3-5 月）：狮子座星系群（M65/M66/NGC3628）、M51 涡状星系、M44 蜂巢星团");
        sb.AppendLine("  夏季（6-8 月）：M8 礁湖星云、M20 三叶星云、M13 武仙球状星团、M57 环状星云、银河中心");
        sb.AppendLine("  秋季（9-11 月）：M31 仙女座星系、M33 三角座星系、M45 昴星团、M27 哑铃星云");
        sb.AppendLine("  冬季（12-2 月）：M42 猎户座大星云、M45、M1 蟹状星云、M35 双子星团");
        sb.AppendLine("  当前月份（" + m + " 月）优先：" + (m >= 3 && m <= 5 ? "春季目标" : m >= 6 && m <= 8 ? "夏季目标" : m >= 9 && m <= 11 ? "秋季目标" : "冬季目标") + "。");
        sb.AppendLine();
        sb.AppendLine("四、准备清单");
        sb.AppendLine("  · 出发前查看云量预报与光污染地图，避开城市方向；");
        sb.AppendLine("  · 带红光头灯、星图/手机星图应用、备用电池与保暖层；");
        sb.AppendLine("  · 望远镜/双筒提前 30 分钟出屋适应温差，避免结露；");
        sb.AppendLine("  · 深空拍摄建议 20 张以上叠加，赤道仪对极轴后开始。");
        detail.Text = sb.ToString();
    }

    static string Fmt(double hour)
    {
        int h = (int)Math.Floor(hour);
        int m = (int)Math.Round((hour - h) * 60);
        if (m == 60) { h++; m = 0; }
        h = ((h % 24) + 24) % 24;
        return h.ToString("00") + ":" + m.ToString("00");
    }
}
