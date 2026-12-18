using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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

public sealed class GiftRecord
{
    public string Id, Guest, Relation, Note, Date;
    public decimal Amount;
}

public sealed class MainForm : Form
{
    const string Tool = "礼金记账";
    readonly List<GiftRecord> records = new List<GiftRecord>();
    TextBox guest, note;
    ComboBox relation;
    NumericUpDown amount;
    DateTimePicker date;
    DataGridView grid;
    Label error, summary, relationSummary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "礼金记账";
        Font = Kit.UiFont;
        ClientSize = new Size(1020, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("礼金记录", 18, 15, 300, 24));
        Controls.Add(Kit.Label("宾客", 18, 51, 78, 23));
        guest = Kit.TextBox("", 102, 48, 200, false); Controls.Add(guest);
        Controls.Add(Kit.Label("金额", 18, 87, 78, 23));
        amount = Kit.Number(0, 0, 10000000, 2, 102, 84, 200); Controls.Add(amount);
        Controls.Add(Kit.Label("关系", 18, 123, 78, 23));
        relation = Kit.ComboBox(new string[] { "男方亲友", "女方亲友", "双方共同朋友", "同事", "长辈", "同学", "其他" }, 102, 120, 200); Controls.Add(relation);
        Controls.Add(Kit.Label("日期", 18, 159, 78, 23));
        date = Kit.DatePicker(DateTime.Today, 102, 156, 200); Controls.Add(date);
        Controls.Add(Kit.Label("备注", 18, 195, 78, 23));
        note = Kit.TextBox("", 102, 192, 200, true); Controls.Add(note);
        error = Kit.ErrorLabel(18, 290, 285); Controls.Add(error);
        Controls.Add(Kit.Button("保存记录", 18, 328, 135, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 165, 328, 137, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 370, 135, Delete));
        Controls.Add(Kit.Button("导出 CSV", 165, 370, 137, delegate { Kit.ExportGrid(grid, "礼金记账.csv"); }));
        Label tip = Kit.Label("礼金数据仅保存在本机 %LOCALAPPDATA%\\GeekHubTools\\礼金记账\\，不会上传。分享文件前请注意隐私。", 18, 425, 285, 70); tip.ForeColor = Color.Firebrick; Controls.Add(tip);

        summary = Kit.Label("", 330, 15, 665, 32); summary.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); Controls.Add(summary);
        Controls.Add(Kit.Label("礼金明细", 330, 52, 665, 24));
        grid = Kit.Grid(330, 79, 665, 350, "编号", "宾客", "金额", "关系", "备注", "日期");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        Controls.Add(Kit.Label("分关系统计", 330, 442, 665, 24));
        relationSummary = Kit.Label("", 330, 470, 665, 165); Controls.Add(relationSummary);
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        records.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "gifts.csv"))
        {
            GiftRecord g = new GiftRecord { Id = Kit.Get(r, 0), Guest = Kit.Get(r, 1), Amount = Kit.ParseDecimal(Kit.Get(r, 2)), Relation = Kit.Get(r, 3), Note = Kit.Get(r, 4), Date = Kit.Get(r, 5) };
            records.Add(g);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (GiftRecord g in records) rows.Add(new string[] { g.Id, g.Guest, g.Amount.ToString(CultureInfo.InvariantCulture), g.Relation, g.Note, g.Date });
        Kit.SaveCsv(Tool, "gifts.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        decimal total = 0; Dictionary<string, decimal> sums = new Dictionary<string, decimal>();
        foreach (GiftRecord g in records)
        {
            total += g.Amount; if (!sums.ContainsKey(g.Relation)) sums[g.Relation] = 0; sums[g.Relation] += g.Amount;
            int i = grid.Rows.Add(); grid.Rows[i].Cells[0].Value = g.Id; grid.Rows[i].Cells[1].Value = g.Guest; grid.Rows[i].Cells[2].Value = g.Amount;
            grid.Rows[i].Cells[3].Value = g.Relation; grid.Rows[i].Cells[4].Value = g.Note; grid.Rows[i].Cells[5].Value = g.Date; grid.Rows[i].Cells[2].Style.Format = "N2";
        }
        summary.Text = string.Format("礼金总额：{0}　记录 {1} 笔", Kit.Money(total), records.Count);
        List<string> lines = new List<string>();
        foreach (KeyValuePair<string, decimal> kv in sums) lines.Add(string.Format("{0}：{1}（{2:F1}%）", kv.Key, Kit.Money(kv.Value), total == 0 ? 0 : (double)kv.Value / (double)total * 100));
        relationSummary.Text = lines.Count == 0 ? "暂无记录。" : string.Join(Environment.NewLine, lines.ToArray());
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (guest.Text.Trim().Length == 0) { Kit.SetError(error, "请输入宾客姓名。"); return; }
        if (amount.Value <= 0) { Kit.SetError(error, "礼金金额必须大于 0。"); return; }
        GiftRecord g = new GiftRecord { Id = editIndex >= 0 ? records[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Guest = guest.Text.Trim(), Amount = amount.Value, Relation = relation.Text, Note = note.Text.Trim(), Date = date.Value.ToString("yyyy-MM-dd") };
        if (editIndex >= 0) records[editIndex] = g; else records.Add(g);
        Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; guest.Clear(); amount.Value = 0; relation.SelectedIndex = 0; note.Clear(); date.Value = DateTime.Today; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条礼金记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= records.Count || !Kit.DeleteConfirm(records[i].Guest)) return;
        records.RemoveAt(i); Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= records.Count) return;
        GiftRecord g = records[i]; editIndex = i;
        guest.Text = g.Guest; amount.Value = g.Amount; if (relation.Items.Contains(g.Relation)) relation.SelectedItem = g.Relation;
        note.Text = g.Note; DateTime d; if (DateTime.TryParse(g.Date, out d)) date.Value = d;
    }
}
