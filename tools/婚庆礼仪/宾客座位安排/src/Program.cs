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

public sealed class Guest
{
    public string Id, Name, Relation;
    public bool Family;
}

public sealed class SeatUnit
{
    public List<string> Names = new List<string>();
    public string Relation;
}

public sealed class SeatRow
{
    public int Table, Seat;
    public string Name, Relation, Note;
}

public sealed class MainForm : Form
{
    const string Tool = "宾客座位安排";
    readonly List<Guest> guests = new List<Guest>();
    readonly List<SeatRow> seats = new List<SeatRow>();
    TextBox guestName;
    ComboBox relation;
    CheckBox family;
    NumericUpDown tableCount, capacity;
    DataGridView guestGrid, seatGrid;
    Label error, summary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "宾客座位安排";
        Font = Kit.UiFont;
        ClientSize = new Size(1120, 750);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("宾客与桌数", 18, 15, 300, 24));
        Controls.Add(Kit.Label("姓名", 18, 51, 78, 23));
        guestName = Kit.TextBox("", 102, 48, 200, false); Controls.Add(guestName);
        Controls.Add(Kit.Label("关系", 18, 87, 78, 23));
        relation = Kit.ComboBox(new string[] { "男方亲友", "女方亲友", "双方共同朋友", "同事", "长辈", "同学", "其他" }, 102, 84, 200); Controls.Add(relation);
        family = new CheckBox(); family.Text = "携带家属（额外占1席）"; family.Location = new Point(18, 124); family.Size = new Size(285, 24); family.Font = Kit.UiFont; Controls.Add(family);
        Controls.Add(Kit.Label("桌数", 18, 163, 78, 23));
        tableCount = Kit.Number(10, 1, 100, 0, 102, 160, 200); Controls.Add(tableCount);
        Controls.Add(Kit.Label("每桌人数", 18, 199, 78, 23));
        capacity = Kit.Number(10, 1, 30, 0, 102, 196, 200); Controls.Add(capacity);
        error = Kit.ErrorLabel(18, 236, 285); Controls.Add(error);
        Controls.Add(Kit.Button("保存宾客", 18, 274, 135, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 165, 274, 137, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 316, 135, DeleteGuest));
        Controls.Add(Kit.Button("随机自动分配", 18, 370, 284, AutoAssign));
        Controls.Add(Kit.Button("导出桌位表", 18, 412, 284, delegate { Kit.ExportGrid(seatGrid, "婚礼桌位表.csv"); }));
        Label tip = Kit.Label("自动分配会优先把相同关系的宾客安排在同一桌，同组内随机排列；家属与宾客绑定同席组。结果可再次随机生成。", 18, 465, 285, 80); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        summary = Kit.Label("", 330, 15, 765, 30); Controls.Add(summary);
        Controls.Add(Kit.Label("宾客名单", 330, 50, 765, 24));
        guestGrid = Kit.Grid(330, 77, 765, 225, "编号", "姓名", "关系", "携带家属");
        guestGrid.SelectionChanged += GuestSelectionChanged; Controls.Add(guestGrid); guestGrid.Columns[0].Visible = false;
        Controls.Add(Kit.Label("桌位表", 330, 315, 765, 24));
        seatGrid = Kit.Grid(330, 342, 765, 360, "桌号", "席号", "姓名", "关系", "备注");
        LoadData(); RefreshGuests(); RefreshSeats();
    }

    void LoadData()
    {
        guests.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "guests.csv")) guests.Add(new Guest { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Relation = Kit.Get(r, 2), Family = Kit.Get(r, 3) == "1" });
        string[] settings = Kit.ReadLines(Tool, "settings.txt");
        if (settings.Length >= 2) { tableCount.Value = Kit.ParseDecimal(settings[0]); capacity.Value = Kit.ParseDecimal(settings[1]); }
        seats.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "seating.csv"))
        {
            SeatRow s = new SeatRow { Table = (int)Kit.ParseDecimal(Kit.Get(r, 0)), Seat = (int)Kit.ParseDecimal(Kit.Get(r, 1)), Name = Kit.Get(r, 2), Relation = Kit.Get(r, 3), Note = Kit.Get(r, 4) };
            seats.Add(s);
        }
    }

    void SaveGuests()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Guest g in guests) rows.Add(new string[] { g.Id, g.Name, g.Relation, g.Family ? "1" : "0" });
        Kit.SaveCsv(Tool, "guests.csv", rows);
    }

    void SaveSeats()
    {
        List<string[]> rows = new List<string[]>();
        foreach (SeatRow s in seats) rows.Add(new string[] { s.Table.ToString(CultureInfo.InvariantCulture), s.Seat.ToString(CultureInfo.InvariantCulture), s.Name, s.Relation, s.Note });
        Kit.SaveCsv(Tool, "seating.csv", rows);
    }

    void RefreshGuests()
    {
        guestGrid.Rows.Clear();
        foreach (Guest g in guests)
        {
            int i = guestGrid.Rows.Add(); guestGrid.Rows[i].Cells[0].Value = g.Id; guestGrid.Rows[i].Cells[1].Value = g.Name; guestGrid.Rows[i].Cells[2].Value = g.Relation; guestGrid.Rows[i].Cells[3].Value = g.Family ? "是" : "否";
        }
        int totalSeats = 0; foreach (Guest g in guests) totalSeats += g.Family ? 2 : 1;
        summary.Text = string.Format("宾客 {0} 位，预计 {1} 席　当前设置：{2} 桌 × 每桌 {3} 人 = {4} 席", guests.Count, totalSeats, tableCount.Value, capacity.Value, tableCount.Value * capacity.Value);
    }

    void RefreshSeats()
    {
        seatGrid.Rows.Clear();
        foreach (SeatRow s in seats)
        {
            int i = seatGrid.Rows.Add(); seatGrid.Rows[i].Cells[0].Value = s.Table; seatGrid.Rows[i].Cells[1].Value = s.Seat; seatGrid.Rows[i].Cells[2].Value = s.Name; seatGrid.Rows[i].Cells[3].Value = s.Relation; seatGrid.Rows[i].Cells[4].Value = s.Note;
        }
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (guestName.Text.Trim().Length == 0) { Kit.SetError(error, "请输入宾客姓名。"); return; }
        Guest g = new Guest { Id = editIndex >= 0 ? guests[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8), Name = guestName.Text.Trim(), Relation = relation.Text, Family = family.Checked };
        if (editIndex >= 0) guests[editIndex] = g; else guests.Add(g);
        SaveGuests(); RefreshGuests(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; guestName.Clear(); relation.SelectedIndex = 0; family.Checked = false; Kit.SetError(error, "");
    }

    void DeleteGuest(object sender, EventArgs e)
    {
        if (guestGrid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一位宾客。"); return; }
        int i = guestGrid.SelectedRows[0].Index;
        if (i < 0 || i >= guests.Count || !Kit.DeleteConfirm(guests[i].Name)) return;
        guests.RemoveAt(i); SaveGuests(); RefreshGuests(); ClearInput(null, EventArgs.Empty);
    }

    void GuestSelectionChanged(object sender, EventArgs e)
    {
        if (guestGrid.SelectedRows.Count == 0) return;
        int i = guestGrid.SelectedRows[0].Index;
        if (i < 0 || i >= guests.Count) return;
        Guest g = guests[i]; editIndex = i;
        guestName.Text = g.Name; if (relation.Items.Contains(g.Relation)) relation.SelectedItem = g.Relation; family.Checked = g.Family;
    }

    static void Shuffle<T>(IList<T> list, Random rnd)
    {
        for (int i = list.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); T t = list[i]; list[i] = list[j]; list[j] = t; }
    }

    void AutoAssign(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (guests.Count == 0) { Kit.SetError(error, "请先添加宾客。"); return; }
        int total = 0;
        List<SeatUnit> units = new List<SeatUnit>();
        foreach (Guest g in guests)
        {
            SeatUnit u = new SeatUnit(); u.Relation = g.Relation; u.Names.Add(g.Name); if (g.Family) u.Names.Add(g.Name + "（家属）"); units.Add(u); total += u.Names.Count;
        }
        int tables = (int)tableCount.Value, cap = (int)capacity.Value;
        if (total > tables * cap) { Kit.SetError(error, string.Format("预计需要 {0} 席，但当前仅 {1} 席，请增加桌数或每桌人数。", total, tables * cap)); return; }
        Kit.WriteText(Tool, "settings.txt", tableCount.Value.ToString(CultureInfo.InvariantCulture) + Environment.NewLine + capacity.Value.ToString(CultureInfo.InvariantCulture));
        Random rnd = new Random();
        Shuffle(units, rnd);
        Dictionary<string, List<SeatUnit>> groups = new Dictionary<string, List<SeatUnit>>();
        foreach (SeatUnit u in units) { if (!groups.ContainsKey(u.Relation)) groups[u.Relation] = new List<SeatUnit>(); groups[u.Relation].Add(u); }
        List<List<SeatUnit>> tableUnits = new List<List<SeatUnit>>();
        for (int t = 0; t < tables; t++) tableUnits.Add(new List<SeatUnit>());
        List<string> rels = new List<string>(groups.Keys); rels.Sort(delegate(string a, string b) { return groups[b].Count.CompareTo(groups[a].Count); });
        foreach (string rel in rels)
        {
            foreach (SeatUnit u in groups[rel])
            {
                int best = -1, bestSame = -1, bestOccupancy = int.MaxValue;
                for (int t = 0; t < tables; t++)
                {
                    int occ = 0, same = 0;
                    foreach (SeatUnit existing in tableUnits[t]) { occ += existing.Names.Count; if (existing.Relation == rel) same++; }
                    if (occ + u.Names.Count > cap) continue;
                    bool better = same > bestSame || (same == bestSame && occ < bestOccupancy) || (same == bestSame && occ == bestOccupancy && rnd.Next(2) == 0);
                    if (better) { best = t; bestSame = same; bestOccupancy = occ; }
                }
                if (best < 0) { Kit.SetError(error, "自动分配失败：没有足够容纳该宾客组的桌位。"); return; }
                tableUnits[best].Add(u);
            }
        }
        seats.Clear();
        for (int t = 0; t < tables; t++)
        {
            int seatNo = 0;
            foreach (SeatUnit u in tableUnits[t]) foreach (string n in u.Names)
            {
                seatNo++; seats.Add(new SeatRow { Table = t + 1, Seat = seatNo, Name = n, Relation = u.Relation, Note = n.EndsWith("（家属）") ? "家属" : "" });
            }
        }
        SaveSeats(); RefreshSeats(); RefreshGuests();
        Kit.Info("分配完成，已安排 " + total + " 个席位。可再次点击随机生成不同方案。");
    }
}
