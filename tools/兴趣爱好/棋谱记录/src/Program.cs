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
    TextBox red, black, note, title, q;
    DataGridView grid;
    Label err, count;
    readonly List<string[]> rows = new List<string[]>();

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "棋谱记录";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("对局名称", 16, 20, 66, 23));
        title = Kit.TextBox("", 86, 17, 300, false); Controls.Add(title);
        Controls.Add(Kit.Label("红方着法", 16, 58, 70, 23));
        red = Kit.TextBox("", 90, 55, 300, false); Controls.Add(red);
        Controls.Add(Kit.Label("黑方着法", 406, 58, 70, 23));
        black = Kit.TextBox("", 480, 55, 200, false); Controls.Add(black);
        Controls.Add(Kit.Label("备注", 696, 58, 40, 23));
        note = Kit.TextBox("", 740, 55, 144, false); Controls.Add(note);
        err = Kit.ErrorLabel(16, 90, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加一回合", 16, 118, 110, Add));
        Controls.Add(Kit.Button("删除末回合", 136, 118, 110, Delete));
        Controls.Add(Kit.Button("复制棋谱", 256, 118, 100, Copy));
        q = Kit.TextBox("", 660, 121, 224, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        count = Kit.Label("", 16, 154, 860, 23); count.ForeColor = Color.DimGray; Controls.Add(count);
        grid = Kit.Grid(16, 182, 868, 460, "回合", "红方", "黑方", "备注");
        Controls.Add(grid);
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int n = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            string[] r = rows[i];
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, (i + 1).ToString(), r[0], r[1], r[2]);
            n++;
        }
        count.Text = "共 " + rows.Count + " 回合" + (key.Length > 0 ? "，命中 " + n + " 条" : "");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (red.Text.Trim().Length == 0 && black.Text.Trim().Length == 0) { Kit.SetError(err, "至少填写一步着法。"); return; }
        rows.Add(new string[] { red.Text.Trim(), black.Text.Trim(), note.Text.Trim() });
        red.Text = ""; black.Text = ""; note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (rows.Count == 0) { Kit.SetError(err, "还没有记录。"); return; }
        if (!Kit.DeleteConfirm("最后一回合")) return;
        rows.RemoveAt(rows.Count - 1);
        Refresh1();
    }

    void Copy(object sender, EventArgs e)
    {
        if (rows.Count == 0) { Kit.SetError(err, "还没有可复制的棋谱。"); return; }
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("《" + (title.Text.Trim().Length == 0 ? "未命名对局" : title.Text.Trim()) + "》");
        for (int i = 0; i < rows.Count; i++)
        {
            sb.Append((i + 1) + ". " + rows[i][0]);
            if (rows[i][1].Length > 0) sb.Append("  " + rows[i][1]);
            if (rows[i][2].Length > 0) sb.Append("   （" + rows[i][2] + "）");
            sb.AppendLine();
        }
        try { Clipboard.SetText(sb.ToString()); Kit.Info("棋谱已复制到剪贴板。"); }
        catch (Exception ex) { Kit.Error("复制失败：" + ex.Message); }
    }
}
