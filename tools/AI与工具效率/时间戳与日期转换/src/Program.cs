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
    TextBox tsBox, dtBox;
    NumericUpDown tz;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "时间戳与日期转换";
        Font = Kit.UiFont;
        ClientSize = new Size(860, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("时间戳(秒或毫秒)", 20, 22, 120, 23));
        tsBox = Kit.TextBox("", 144, 19, 200, false); Controls.Add(tsBox);
        Controls.Add(Kit.Label("时区", 356, 22, 40, 23));
        tz = Kit.Number(8m, -12, 14, 0, 398, 19, 60); Controls.Add(tz);
        Controls.Add(Kit.Button("时间戳→日期", 470, 17, 120, TsToDate));
        Controls.Add(Kit.Button("现在", 600, 17, 80, Now));
        Controls.Add(Kit.Label("日期时间", 20, 60, 70, 23));
        dtBox = Kit.TextBox(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), 92, 57, 200, false); Controls.Add(dtBox);
        Controls.Add(Kit.Button("日期→时间戳", 306, 55, 120, DateToTs));
        err = Kit.ErrorLabel(20, 94, 820); Controls.Add(err);
        res = Kit.Label("", 20, 124, 820, 32);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 164, 820, true);
        detail.Height = 436;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Now(null, null);
    }

    void Now(object sender, EventArgs e)
    {
        tsBox.Text = ((long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds).ToString();
        dtBox.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        TsToDate(null, null);
    }

    void TsToDate(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string s = tsBox.Text.Trim();
        long v;
        if (!long.TryParse(s, out v)) { Kit.SetError(err, "时间戳必须是整数（秒或毫秒）。"); return; }
        bool ms = s.Length >= 13;
        DateTime utc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        if (ms) utc = utc.AddMilliseconds(v); else utc = utc.AddSeconds(v);
        if (utc.Year < 1970 || utc.Year > 2200) { Kit.SetError(err, "时间戳超出可换算范围（1970–2200）。"); return; }
        DateTime local = utc.AddHours((double)tz.Value);
        res.Text = "本地时间 " + local.ToString("yyyy-MM-dd HH:mm:ss") + "（UTC" + (((double)tz.Value) >= 0 ? "+" : "") + ((int)tz.Value) + "）";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、换算结果");
        sb.AppendLine("  输入 " + v + (ms ? "（按毫秒解析）" : "（按秒解析）"));
        sb.AppendLine("  UTC 时间   " + utc.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("  指定时区   " + local.ToString("yyyy-MM-dd HH:mm:ss") + "  （UTC" + (((double)tz.Value) >= 0 ? "+" : "") + ((int)tz.Value) + "）");
        sb.AppendLine("  本机时间   " + utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("  日期部分   " + local.ToString("yyyy-MM-dd") + "，星期" + Week(local.DayOfWeek));
        sb.AppendLine("  秒级戳     " + ((long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds));
        sb.AppendLine("  毫秒戳     " + ((long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds));
        sb.AppendLine("  ISO 8601   " + utc.ToString("yyyy-MM-ddTHH:mm:ssZ"));
        sb.AppendLine();
        sb.AppendLine("二、相对时间");
        TimeSpan d = DateTime.UtcNow - utc;
        sb.AppendLine("  距现在 " + Describe(d));
        sb.AppendLine();
        sb.AppendLine("三、常见坑");
        sb.AppendLine("  · 10 位是秒、13 位是毫秒，混用会差 1000 倍；");
        sb.AppendLine("  · 后端存 UTC、前端显示本地时区，别在数据库里存本地时间；");
        sb.AppendLine("  · 夏令时地区一天可能是 23 或 25 小时，跨时区排期要按 UTC 计算；");
        sb.AppendLine("  · Excel 里 1900 年起点与 Unix 起点不同，导入导出需转换。");
        detail.Text = sb.ToString();
    }

    void DateToTs(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        DateTime dt;
        if (!DateTime.TryParse(dtBox.Text.Trim(), out dt)) { Kit.SetError(err, "日期格式无法识别，示例：2026-11-27 18:30:00"); return; }
        DateTime utc = dt.AddHours(-(double)tz.Value);
        long sec = (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        tsBox.Text = sec.ToString();
        TsToDate(null, null);
    }

    static string Week(DayOfWeek d)
    {
        string[] w = new string[] { "日", "一", "二", "三", "四", "五", "六" };
        return w[(int)d];
    }

    static string Describe(TimeSpan d)
    {
        double s = Math.Abs(d.TotalSeconds);
        string dir = d.TotalSeconds >= 0 ? "前" : "后";
        if (s < 60) return ((int)s) + " 秒" + dir;
        if (s < 3600) return ((int)(s / 60)) + " 分钟" + dir;
        if (s < 86400) return ((int)(s / 3600)) + " 小时" + dir;
        return ((int)(s / 86400)) + " 天" + dir;
    }
}
