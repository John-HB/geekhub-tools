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

public sealed class Indicator
{
    public string Group, Name, Unit, Note;
    public double Low, High;
}

public sealed class ExamRecord
{
    public string Id, Date, Group, Name, Unit, Result;
    public double Value;
}

public sealed class MainForm : Form
{
    const string Tool = "体检指标参考";
    const string IndicatorData = @"血常规|白细胞计数(WBC)|10^9/L|3.5|9.5|成人常用范围
血常规|红细胞计数(RBC)|10^12/L|3.8|5.8|男女范围不同，女性常为3.8～5.1
血常规|血红蛋白(HGB)|g/L|115|175|男性常为130～175，女性常为115～150
血常规|红细胞压积(HCT)|%|40|50|
血常规|血小板计数(PLT)|10^9/L|125|350|
血常规|中性粒细胞比例|%|40|75|
血常规|淋巴细胞比例|%|20|50|
血常规|平均红细胞体积(MCV)|fL|82|100|
血常规|平均红细胞血红蛋白(MCH)|pg|27|34|
血常规|平均红细胞血红蛋白浓度(MCHC)|g/L|316|354|
血常规|红细胞分布宽度(RDW)|%|11.5|14.5|
肝功能|丙氨酸氨基转移酶(ALT)|U/L|7|40|
肝功能|天门冬氨酸氨基转移酶(AST)|U/L|13|35|
肝功能|碱性磷酸酶(ALP)|U/L|45|125|
肝功能|γ-谷氨酰转移酶(GGT)|U/L|7|45|
肝功能|总胆红素(TBIL)|μmol/L|3.4|20.5|
肝功能|直接胆红素(DBIL)|μmol/L|0|6.8|
肝功能|总蛋白(TP)|g/L|65|85|
肝功能|白蛋白(ALB)|g/L|40|55|
肝功能|球蛋白(GLOB)|g/L|20|40|
肝功能|白球比(A/G)|比值|1.2|2.4|
血脂|总胆固醇(TC)|mmol/L|0|5.2|成人一般以低于5.2为合适
血脂|甘油三酯(TG)|mmol/L|0|1.7|一般以低于1.7为合适
血脂|高密度脂蛋白胆固醇(HDL-C)|mmol/L|1.0|2.3|男性宜≥1.0，女性宜≥1.3
血脂|低密度脂蛋白胆固醇(LDL-C)|mmol/L|0|3.4|高危人群目标更低
血脂|载脂蛋白A1(ApoA1)|g/L|1.2|1.6|
血脂|载脂蛋白B(ApoB)|g/L|0.6|1.1|
血糖|空腹血糖|mmol/L|3.9|6.1|糖尿病诊断需结合复查
血糖|餐后2小时血糖|mmol/L|0|7.8|
血糖|糖化血红蛋白(HbA1c)|%|4.0|6.0|
尿酸|尿酸(UA)|μmol/L|155|428|男性常为208～428，女性常为155～357
肾功能|肌酐(Cr)|μmol/L|44|133|男性常为44～133，女性常为57～97
肾功能|尿素氮(BUN)|mmol/L|2.9|8.2|
肾功能|肌酐清除率(Ccr)|mL/min|80|120|
肾功能|β2微球蛋白|mg/L|0.7|3.0|
肾功能|估算肾小球滤过率(eGFR)|mL/min/1.73m²|90|999|
电解质|血钾(K)|mmol/L|3.5|5.3|
电解质|血钠(Na)|mmol/L|137|147|
电解质|血氯(Cl)|mmol/L|99|110|
电解质|血钙(Ca)|mmol/L|2.11|2.52|
电解质|血磷(P)|mmol/L|0.85|1.51|
电解质|血镁(Mg)|mmol/L|0.75|1.02|
甲状腺|促甲状腺激素(TSH)|mIU/L|0.27|4.2|
甲状腺|游离甲状腺素(FT4)|pmol/L|12|22|
甲状腺|游离三碘甲状腺原氨酸(FT3)|pmol/L|3.1|6.8|
甲状腺|总甲状腺素(TT4)|nmol/L|66|181|
甲状腺|总三碘甲状腺原氨酸(TT3)|nmol/L|1.3|3.1|
炎症|C反应蛋白(CRP)|mg/L|0|8|
炎症|红细胞沉降率(ESR)|mm/h|0|20|男性常为0～15，女性常为0～20
炎症|降钙素原(PCT)|ng/mL|0|0.05|
铁代谢|铁蛋白|μg/L|13|400|男性常为30～400，女性常为13～150
铁代谢|血清铁|μmol/L|9|29|
铁代谢|总铁结合力(TIBC)|μmol/L|45|75|
铁代谢|转铁蛋白饱和度|%|20|50|";

    readonly List<Indicator> indicators = new List<Indicator>();
    readonly List<ExamRecord> records = new List<ExamRecord>();
    readonly List<string> groups = new List<string>();
    ComboBox groupCombo, indicatorCombo;
    TextBox valueInput;
    Label error, rangeInfo, resultInfo;
    DataGridView grid;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "体检指标参考";
        Font = Kit.UiFont;
        ClientSize = new Size(1080, 700);
        StartPosition = FormStartPosition.CenterScreen;
        foreach (string line in IndicatorData.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] p = line.Split('|'); if (p.Length < 5) continue;
            Indicator ind = new Indicator { Group = p[0], Name = p[1], Unit = p[2], Low = (double)Kit.ParseDecimal(p[3]), High = (double)Kit.ParseDecimal(p[4]), Note = p.Length > 5 ? p[5] : "" };
            indicators.Add(ind);
            if (!groups.Contains(ind.Group)) groups.Add(ind.Group);
        }
        Controls.Add(Kit.Label("选择指标并输入检测值", 18, 15, 330, 24));
        Controls.Add(Kit.Label("指标分组", 18, 51, 90, 23));
        groupCombo = Kit.ComboBox(groups.ToArray(), 115, 48, 215); Controls.Add(groupCombo);
        groupCombo.SelectedIndexChanged += delegate { RefreshIndicators(); };
        Controls.Add(Kit.Label("检测指标", 18, 87, 90, 23));
        indicatorCombo = Kit.ComboBox(new string[0], 115, 84, 215); Controls.Add(indicatorCombo);
        indicatorCombo.SelectedIndexChanged += delegate { ShowRange(); };
        Controls.Add(Kit.Label("检测值", 18, 123, 90, 23));
        valueInput = Kit.TextBox("", 115, 120, 215, false); Controls.Add(valueInput);
        rangeInfo = Kit.Label("", 18, 158, 312, 58); rangeInfo.ForeColor = Color.DimGray; Controls.Add(rangeInfo);
        error = Kit.ErrorLabel(18, 218, 312); Controls.Add(error);
        Controls.Add(Kit.Button("评估并保存", 18, 256, 145, Evaluate));
        Controls.Add(Kit.Button("清空输入", 175, 256, 155, delegate { valueInput.Clear(); resultInfo.Text = ""; Kit.SetError(error, ""); }));
        resultInfo = Kit.Label("", 18, 302, 312, 62); resultInfo.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold); Controls.Add(resultInfo);
        Controls.Add(Kit.Button("删除选中", 18, 372, 145, Delete));
        Controls.Add(Kit.Button("导出 CSV", 175, 372, 155, delegate { Kit.ExportGrid(grid, "体检指标记录.csv"); }));
        Label tip = Kit.Label("参考范围因年龄、性别、妊娠状态、仪器和实验室方法而异，请以体检报告标注范围为准。提示仅供参考，不能用于自我诊断。", 18, 420, 312, 105); tip.ForeColor = Color.Firebrick; Controls.Add(tip);

        Controls.Add(Kit.Label("评估记录", 360, 15, 700, 24));
        grid = Kit.Grid(360, 45, 695, 600, "编号", "日期", "分组", "指标", "检测值", "单位", "参考提示");
        grid.SelectionChanged += GridSelectionChanged; Controls.Add(grid); grid.Columns[0].Visible = false;
        RefreshIndicators(); LoadData(); RefreshGrid();
    }

    Indicator SelectedIndicator()
    {
        if (indicatorCombo.SelectedItem == null) return null;
        string name = indicatorCombo.SelectedItem.ToString();
        return indicators.Find(delegate(Indicator x) { return x.Group == groupCombo.Text && x.Name == name; });
    }

    void RefreshIndicators()
    {
        indicatorCombo.Items.Clear();
        foreach (Indicator ind in indicators) if (ind.Group == groupCombo.Text) indicatorCombo.Items.Add(ind.Name);
        if (indicatorCombo.Items.Count > 0) indicatorCombo.SelectedIndex = 0;
    }

    void ShowRange()
    {
        Indicator ind = SelectedIndicator();
        if (ind == null) { rangeInfo.Text = ""; return; }
        rangeInfo.Text = string.Format("常用参考：{0}～{1} {2}{3}", ind.Low.ToString("0.##"), ind.High >= 999 ? "以上" : ind.High.ToString("0.##"), ind.Unit, ind.Note.Length == 0 ? "" : Environment.NewLine + ind.Note);
        resultInfo.Text = "";
    }

    void LoadData()
    {
        records.Clear();
        foreach (string[] r in Kit.LoadCsv(Tool, "exam_history.csv"))
        {
            ExamRecord e = new ExamRecord { Id = Kit.Get(r, 0), Date = Kit.Get(r, 1), Group = Kit.Get(r, 2), Name = Kit.Get(r, 3), Unit = Kit.Get(r, 4), Value = (double)Kit.ParseDecimal(Kit.Get(r, 5)), Result = Kit.Get(r, 6) };
            records.Add(e);
        }
    }

    void Save()
    {
        List<string[]> rows = new List<string[]>();
        foreach (ExamRecord e in records) rows.Add(new string[] { e.Id, e.Date, e.Group, e.Name, e.Unit, e.Value.ToString(CultureInfo.InvariantCulture), e.Result });
        Kit.SaveCsv(Tool, "exam_history.csv", rows);
    }

    void RefreshGrid()
    {
        grid.Rows.Clear();
        for (int i = records.Count - 1; i >= 0; i--)
        {
            ExamRecord e = records[i]; int row = grid.Rows.Add();
            grid.Rows[row].Cells[0].Value = e.Id; grid.Rows[row].Cells[1].Value = e.Date; grid.Rows[row].Cells[2].Value = e.Group; grid.Rows[row].Cells[3].Value = e.Name;
            grid.Rows[row].Cells[4].Value = e.Value; grid.Rows[row].Cells[5].Value = e.Unit; grid.Rows[row].Cells[6].Value = e.Result;
            if (e.Result == "偏高") grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(255, 215, 215);
            else if (e.Result == "偏低") grid.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(255, 240, 205);
        }
    }

    void Evaluate(object sender, EventArgs e)
    {
        Kit.SetError(error, ""); resultInfo.Text = "";
        Indicator ind = SelectedIndicator();
        if (ind == null) { Kit.SetError(error, "请选择检测指标。"); return; }
        double v;
        if (!double.TryParse(valueInput.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out v) && !double.TryParse(valueInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out v))
        { Kit.SetError(error, "请输入有效的数字检测值。"); return; }
        if (v < 0 || v > 100000) { Kit.SetError(error, "检测值超出可输入范围。"); return; }
        string result = v < ind.Low ? "偏低" : v > ind.High ? "偏高" : "正常范围";
        resultInfo.Text = string.Format("{0}：{1}（{2}）", ind.Name, result, v.ToString("0.###") + " " + ind.Unit);
        resultInfo.ForeColor = result == "正常范围" ? Color.SeaGreen : Color.Firebrick;
        records.Add(new ExamRecord { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Date = DateTime.Today.ToString("yyyy-MM-dd"), Group = ind.Group, Name = ind.Name, Unit = ind.Unit, Value = v, Result = result });
        Save(); RefreshGrid();
    }

    void Delete(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) { Kit.SetError(error, "请先选中一条评估记录。"); return; }
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= records.Count) return;
        ExamRecord target = records[records.Count - 1 - row];
        if (!Kit.DeleteConfirm(target.Name)) return;
        records.Remove(target); Save(); RefreshGrid();
    }

    void GridSelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;
        int row = grid.SelectedRows[0].Index;
        if (row < 0 || row >= records.Count) return;
        ExamRecord target = records[records.Count - 1 - row];
        if (groups.Contains(target.Group)) groupCombo.SelectedItem = target.Group;
        if (indicatorCombo.Items.Contains(target.Name)) indicatorCombo.SelectedItem = target.Name;
        valueInput.Text = target.Value.ToString("0.###");
    }
}
