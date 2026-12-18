using System;
using System.Collections.Generic;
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
    TextBox names, prefix, suffix, find, replace;
    NumericUpDown start, digits;
    ComboBox ext;
    Label err, stat;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "批量文件名处理预览";
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("文件名列表（每行一个，可含扩展名）", 16, 20, 260, 23));
        names = Kit.TextBox("", 16, 46, 300, true);
        names.Height = 240;
        names.ScrollBars = ScrollBars.Vertical;
        names.TextChanged += (s, e) => Preview();
        Controls.Add(names);
        Controls.Add(Kit.Label("前缀", 336, 46, 40, 23));
        prefix = Kit.TextBox("", 380, 43, 120, false); prefix.TextChanged += (s, e) => Preview(); Controls.Add(prefix);
        Controls.Add(Kit.Label("后缀", 510, 46, 40, 23));
        suffix = Kit.TextBox("", 552, 43, 120, false); suffix.TextChanged += (s, e) => Preview(); Controls.Add(suffix);
        Controls.Add(Kit.Label("查找", 336, 84, 40, 23));
        find = Kit.TextBox("", 380, 81, 120, false); find.TextChanged += (s, e) => Preview(); Controls.Add(find);
        Controls.Add(Kit.Label("替换为", 510, 84, 50, 23));
        replace = Kit.TextBox("", 564, 81, 108, false); replace.TextChanged += (s, e) => Preview(); Controls.Add(replace);
        Controls.Add(Kit.Label("序号起始", 336, 122, 66, 23));
        start = Kit.Number(1m, 0, 99999, 0, 404, 119, 70); start.ValueChanged += (s, e) => Preview(); Controls.Add(start);
        Controls.Add(Kit.Label("位数", 484, 122, 40, 23));
        digits = Kit.Number(3m, 1, 8, 0, 526, 119, 60); digits.ValueChanged += (s, e) => Preview(); Controls.Add(digits);
        Controls.Add(Kit.Label("输出扩展名", 596, 122, 76, 23));
        ext = Kit.ComboBox(new string[] { "保持不变", ".jpg", ".png", ".mp4", ".txt", ".mp3" }, 676, 119, 110);
        ext.SelectedIndexChanged += (s, e) => Preview();
        Controls.Add(ext);
        err = Kit.ErrorLabel(336, 156, 648); Controls.Add(err);
        Controls.Add(Kit.Button("刷新预览", 336, 184, 100, (s, e) => Preview()));
        Controls.Add(Kit.Button("复制新文件名", 446, 184, 120, Copy));
        Controls.Add(Kit.Button("导出 CSV", 576, 184, 100, (s, e) => Kit.ExportGrid(grid, "文件名对照.csv")));
        stat = Kit.Label("", 336, 218, 648, 64); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 296, 968, 350, "序号", "原文件名", "新文件名");
        Controls.Add(grid);
        Label tip = Kit.Label("说明：本工具只做重命名方案预览，不会改动磁盘文件；确认无误后把「新文件名」列复制到资源管理器重命名工具或脚本执行。", 16, 654, 968, 24);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        Preview();
    }

    void Preview()
    {
        Kit.SetError(err, "");
        grid.Rows.Clear();
        string[] lines = names.Text.Replace("\r\n", "\n").Split('\n');
        List<string> list = new List<string>();
        foreach (string l in lines) if (l.Trim().Length > 0) list.Add(l.Trim());
        if (list.Count == 0) { stat.Text = "请在上方粘贴文件名，每行一个。"; return; }
        int dup = 0;
        Dictionary<string, int> seen = new Dictionary<string, int>();
        int pad = (int)digits.Value;
        int idx = 0;
        foreach (string f in list)
        {
            string stem = f;
            string oldExt = "";
            int dot = f.LastIndexOf('.');
            if (dot > 0) { stem = f.Substring(0, dot); oldExt = f.Substring(dot); }
            string body = stem;
            if (find.Text.Length > 0) body = body.Replace(find.Text, replace.Text);
            string num = ((int)start.Value + idx).ToString().PadLeft(pad, '0');
            string ne = prefix.Text + body + suffix.Text + num;
            string e2 = ext.SelectedIndex <= 0 ? oldExt : ext.SelectedItem.ToString();
            string final = ne + e2;
            if (seen.ContainsKey(final)) { dup++; seen[final]++; } else seen[final] = 1;
            Kit.GridRow(grid, (idx + 1).ToString(), f, final);
            idx++;
        }
        stat.Text = "共 " + list.Count + " 个文件；规则：前缀 +（替换后的原名）+ 后缀 + 序号（" + pad + " 位，从 " + ((int)start.Value) + " 起）+ 扩展名。";
        if (dup > 0) Kit.SetError(err, "有 " + dup + " 个新文件名重复，请调整前缀/序号位数后再导出。");
    }

    void Copy(object sender, EventArgs e)
    {
        if (grid.Rows.Count == 0) { Kit.SetError(err, "没有可复制的结果。"); return; }
        StringBuilder sb = new StringBuilder();
        foreach (DataGridViewRow r in grid.Rows) sb.AppendLine(r.Cells[2].Value == null ? "" : r.Cells[2].Value.ToString());
        Clipboard.SetText(sb.ToString());
        Kit.SetError(err, "已复制 " + grid.Rows.Count + " 个新文件名到剪贴板。");
    }
}
