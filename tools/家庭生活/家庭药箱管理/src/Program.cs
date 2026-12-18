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

public sealed class Medicine
{
    public string Id, Name, Spec, Place, Expiry;
    public int Quantity;
}

public sealed class MainForm : Form
{
    const string Tool = "家庭药箱管理";
    readonly List<Medicine> meds = new List<Medicine>();
    TextBox name, spec, place;
    NumericUpDown quantity;
    DateTimePicker expiry;
    DataGridView grid;
    Label error, warning, summary;
    int editIndex = -1;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "家庭药箱管理";
        Font = Kit.UiFont;
        ClientSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("药品信息", 18, 15, 300, 24));
        Controls.Add(Kit.Label("名称", 18, 51, 78, 23));
        name = Kit.TextBox("", 102, 48, 215, false); Controls.Add(name);
        Controls.Add(Kit.Label("规格", 18, 87, 78, 23));
        spec = Kit.TextBox("", 102, 84, 215, false); Controls.Add(spec);
        Controls.Add(Kit.Label("数量", 18, 123, 78, 23));
        quantity = Kit.Number(1, 0, 100000, 0, 102, 120, 215); Controls.Add(quantity);
        Controls.Add(Kit.Label("有效期", 18, 159, 78, 23));
        expiry = Kit.DatePicker(DateTime.Today.AddYears(1), 102, 156, 215); Controls.Add(expiry);
        Controls.Add(Kit.Label("存放位置", 18, 195, 78, 23));
        place = Kit.TextBox("客厅抽屉", 102, 192, 215, false); Controls.Add(place);
        error = Kit.ErrorLabel(18, 230, 300); Controls.Add(error);
        Controls.Add(Kit.Button("保存药品", 18, 268, 145, AddOrUpdate));
        Controls.Add(Kit.Button("清空", 176, 268, 141, ClearInput));
        Controls.Add(Kit.Button("删除选中", 18, 310, 145, Delete));
        Controls.Add(Kit.Button("导出 CSV", 176, 310, 141, delegate { Kit.ExportGrid(grid, "家庭药箱.csv"); }));
        Label tip = Kit.Label("数量少于 2 件时提醒补货；有效期按日历日期判断。药品使用请遵医嘱。", 18, 354, 300, 58); tip.ForeColor = Color.DimGray; Controls.Add(tip);

        warning = Kit.Label("", 350, 15, 665, 75); warning.ForeColor = Color.Firebrick; Controls.Add(warning);
        summary = Kit.Label("", 350, 91, 665, 28); Controls.Add(summary);
        grid = Kit.Grid(350, 122, 665, 470, "编号", "名称", "规格", "数量", "有效期", "存放位置", "状态");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid);
        grid.Columns[0].Visible = false;
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        meds.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "medicines.csv"))
        {
            Medicine m = new Medicine { Id = Kit.Get(r, 0), Name = Kit.Get(r, 1), Spec = Kit.Get(r, 2), Quantity = (int)Kit.ParseDecimal(Kit.Get(r, 3)), Expiry = Kit.Get(r, 4), Place = Kit.Get(r, 5) };
            meds.Add(m);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Medicine m in meds) rows.Add(new string[] { m.Id, m.Name, m.Spec, m.Quantity.ToString(CultureInfo.InvariantCulture), m.Expiry, m.Place });
        Kit.SaveCsv(Tool, "medicines.csv", rows);
    }

    string State(Medicine m)
    {
        DateTime d;
        if (!DateTime.TryParse(m.Expiry, out d)) return "日期无效";
        int days = (d.Date - DateTime.Today).Days;
        if (days < 0) return "已过期";
        if (days <= 30) return "30天内临期";
        if (m.Quantity < 2) return "库存不足";
        return "正常";
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        List<string> messages = new List<string>();
        int expired = 0, soon = 0, low = 0;
        foreach (Medicine m in meds)
        {
            string state = State(m);
            if (state == "已过期") { expired++; messages.Add("已过期：" + m.Name + "（" + m.Expiry + "）"); }
            else if (state == "30天内临期") { soon++; messages.Add("临期：" + m.Name + "（" + m.Expiry + "）"); }
            else if (m.Quantity < 2) low++;
            int i = grid.Rows.Add();
            grid.Rows[i].Cells[0].Value = m.Id; grid.Rows[i].Cells[1].Value = m.Name; grid.Rows[i].Cells[2].Value = m.Spec;
            grid.Rows[i].Cells[3].Value = m.Quantity; grid.Rows[i].Cells[4].Value = m.Expiry; grid.Rows[i].Cells[5].Value = m.Place; grid.Rows[i].Cells[6].Value = state;
            if (state == "已过期") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 220, 220);
            else if (state == "30天内临期") grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 236, 200);
            else if (m.Quantity < 2) grid.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 250, 210);
        }
        summary.Text = string.Format("药品 {0} 种　过期 {1}　30天内临期 {2}　库存不足 {3}", meds.Count, expired, soon, low);
        if (messages.Count == 0) warning.Text = "暂无过期或临期药品。" + (low > 0 ? "　有 " + low + " 种药品库存不足。" : "");
        else warning.Text = string.Join("　", messages.ToArray()) + (low > 0 ? "　另有 " + low + " 种库存不足。" : "");
    }

    void AddOrUpdate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (name.Text.Trim().Length == 0) { Kit.SetError(error, "请输入药品名称。"); return; }
        if (quantity.Value < 0) { Kit.SetError(error, "数量不能为负数。"); return; }
        Medicine m = new Medicine();
        m.Id = editIndex >= 0 ? meds[editIndex].Id : Guid.NewGuid().ToString("N").Substring(0, 8);
        m.Name = name.Text.Trim(); m.Spec = spec.Text.Trim(); m.Quantity = (int)quantity.Value;
        m.Expiry = expiry.Value.ToString("yyyy-MM-dd"); m.Place = place.Text.Trim();
        if (editIndex >= 0) meds[editIndex] = m; else meds.Add(m);
        Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void ClearInput(object sender, EventArgs e)
    {
        editIndex = -1; name.Clear(); spec.Clear(); quantity.Value = 1; expiry.Value = DateTime.Today.AddYears(1); place.Text = "客厅抽屉"; Kit.SetError(error, "");
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条药品记录。"); return; }
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= meds.Count || !Kit.DeleteConfirm(meds[i].Name)) return;
        meds.RemoveAt(i); Save(); RefreshGrid(); ClearInput(null, EventArgs.Empty);
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int i = grid.SelectedRows[0].Index;
        if (i < 0 || i >= meds.Count) return;
        Medicine m = meds[i]; editIndex = i;
        name.Text = m.Name; spec.Text = m.Spec; quantity.Value = m.Quantity; place.Text = m.Place;
        DateTime d; if (DateTime.TryParse(m.Expiry, out d)) expiry.Value = d;
    }
}
