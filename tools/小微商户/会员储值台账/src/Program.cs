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
    const string Tool = "会员储值台账";
    const string File = "member.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox phone, nm, q, note, amt;
    ComboBox op;
    DataGridView grid;
    Label err, stat;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("手机号", 16, 20, 50, 23));
        phone = Kit.TextBox("", 68, 17, 150, false); Controls.Add(phone);
        Controls.Add(Kit.Label("会员姓名", 228, 20, 66, 23));
        nm = Kit.TextBox("", 296, 17, 140, false); Controls.Add(nm);
        Controls.Add(Kit.Label("操作", 446, 20, 40, 23));
        op = Kit.ComboBox(new string[] { "充值", "消费" }, 488, 17, 90); Controls.Add(op);
        Controls.Add(Kit.Label("金额", 588, 20, 40, 23));
        amt = Kit.TextBox("0", 630, 17, 90, false); Controls.Add(amt);
        Controls.Add(Kit.Label("备注", 16, 58, 40, 23));
        note = Kit.TextBox("", 58, 55, 380, false); Controls.Add(note);
        err = Kit.ErrorLabel(450, 58, 550); Controls.Add(err);
        Controls.Add(Kit.Button("记一笔", 16, 86, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 86, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 236, 86, 100, (s, e) => Kit.ExportGrid(grid, "会员台账.csv")));
        q = Kit.TextBox("", 756, 89, 222, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 118, 968, 48); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 174, 968, 450, "手机号", "姓名", "操作", "金额", "余额", "日期", "备注");
        Controls.Add(grid);
        LoadAll();
    }

    void LoadAll()
    {
        rows.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, File)) if (r.Length >= 6) rows.Add(r);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        Dictionary<string, double> bal = new Dictionary<string, double>();
        Dictionary<string, string> names = new Dictionary<string, string>();
        double inSum = 0, outSum = 0;
        List<string[]> ordered = new List<string[]>(rows);
        ordered.Reverse();
        foreach (string[] r in rows)
        {
            double a;
            double.TryParse(r[3], out a);
            if (!bal.ContainsKey(r[0])) { bal[r[0]] = 0; names[r[0]] = r[1]; }
            if (r[2] == "充值") { bal[r[0]] += a; inSum += a; } else { bal[r[0]] -= a; outSum += a; }
        }
        foreach (string[] r in ordered)
        {
            double a;
            double.TryParse(r[3], out a);
            string mark = bal.ContainsKey(r[0]) ? bal[r[0]].ToString("0.00") : "";
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], r[2], a.ToString("0.00"), mark, Kit.Get(r, 4), Kit.Get(r, 5));
        }
        List<string> parts = new List<string>();
        double total = 0;
        foreach (KeyValuePair<string, double> kv in bal)
        {
            total += kv.Value;
            parts.Add(names[kv.Key] + " " + kv.Value.ToString("0.00"));
        }
        stat.Text = "会员 " + bal.Count + " 人，累计充值 " + inSum.ToString("0.00") + " 元，累计消费 " + outSum.ToString("0.00") + " 元，账面余额合计 " +
            total.ToString("0.00") + " 元（负数表示已超额消费）。\r\n各会员余额：" + (parts.Count > 0 ? string.Join("；", parts.ToArray()) : "暂无");
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        string p = phone.Text.Trim();
        if (p.Length < 5) { Kit.SetError(err, "请填写完整手机号。"); return; }
        if (nm.Text.Trim().Length == 0) { Kit.SetError(err, "请填写会员姓名。"); return; }
        double a;
        if (!double.TryParse(amt.Text.Trim(), out a) || a <= 0) { Kit.SetError(err, "金额需大于 0。"); return; }
        rows.Insert(0, new string[] { p, nm.Text.Trim(), op.SelectedItem.ToString(), a.ToString("0.00"), DateTime.Today.ToString("yyyy-MM-dd"), note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        amt.Text = "0"; note.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条流水。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string p = Cell(grid, idx, 0), d = Cell(grid, idx, 5), a = Cell(grid, idx, 3);
        if (!Kit.DeleteConfirm(p + " " + a + " " + d)) return;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == p && rows[i][4] == d && rows[i][3] == a && rows[i][2] == Cell(grid, idx, 2)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
