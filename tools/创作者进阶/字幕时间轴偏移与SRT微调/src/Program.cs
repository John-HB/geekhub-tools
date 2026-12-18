using System;
using System.Drawing;
using System.Text;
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
    TextBox input, output;
    NumericUpDown offset;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "字幕时间轴偏移与SRT微调";
        Font = Kit.UiFont;
        ClientSize = new Size(980, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("偏移量 (秒，可负)", 16, 20, 120, 23));
        offset = Kit.Number(0m, -600, 600, 2, 140, 17, 80); Controls.Add(offset);
        Controls.Add(Kit.Button("应用偏移", 236, 15, 100, Shift));
        Controls.Add(Kit.Button("整体压缩 5%", 346, 15, 110, Compress));
        Controls.Add(Kit.Button("清理空块与重编号", 466, 15, 140, Clean));
        Controls.Add(Kit.Button("复制结果", 616, 15, 100, Copy));
        Controls.Add(Kit.Button("导出 SRT", 726, 15, 100, Save));
        err = Kit.ErrorLabel(16, 50, 940); Controls.Add(err);
        Controls.Add(Kit.Label("原始字幕（粘贴 SRT）", 16, 80, 160, 23));
        input = Kit.TextBox("", 16, 106, 470, true);
        input.Height = 520;
        input.ScrollBars = ScrollBars.Vertical;
        input.TextChanged += (s, e) => Parse(true);
        Controls.Add(input);
        Controls.Add(Kit.Label("处理结果", 500, 80, 100, 23));
        stat = Kit.Label("", 586, 80, 370, 23); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        output = Kit.TextBox("", 500, 106, 464, true);
        output.Height = 520;
        output.ScrollBars = ScrollBars.Vertical;
        output.ReadOnly = true;
        Controls.Add(output);
        Parse(true);
    }

    void Shift(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double d = (double)offset.Value;
        Parse(false);
        if (output.Text.Length == 0) { Kit.SetError(err, "请先粘贴 SRT 字幕。"); return; }
        output.Text = Apply(output.Text, d, 1.0);
        stat.Text = "已整体偏移 " + d.ToString("0.00") + " 秒";
    }

    void Compress(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        Parse(false);
        if (output.Text.Length == 0) { Kit.SetError(err, "请先粘贴 SRT 字幕。"); return; }
        output.Text = Apply(output.Text, 0, 0.95);
        stat.Text = "已按 95% 压缩时间轴（对白更紧凑）";
    }

    void Copy(object sender, EventArgs e)
    {
        if (output.Text.Length == 0) return;
        Clipboard.SetText(output.Text);
        stat.Text = "结果已复制到剪贴板";
    }

    void Save(object sender, EventArgs e)
    {
        if (output.Text.Length == 0) { Kit.SetError(err, "没有可导出的内容。"); return; }
        SaveFileDialog dlg = new SaveFileDialog();
        dlg.Filter = "SRT 字幕|*.srt|文本文件|*.txt";
        dlg.FileName = "adjusted.srt";
        if (dlg.ShowDialog() != DialogResult.OK) return;
        System.IO.File.WriteAllText(dlg.FileName, output.Text, new UTF8Encoding(false));
        stat.Text = "已导出：" + dlg.FileName;
    }

    void Clean(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        Parse(false);
        if (output.Text.Length == 0) { Kit.SetError(err, "请先粘贴 SRT 字幕。"); return; }
        output.Text = Renumber(Apply(output.Text, 0, 1.0));
        stat.Text = "已清理空块并重新编号";
    }

    void Parse(bool keep)
    {
        string src = input.Text;
        if (src.Trim().Length == 0) { if (!keep) output.Text = ""; stat.Text = ""; return; }
        string[] blocks = src.Replace("\r\n", "\n").Split(new string[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        int ok = 0, bad = 0;
        foreach (string b in blocks)
        {
            string[] lines = b.Split('\n');
            bool hasTime = false;
            foreach (string l in lines) if (l.IndexOf("-->") > 0 && l.IndexOf(':') >= 0) hasTime = true;
            if (hasTime) ok++; else bad++;
        }
        stat.Text = "识别 " + ok + " 条字幕块" + (bad > 0 ? "，忽略 " + bad + " 个无时间码块" : "");
        if (!keep) return;
        output.Text = Normalize(src);
    }

    static string Normalize(string src)
    {
        StringBuilder sb = new StringBuilder();
        string[] blocks = src.Replace("\r\n", "\n").Split(new string[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        int idx = 1;
        foreach (string b in blocks)
        {
            string[] lines = b.Trim('\n').Split('\n');
            int tIdx = -1;
            for (int i = 0; i < lines.Length; i++) if (lines[i].IndexOf("-->") > 0) { tIdx = i; break; }
            if (tIdx < 0) continue;
            string tl = lines[tIdx].Replace(" ", "");
            string[] parts = tl.Split(new string[] { "-->" }, StringSplitOptions.None);
            if (parts.Length != 2) continue;
            double a = ToSec(parts[0]), z = ToSec(parts[1]);
            if (z <= a) continue;
            StringBuilder text = new StringBuilder();
            for (int i = tIdx + 1; i < lines.Length; i++) { if (text.Length > 0) text.Append("\n"); text.Append(lines[i].Trim()); }
            if (text.Length == 0) continue;
            sb.Append(idx.ToString()).Append("\n");
            sb.Append(ToTime(a)).Append(" --> ").Append(ToTime(z)).Append("\n");
            sb.Append(text.ToString()).Append("\n\n");
            idx++;
        }
        return sb.ToString();
    }

    static string Apply(string srt, double shiftSec, double scale)
    {
        StringBuilder sb = new StringBuilder();
        string[] blocks = srt.Replace("\r\n", "\n").Split(new string[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
        int idx = 1;
        foreach (string b in blocks)
        {
            string[] lines = b.Trim('\n').Split('\n');
            int tIdx = -1;
            for (int i = 0; i < lines.Length; i++) if (lines[i].IndexOf("-->") > 0) { tIdx = i; break; }
            if (tIdx < 0) continue;
            string[] parts = lines[tIdx].Replace(" ", "").Split(new string[] { "-->" }, StringSplitOptions.None);
            if (parts.Length != 2) continue;
            double a = ToSec(parts[0]) * scale + shiftSec;
            double z = ToSec(parts[1]) * scale + shiftSec;
            if (a < 0) a = 0;
            if (z <= a) z = a + 0.5;
            StringBuilder text = new StringBuilder();
            for (int i = tIdx + 1; i < lines.Length; i++) { if (text.Length > 0) text.Append("\n"); text.Append(lines[i].Trim()); }
            sb.Append(idx.ToString()).Append("\n");
            sb.Append(ToTime(a)).Append(" --> ").Append(ToTime(z)).Append("\n");
            sb.Append(text.ToString()).Append("\n\n");
            idx++;
        }
        return sb.ToString();
    }

    static string Renumber(string srt)
    {
        return Normalize(srt);
    }

    static double ToSec(string t)
    {
        t = t.Trim().Replace(',', '.');
        string[] p = t.Split(':');
        double h = 0, m = 0, s = 0;
        if (p.Length == 3) { double.TryParse(p[0], out h); double.TryParse(p[1], out m); double.TryParse(p[2], out s); }
        else if (p.Length == 2) { double.TryParse(p[0], out m); double.TryParse(p[1], out s); }
        else double.TryParse(t, out s);
        return h * 3600 + m * 60 + s;
    }

    static string ToTime(double sec)
    {
        if (sec < 0) sec = 0;
        int ms = (int)Math.Round(sec * 1000);
        int h = ms / 3600000;
        ms -= h * 3600000;
        int m = ms / 60000;
        ms -= m * 60000;
        int s = ms / 1000;
        ms -= s * 1000;
        return h.ToString("00") + ":" + m.ToString("00") + ":" + s.ToString("00") + "," + ms.ToString("000");
    }
}
