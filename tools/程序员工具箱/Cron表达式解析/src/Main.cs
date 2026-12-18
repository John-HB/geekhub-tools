using System;
using System.Collections.Generic;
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
    TextBox txtCron;
    Label lblErr, lblDesc;
    TextBox txtNext;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "Cron表达式解析";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(680, 480);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "5段 Cron 表达式（分 时 日 月 周）：", Left = 24, Top = 28, Width = 240, AutoSize = true };
        txtCron = new TextBox { Left = 264, Top = 24, Width = 160, Text = "30 8 * * 1" };
        txtCron.Font = new Font("Consolas", 11F);

        lblErr = new Label { Left = 24, Top = 62, Width = 620, ForeColor = Color.Red };
        lblDesc = new Label { Left = 24, Top = 92, Width = 620, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkBlue };
        var l2 = new Label { Text = "未来 5 次触发时间：", Left = 24, Top = 130, Width = 160, AutoSize = true };
        txtNext = new TextBox { Left = 24, Top = 154, Width = 620, Height = 280, Multiline = true, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 10F) };

        txtCron.TextChanged += (s, e) => Parse();

        var lHint = new Label { Left = 24, Top = 438, Width = 620, Height = 34, ForeColor = Color.Gray, Text = "支持 * , - / 五种符号；星期 0 或 7 表示周日。示例：*/5 * * * *（每5分钟）、0 0 * * *（每天零点）" };
        Controls.AddRange(new Control[] { l1, txtCron, lblErr, lblDesc, l2, txtNext, lHint });
        Parse();
    }

    // 单字段解析：返回匹配集合（-1 表示全匹配）
    static bool ParseField(string f, int min, int max, out HashSet<int> vals, out bool all, out int step, string fname)
    {
        vals = new HashSet<int>(); all = false; step = 1;
        f = f.Trim();
        if (f.Length == 0) throw new Exception(fname + "字段为空");
        foreach (var part in f.Split(','))
        {
            string p = part.Trim();
            if (p.Length == 0) throw new Exception(fname + "字段含空项");
            int baseMin = min, baseMax = max;
            int s = 1;
            string range = p;
            if (p.Contains("/"))
            {
                var seg = p.Split('/');
                if (seg.Length != 2 || !int.TryParse(seg[1], out s) || s <= 0) throw new Exception(fname + "字段步长非法：" + p);
                range = seg[0];
                step = s;
            }
            int lo, hi;
            if (range == "*")
            {
                // 若带步长且为*，范围为完整区间
                lo = baseMin; hi = baseMax;
                if (p.Contains("/")) all = false; else all = true;
            }
            else if (range.Contains("-"))
            {
                var seg = range.Split('-');
                if (seg.Length != 2 || !int.TryParse(seg[0], out lo) || !int.TryParse(seg[1], out hi)) throw new Exception(fname + "字段区间非法：" + p);
            }
            else
            {
                if (!int.TryParse(range, out lo)) throw new Exception(fname + "字段含非法值：" + p);
                hi = lo;
            }
            if (lo < baseMin || hi > baseMax || lo > hi) throw new Exception(fname + "字段值超出范围 " + min + "-" + max + "：" + p);
            for (int v = lo; v <= hi; v += s) vals.Add(v);
        }
        return true;
    }

    // 星期字段转 DateTime.DayOfWeek 匹配
    static bool MatchDow(HashSet<int> vals, DateTime t)
    {
        int dow = (int)t.DayOfWeek; // 0=周日
        if (vals.Contains(dow) || vals.Contains(7) && dow == 0) return true;
        return vals.Contains(dow);
    }

    void Parse()
    {
        string cron = txtCron.Text.Trim();
        lblErr.Text = ""; lblDesc.Text = ""; txtNext.Text = "";
        if (cron.Length == 0) { return; }
        string[] parts = cron.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5) { lblErr.Text = "需要 5 个字段（分 时 日 月 周），当前 " + parts.Length + " 个"; return; }
        try
        {
            HashSet<int> mm, hh, dd, mo, dw;
            bool allM, allH, allD, allMo, allDw;
            int stepM, stepH, stepD, stepMo, stepDw;
            ParseField(parts[0], 0, 59, out mm, out allM, out stepM, "分钟");
            ParseField(parts[1], 0, 23, out hh, out allH, out stepH, "小时");
            ParseField(parts[2], 1, 31, out dd, out allD, out stepD, "日");
            ParseField(parts[3], 1, 12, out mo, out allMo, out stepMo, "月");
            ParseField(parts[4], 0, 7, out dw, out allDw, out stepDw, "星期");
            // 星期 7 归并为 0（周日）
            if (dw.Contains(7)) dw.Add(0);

            lblDesc.Text = Describe(parts, allM, allH, allD, allMo, allDw, mm, hh, dd, mo, dw, stepM, stepH, stepD, stepMo);

            // 未来 5 次触发：从下一分钟起逐分钟匹配，最多扫 1 年
            var next = new List<DateTime>();
            DateTime t = DateTime.Now.AddMinutes(1);
            t = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
            DateTime limit = t.AddYears(1);
            while (t <= limit && next.Count < 5)
            {
                if (mm.Contains(t.Minute) && hh.Contains(t.Hour) && mo.Contains(t.Month) && dd.Contains(t.Day) && dw.Contains((int)t.DayOfWeek))
                    next.Add(t);
                t = t.AddMinutes(1);
            }
            if (next.Count == 0) txtNext.Text = "未来一年内没有匹配的触发时间（检查日/月/星期组合）。";
            else for (int i = 0; i < next.Count; i++) txtNext.AppendText(string.Format("{0}. {1:yyyy-MM-dd HH:mm:ss}\r\n", i + 1, next[i]));
        }
        catch (Exception ex)
        {
            lblErr.Text = "表达式错误：" + ex.Message;
        }
    }

    string[] WeekNames = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };

    string Describe(string[] parts, bool allM, bool allH, bool allD, bool allMo, bool allDw,
        HashSet<int> mm, HashSet<int> hh, HashSet<int> dd, HashSet<int> mo, HashSet<int> dw,
        int stepM, int stepH, int stepD, int stepMo)
    {
        // 时间部分
        string time;
        if (allM && allH) time = "每小时整点";
        else if (allM) time = "每小时的 " + JoinVals(hh, v => v.ToString()) + " 点";
        else if (allH)
        {
            if (stepM > 1) time = "每小时内每 " + stepM + " 分钟";
            else time = "每小时的第 " + JoinVals(mm) + " 分";
        }
        else time = "每天 " + JoinVals(hh, v => v.ToString("00")) + ":" + JoinVals(mm, v => v.ToString("00"));
        if (stepH > 1 && allM) time = "每 " + stepH + " 小时（第 " + JoinVals(mm) + " 分）";

        // 日期部分
        string date;
        if (allMo && allD && allDw) date = "每天";
        else if (allMo && allD && !allDw) date = "每周" + JoinVals(dw, v => WeekNames[v % 7]);
        else if (allMo && !allD && allDw) date = "每月第 " + JoinVals(dd) + " 天";
        else if (!allMo && allD && allDw) date = "每年 " + JoinVals(mo) + " 月";
        else if (!allMo && !allD) date = "每年 " + JoinVals(mo) + " 月第 " + JoinVals(dd) + " 天";
        else if (stepD > 1) date = "每 " + stepD + " 天";
        else date = "每月第 " + JoinVals(dd) + " 天";
        return "中文描述：" + date + "，" + time;
    }

    string JoinVals(HashSet<int> set) { return JoinVals(set, v => v.ToString()); }
    string JoinVals(HashSet<int> set, Func<int, string> fmt)
    {
        var l = new List<int>(set); l.Sort();
        var a = new string[l.Count];
        for (int i = 0; i < l.Count; i++) a[i] = fmt(l[i]);
        return string.Join("、", a);
    }
}
