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
    const string Tool = "应收应付账期跟踪";
    const string File = "arap.csv";
    readonly List<string[]> rows = new List<string[]>();
    TextBox party, amount, q, note;
    ComboBox type;
    DateTimePicker due;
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
        Controls.Add(Kit.Label("往来单位", 16, 20, 66, 23));
        party = Kit.TextBox("", 84, 17, 180, false); Controls.Add(party);
        Controls.Add(Kit.Label("类型", 274, 20, 40, 23));
        type = Kit.ComboBox(new string[] { "应收", "应付" }, 316, 17, 80); Controls.Add(type);
        Controls.Add(Kit.Label("金额", 406, 20, 40, 23));
        amount = Kit.TextBox("0", 448, 17, 90, false); Controls.Add(amount);
        Controls.Add(Kit.Label("到期日", 548, 20, 50, 23));
        due = Kit.DatePicker(DateTime.Today.AddDays(30), 600, 17, 120); Controls.Add(due);
        Controls.Add(Kit.Label("备注", 730, 20, 40, 23));
        note = Kit.TextBox("", 772, 17, 206, false); Controls.Add(note);
        err = Kit.ErrorLabel(16, 54, 700); Controls.Add(err);
        Controls.Add(Kit.Button("添加账款", 16, 82, 100, Add));
        Controls.Add(Kit.Button("标记已结清", 126, 82, 110, Settle));
        Controls.Add(Kit.Button("删除选中", 246, 82, 100, Delete));
        Controls.Add(Kit.Button("导出 CSV", 356, 82, 100, (s, e) => Kit.ExportGrid(grid, "应收应付.csv")));
        q = Kit.TextBox("", 756, 85, 222, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        stat = Kit.Label("", 16, 114, 968, 48); stat.ForeColor = Color.DimGray; Controls.Add(stat);
        grid = Kit.Grid(16, 170, 968, 454, "单位", "类型", "金额", "到期日", "逾期天数", "状态", "备注");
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
        double ar = 0, ap = 0, overAr = 0, overAp = 0;
        int overN = 0;
        List<string[]> sorted = new List<string[]>(rows);
        sorted.Sort(delegate (string[] a, string[] b) { return string.CompareOrdinal(Kit.Get(a, 3), Kit.Get(b, 3)); });
        foreach (string[] r in sorted)
        {
            double a;
            double.TryParse(r[2], out a);
            DateTime d;
            DateTime.TryParse(r[3], out d);
            int late = r[5] == "未结清" ? (DateTime.Today - d.Date).Days : 0;
            if (r[5] != "已结清")
            {
                if (r[1] == "应收") { ar += a; if (late > 0) { overAr += a; overN++; } }
                else { ap += a; if (late > 0) { overAp += a; overN++; } }
            }
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], a.ToString("0.00"), d.ToString("yyyy-MM-dd"), late > 0 ? late.ToString() : "—", r[5], Kit.Get(r, 6));
        }
        stat.Text = "未结清应收 " + ar.ToString("0.00") + " 元（逾期 " + overAr.ToString("0.00") + "），应付 " + ap.ToString("0.00") + " 元（逾期 " + overAp.ToString("0.00") +
            "），逾期笔数 " + overN + "。净头寸 " + (ar - ap).ToString("0.00") + " 元（正为净应收）。";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (party.Text.Trim().Length == 0) { Kit.SetError(err, "请填写往来单位。"); return; }
        double a;
        if (!double.TryParse(amount.Text.Trim(), out a) || a <= 0) { Kit.SetError(err, "金额需大于 0。"); return; }
        rows.Add(new string[] { party.Text.Trim(), type.SelectedItem.ToString(), a.ToString("0.00"), due.Value.ToString("yyyy-MM-dd"), DateTime.Today.ToString("yyyy-MM-dd"), "未结清", note.Text.Trim() });
        Kit.SaveCsv(Tool, File, rows);
        party.Text = ""; note.Text = "";
        Refresh1();
    }

    void Settle(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一笔账款。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string p = Cell(grid, idx, 0), d = Cell(grid, idx, 3), a = Cell(grid, idx, 2);
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == p && rows[i][3] == d && rows[i][2] == a) { rows[i][5] = "已结清"; break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一笔账款。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string p = Cell(grid, idx, 0), a = Cell(grid, idx, 2);
        if (!Kit.DeleteConfirm(p + " " + a)) return;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i][0] == p && rows[i][2] == a && rows[i][3] == Cell(grid, idx, 3)) { rows.RemoveAt(i); break; }
        Kit.SaveCsv(Tool, File, rows);
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
