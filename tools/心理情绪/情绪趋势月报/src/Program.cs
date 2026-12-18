using System;
using System.Collections.Generic;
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
    const string Tool = "情绪趋势月报";
    ComboBox month;
    Label err;
    TextBox res;
    BarPanel bars;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(940, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("统计月份", 16, 20, 70, 23));
        month = Kit.ComboBox(null, 90, 17, 160);
        month.SelectedIndexChanged += (s, e) => Build();
        Controls.Add(month);
        Controls.Add(Kit.Label("数据来源：情绪日记本（同一台电脑上的记录）", 266, 20, 400, 23));
        err = Kit.ErrorLabel(16, 50, 700); Controls.Add(err);
        Controls.Add(Kit.Button("刷新", 470, 16, 80, (s, e) => Reload()));
        res = Kit.TextBox("", 16, 84, 520, true);
        res.Height = 540;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
        Controls.Add(Kit.Label("各情绪出现次数", 556, 84, 300, 23));
        bars = new BarPanel();
        bars.Location = new Point(556, 112);
        bars.Size = new Size(368, 512);
        bars.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        bars.BarColor = Color.MediumPurple;
        Controls.Add(bars);
        Reload();
    }

    readonly List<string[]> rows = new List<string[]>();

    void Reload()
    {
        Kit.SetError(err, "");
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv("情绪日记", "mood.csv")) if (r.Length >= 5) rows.Add(r);
        SortedSet<string> months = new SortedSet<string>();
        foreach (string[] r in rows)
        {
            if (r[0].Length >= 7) months.Add(r[0].Substring(0, 7));
        }
        string keep = month.SelectedItem == null ? "" : month.SelectedItem.ToString();
        month.Items.Clear();
        foreach (string m in months) month.Items.Add(m);
        if (month.Items.Count == 0) { res.Text = "还没有情绪日记记录。请先在「情绪日记」中记录几条，再回到这里查看月报。"; bars.Values.Clear(); bars.Labels.Clear(); bars.Invalidate(); return; }
        month.SelectedItem = month.Items.Contains(keep) ? keep : month.Items[month.Items.Count - 1];
    }

    void Build()
    {
        if (month.SelectedItem == null) return;
        string m = month.SelectedItem.ToString();
        List<string[]> pick = new List<string[]>();
        foreach (string[] r in rows) if (r[0].StartsWith(m)) pick.Add(r);
        if (pick.Count == 0) { res.Text = "该月没有记录。"; return; }
        Dictionary<string, int> cnt = new Dictionary<string, int>();
        double sum = 0; int n = 0;
        double max = 0, min = 11;
        foreach (string[] r in pick)
        {
            if (!cnt.ContainsKey(r[1])) cnt[r[1]] = 0;
            cnt[r[1]]++;
            double v;
            if (double.TryParse(r[2], out v)) { sum += v; n++; if (v > max) max = v; if (v < min) min = v; }
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("【" + m + " 情绪月报】");
        sb.AppendLine("记录天数：" + pick.Count + " 天，平均强度 " + (n > 0 ? (sum / n).ToString("0.0") : "—") +
            (n > 0 ? "，波动区间 " + min.ToString("0") + "-" + max.ToString("0") : ""));
        sb.AppendLine();
        sb.AppendLine("情绪分布：");
        List<string> keys = new List<string>(cnt.Keys);
        List<int> vals = new List<int>();
        foreach (string k in keys) vals.Add(cnt[k]);
        // 按次数降序显示
        for (int i = 0; i < keys.Count; i++)
            for (int j = i + 1; j < keys.Count; j++)
                if (vals[j] > vals[i]) { int t = vals[i]; vals[i] = vals[j]; vals[j] = t; string s = keys[i]; keys[i] = keys[j]; keys[j] = s; }
        for (int i = 0; i < keys.Count; i++) sb.AppendLine("  " + keys[i] + "：" + vals[i] + " 次（" + (vals[i] * 100.0 / pick.Count).ToString("0") + "%）");
        sb.AppendLine();
        sb.AppendLine("近期五天记录：");
        int shown = 0;
        for (int i = pick.Count - 1; i >= 0 && shown < 5; i--, shown++)
            sb.AppendLine("  " + pick[i][0] + " " + pick[i][1] + "(" + pick[i][2] + ") " + (pick[i][3].Length > 24 ? pick[i][3].Substring(0, 24) + "…" : pick[i][3]));
        sb.AppendLine();
        sb.AppendLine("小结提示：若高强度负面情绪（焦虑/低落/烦躁且强度≥7）在当月出现 5 次以上，建议调整作息并考虑与信任的人聊聊；持续两周以上影响生活时，寻求专业支持。");
        res.Text = sb.ToString();
        bars.Labels.Clear(); bars.Values.Clear();
        for (int i = 0; i < keys.Count; i++) { bars.Labels.Add(keys[i]); bars.Values.Add(vals[i]); }
        bars.Invalidate();
    }
}
