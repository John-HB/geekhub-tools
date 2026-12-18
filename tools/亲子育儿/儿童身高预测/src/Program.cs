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

public sealed class Prediction
{
    public string Id, Date, Father, Mother, Sex, Correction;
    public double Target;
}

public sealed class MainForm : Form
{
    const string Tool = "儿童身高预测";
    readonly List<Prediction> history = new List<Prediction>();
    NumericUpDown father, mother, correction;
    ComboBox sex;
    Label error, result, basic;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "儿童身高预测";
        Font = Kit.UiFont;
        ClientSize = new Size(900, 590);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("父母身高", 18, 15, 380, 24));
        Controls.Add(Kit.Label("父亲身高", 18, 51, 100, 23));
        father = Kit.Number(175, 120, 230, 1, 125, 48, 130); Controls.Add(father);
        Controls.Add(Kit.Label("cm", 263, 51, 35, 23));
        Controls.Add(Kit.Label("母亲身高", 18, 87, 100, 23));
        mother = Kit.Number(165, 120, 230, 1, 125, 84, 130); Controls.Add(mother);
        Controls.Add(Kit.Label("cm", 263, 87, 35, 23));
        Controls.Add(Kit.Label("孩子性别", 18, 123, 100, 23));
        sex = Kit.ComboBox(new string[] { "男", "女" }, 125, 120, 130); Controls.Add(sex);
        Controls.Add(Kit.Label("骨龄修正系数", 18, 159, 100, 23));
        correction = Kit.Number(0, -10, 10, 1, 125, 156, 130); Controls.Add(correction);
        Controls.Add(Kit.Label("%（可选）", 263, 159, 80, 23));
        error = Kit.ErrorLabel(18, 198, 380); Controls.Add(error);
        Controls.Add(Kit.Button("计算并保存", 18, 236, 150, Calculate));
        Controls.Add(Kit.Button("删除选中", 180, 236, 145, Delete));
        basic = Kit.Label("", 18, 285, 390, 55); Controls.Add(basic);
        result = Kit.Label("", 18, 345, 390, 70); result.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); result.ForeColor = Color.SeaGreen; Controls.Add(result);
        Label tip = Kit.Label("遗传靶身高：男=(父+母+13)/2，女=(父+母-13)/2，均给出±5cm范围。骨龄修正系数为可选的粗略调整，不是医学诊断。遗传仅参考，实际身高还受营养、睡眠、运动和疾病等影响。", 18, 425, 390, 115); tip.ForeColor = Color.Firebrick; Controls.Add(tip);

        Controls.Add(Kit.Label("预测记录", 430, 15, 445, 24));
        grid = Kit.Grid(430, 45, 445, 500, "编号", "日期", "父亲", "母亲", "性别", "修正%", "靶身高");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        LoadData(); RefreshGrid();
    }

    void LoadData()
    {
        history.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "height_predictions.csv"))
        {
            Prediction p = new Prediction { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Father = Kit.Get(r, 2), Mother = Kit.Get(r, 3), Sex = Kit.Get(r, 4), Correction = Kit.Get(r, 5), Target = (double)Kit.ParseDecimal(Kit.Get(r, 6)) };
            history.Add(p);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (Prediction p in history) rows.Add(new string[] { p.Id, p.Date, p.Father, p.Mother, p.Sex, p.Correction, p.Target.ToString(CultureInfo.InvariantCulture) });
        Kit.SaveCsv(Tool, "height_predictions.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        for (int i = history.Count - 1; i >= 0; i--)
        {
            Prediction p = history[i]; int row = grid.Rows.Add();
            grid.Rows[row].Cells[0].Value = p.Id; grid.Rows[row].Cells[1].Value = p.Date; grid.Rows[row].Cells[2].Value = double.Parse(p.Father).ToString("0.0");
            grid.Rows[row].Cells[3].Value = double.Parse(p.Mother).ToString("0.0"); grid.Rows[row].Cells[4].Value = p.Sex; grid.Rows[row].Cells[5].Value = double.Parse(p.Correction).ToString("0.0"); grid.Rows[row].Cells[6].Value = p.Target.ToString("0.0") + " cm";
        }
    }

    void Calculate(object sender, EventArgs e)
    {
        Kit.SetError(error, "");
        if (father.Value < 120 || father.Value > 230 || mother.Value < 120 || mother.Value > 230) { Kit.SetError(error, "父母身高请输入 120～230 cm。"); return; }
        double f = (double)father.Value, m = (double)mother.Value;
        double male = (f + m + 13) / 2.0, female = (f + m - 13) / 2.0;
        double baseTarget = sex.Text == "男" ? male : female;
        double target = baseTarget * (1 + (double)correction.Value / 100.0);
        basic.Text = string.Format("未修正遗传靶身高：男 {0:F1} cm（{1:F1}～{2:F1}）　女 {3:F1} cm（{4:F1}～{5:F1}）", male, male - 5, male + 5, female, female - 5, female + 5);
        result.Text = string.Format("{0}孩预测靶身高：{1:F1} cm{2}参考范围：{3:F1}～{4:F1} cm", sex.Text, target, correction.Value == 0 ? "" : string.Format("（修正{0:+0.0;-0.0;0.0}%）", correction.Value), target - 5, target + 5);
        history.Add(new Prediction { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Date = DateTime.Today.ToString("yyyy-MM-dd"), Father = f.ToString(CultureInfo.InvariantCulture), Mother = m.ToString(CultureInfo.InvariantCulture), Sex = sex.Text, Correction = correction.Value.ToString(CultureInfo.InvariantCulture), Target = target });
        Save(); RefreshGrid();
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条预测记录。"); return; }
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        Prediction p = history[history.Count - 1 - row];
        if (!Kit.DeleteConfirm(p.Date + " " + p.Sex + "孩预测")) return;
        history.Remove(p); Save(); RefreshGrid();
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= history.Count) return;
        Prediction p = history[history.Count - 1 - row];
        father.Value = decimal.Parse(p.Father, CultureInfo.InvariantCulture); mother.Value = decimal.Parse(p.Mother, CultureInfo.InvariantCulture);
        if (sex.Items.Contains(p.Sex)) sex.SelectedItem = p.Sex;
        correction.Value = decimal.Parse(p.Correction, CultureInfo.InvariantCulture);
    }
}
