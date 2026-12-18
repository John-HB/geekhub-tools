using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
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

public sealed class Parcel
{
    public string Id, Number, Company, Receiver, Status, Date;
}

public sealed class MainForm : Form
{
    const string Tool = "快递收发记录";
    readonly List<Parcel> parcels = new List<Parcel>();
    readonly List<Parcel> visible = new List<Parcel>();
    TextBox number, receiver, search;
    ComboBox company, status;
    DateTimePicker date;
    CheckBox mask;
    DataGridView grid;
    ListBox pending;
    Label error, stats;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "快递收发记录";
        Font = Kit.UiFont;
        ClientSize = new Size(1120, 710);
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(Kit.Label("快递信息", 18, 15, 300, 24));
        Controls.Add(Kit.Label("单号", 18, 51, 75, 23));
        number = Kit.TextBox("", 100, 48, 215, false); Controls.Add(number);
        Controls.Add(Kit.Label("快递公司", 18, 87, 75, 23));
        company = Kit.ComboBox(new string[] { "顺丰速运", "京东物流", "中通快递", "圆通速递", "韵达快递", "申通快递", "邮政EMS", "菜鸟裹裹", "其他" }, 100, 84, 215); Controls.Add(company);
        Controls.Add(Kit.Label("收件人", 18, 123, 75, 23));
        receiver = Kit.TextBox("", 100, 120, 215, false); Controls.Add(receiver);
        Controls.Add(Kit.Label("状态", 18, 159, 75, 23));
        status = Kit.ComboBox(new string[] { "待收", "已收", "已取" }, 100, 156, 215); Controls.Add(status);
        Controls.Add(Kit.Label("记录日期", 18, 195, 75, 23));
        date = Kit.DatePicker(DateTime.Today, 100, 192, 215); Controls.Add(date);
        error = Kit.ErrorLabel(18, 232, 300); Controls.Add(error);
        Controls.Add(Kit.Button("保存记录", 18, 270, 142, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 173, 270, 142, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 312, 142, Delete));
        Controls.Add(Kit.Button("设为已收", 173, 312, 142, delegate { UpdateStatus("已收"); }));
        Controls.Add(Kit.Button("设为已取", 18, 354, 142, delegate { UpdateStatus("已取"); }));
        Controls.Add(Kit.Button("导出 CSV", 173, 354, 142, ExportFull));
        mask = new CheckBox(); mask.Text = "列表单号脱敏展示"; mask.Location = new Point(18, 398); mask.Size = new Size(230, 24); mask.Font = Kit.UiFont;
        mask.CheckedChanged += delegate { RefreshGrid(); }; Controls.Add(mask);
        Label tip = Kit.Label("脱敏仅影响界面显示，保存和导出的单号保持完整。", 18, 431, 300, 42); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        Controls.Add(Kit.Label("搜索单号 / 收件人 / 公司", 350, 15, 250, 24));
        search = Kit.TextBox("", 350, 42, 360, false); Controls.Add(search);
        search.TextChanged += delegate { RefreshGrid(); };
        stats = Kit.Label("", 730, 42, 365, 27); Controls.Add(stats);
        pending = new ListBox(); pending.Location = new Point(350, 82); pending.Size = new Size(745, 92); pending.Font = Kit.UiFont;
        pending.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(pending);
        Controls.Add(Kit.Label("待收快递（名称、单号、日期）", 350, 174, 300, 20));
        grid = Kit.Grid(350, 195, 745, 425, "编号", "单号", "快递公司", "收件人", "状态", "日期");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid);
        grid.Columns[0].Visible = false;
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        parcels.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "parcels.csv"))
        {
            Parcel p = new Parcel { Id = Kit.Get(r, 0), Number = Kit.Get(r, 1), Company = Kit.Get(r, 2), Receiver = Kit.Get(r, 3), Status = Kit.Get(r, 4), Date = Kit.Get(r, 5) };
            parcels.Add(p);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Parcel p in parcels) rows.Add(new string[] { p.Id, p.Number, p.Company, p.Receiver, p.Status, p.Date });
        Kit.SaveCsv(Tool, "parcels.csv", rows);
    }

    void RefreshGrid()
    {
        visible.Clear();
        string q = search.Text.Trim().ToLowerInvariant();
        int wait = 0, received = 0, taken = 0;
        pending.Items.Clear();
        foreach (Parcel p in parcels)
        {
            if (p.Status == "待收") wait++; else if (p.Status == "已收") received++; else taken++;
            if (p.Status == "待收") pending.Items.Add(p.Receiver + "  " + (mask.Checked ? Kit.MaskNumber(p.Number) : p.Number) + "  " + p.Date);
            if (q.Length > 0 && !(p.Number.ToLowerInvariant().Contains(q) || p.Receiver.ToLowerInvariant().Contains(q) || p.Company.ToLowerInvariant().Contains(q))) continue;
            visible.Add(p);
        }
        stats.Text = string.Format("全部 {0}　待收 {1}　已收 {2}　已取 {3}", parcels.Count, wait, received, taken);
        grid.Rows.Clear();
        foreach (Parcel p in visible)
        {
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = p.Id;
            grid.Rows[i].Cells[1].Value = mask.Checked ? Kit.MaskNumber(p.Number) : p.Number;
            grid.Rows[i].Cells[2].Value = p.Company; grid.Rows[i].Cells[3].Value = p.Receiver;
            grid.Rows[i].Cells[4].Value = p.Status; grid.Rows[i].Cells[5].Value = p.Date;
            if (p.Status == "待收") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 225);
            else if (p.Status == "已取") grid.Rows[i].DefaultCellStyle.ForeColor = Color.Gray;
        }
    }

    void ExportFull(object sender, EventArgs e)
    {
        if (parcels.Count == 0) { Kit.Info("当前没有可导出的记录。"); return; }
        SaveFileDialog d = new SaveFileDialog(); d.Filter = "CSV 文件 (*.csv)|*.csv"; d.FileName = "快递收发记录.csv";
        if (d.ShowDialog() != DialogResult.OK) return;
        try
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("单号,快递公司,收件人,状态,日期");
            foreach (Parcel p in parcels) sb.AppendLine(string.Join(",", new string[] { Kit.EscapeCsv(p.Number), Kit.EscapeCsv(p.Company), Kit.EscapeCsv(p.Receiver), Kit.EscapeCsv(p.Status), Kit.EscapeCsv(p.Date) }));
            File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
            Kit.Info("已导出完整单号记录：" + d.FileName);
        }
        catch (Exception ex) { Kit.Error("导出失败：" + ex.Message); }
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (number.Text.Trim().Length < 3) { Kit.SetError(error, "请输入至少 3 位的快递单号。"); return; }
        if (receiver.Text.Trim().Length == 0) { Kit.SetError(error, "请输入收件人。"); return; }
        foreach (Parcel p in parcels)
            if (p.Number.Trim() == number.Text.Trim() && (editIndex < 0 || !object.ReferenceEquals(p, parcels[editIndex])))
            { Kit.SetError(error, "该单号已存在，请勿重复登记。"); return; }
        Parcel item = new Parcel();
        item.Id = editIndex >= 0 ? parcels[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8);
        item.Number = number.Text.Trim(); item.Company = company.Text; item.Receiver = receiver.Text.Trim();
        item.Status = status.Text; item.Date = date.Value.ToString("yyyy-MM-dd");
        if (editIndex >= 0) parcels[editIndex] = item; else parcels.Add(item);
        Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void UpdateStatus(string s)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条快递记录。"); return; }
        int vi = grid.SelectedRows[0].Index;
        if (vi < 0 || vi >= visible.Count) return;
        Parcel target = visible[vi];
        int idx = parcels.IndexOf(target);
        if (idx < 0) return;
        Parcel p = parcels[idx]; p.Status = s; parcels[idx] = p; Save(); RefreshGrid();
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; number.Clear(); receiver.Clear(); company.SelectedIndex = 0; status.SelectedIndex = 0; date.Value = DateTime.Today; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条快递记录。"); return; }
        int vi = grid.SelectedRows[0].Index;
        if (vi < 0 || vi >= visible.Count) return;
        Parcel p = visible[vi];
        if (!Kit.DeleteConfirm(p.Number)) return;
        parcels.Remove(p); Save(); RefreshGrid();
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int vi = grid.SelectedRows[0].Index;
        if (vi < 0 || vi >= visible.Count) return;
        Parcel p = visible[vi]; editIndex = parcels.IndexOf(p);
        number.Text = p.Number; receiver.Text = p.Receiver;
        if (company.Items.Contains(p.Company)) company.SelectedItem = p.Company;
        if (status.Items.Contains(p.Status)) status.SelectedItem = p.Status;
        DateTime d; if (DateTime.TryParse(p.Date, out d)) date.Value = d;
    }
}
