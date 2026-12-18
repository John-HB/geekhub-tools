using System;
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
    const string Tool = "科研单位换算";
    ComboBox cat, from, to;
    TextBox value;
    NumericUpDown radius, rpm;
    Label err, res, res2;
    string[] units = new string[0];
    double[] factors = new double[0];

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("换算类别", 20, 22, 80, 23));
        cat = Kit.ComboBox(new string[] { "浓度（摩尔）", "压强", "能量", "放射性活度", "离心力 RPM↔RCF" }, 106, 19, 240);
        cat.SelectedIndexChanged += (s, e) => Sync();
        Controls.Add(cat);
        Controls.Add(Kit.Label("数值", 20, 62, 40, 23));
        value = Kit.TextBox("1", 70, 59, 150, false); Controls.Add(value);
        Controls.Add(Kit.Label("从", 240, 62, 24, 23));
        from = Kit.ComboBox(null, 268, 59, 150); from.SelectedIndexChanged += (s, e) => Calc(null, null); Controls.Add(from);
        Controls.Add(Kit.Label("到", 440, 62, 24, 23));
        to = Kit.ComboBox(null, 468, 59, 150); to.SelectedIndexChanged += (s, e) => Calc(null, null); Controls.Add(to);
        err = Kit.ErrorLabel(20, 96, 780); Controls.Add(err);
        Controls.Add(Kit.Button("换算", 20, 126, 100, Calc));
        res = Kit.Label("", 20, 170, 780, 30);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("离心力换算（RCF = 1.118×10⁻⁵ × r(cm) × RPM²）", 20, 216, 500, 24));
        Controls.Add(Kit.Label("转子半径 (cm)", 20, 252, 100, 23));
        radius = Kit.Number(10, 0.1m, 100, 1, 124, 249, 100); Controls.Add(radius);
        Controls.Add(Kit.Label("转速 (RPM)", 250, 252, 80, 23));
        rpm = Kit.Number(12000, 1, 200000, 0, 334, 249, 110); Controls.Add(rpm);
        Controls.Add(Kit.Button("算 RCF", 460, 247, 90, (s, e) => Centrifuge()));
        Controls.Add(Kit.Button("由 RCF 反算 RPM", 560, 247, 140, (s, e) => CentrifugeBack()));
        res2 = Kit.Label("", 20, 288, 780, 60);
        res2.ForeColor = Color.SteelBlue;
        Controls.Add(res2);
        Controls.Add(Kit.Label("说明：浓度仅支持摩尔浓度族（mol/L 及以下），质量浓度与摩尔浓度互换需已知摩尔质量；压强、能量、放射性均按 SI 与常用单位精确换算；离心反算按同一半径计算。", 20, 380, 780, 90));
        Sync();
    }

    void Sync()
    {
        Kit.SetError(err, "");
        res.Text = ""; res2.Text = "";
        bool cent = cat.SelectedIndex == 4;
        from.Enabled = !cent; to.Enabled = !cent; value.Enabled = !cent;
        radius.Enabled = cent; rpm.Enabled = cent;
        if (cent) { units = new string[0]; factors = new double[0]; from.Items.Clear(); to.Items.Clear(); return; }
        if (cat.SelectedIndex == 0)
        {
            units = new string[] { "mol/L", "mmol/L", "µmol/L", "nmol/L", "pmol/L" };
            factors = new double[] { 1, 1e-3, 1e-6, 1e-9, 1e-12 };
        }
        else if (cat.SelectedIndex == 1)
        {
            units = new string[] { "Pa", "kPa", "MPa", "bar", "atm", "mmHg", "psi" };
            factors = new double[] { 1, 1e3, 1e6, 1e5, 101325, 133.322, 6894.757 };
        }
        else if (cat.SelectedIndex == 2)
        {
            units = new string[] { "J", "kJ", "cal", "kcal", "Wh", "kWh", "eV" };
            factors = new double[] { 1, 1e3, 4.184, 4184, 3600, 3.6e6, 1.602176634e-19 };
        }
        else
        {
            units = new string[] { "Bq", "kBq", "MBq", "GBq", "Ci", "mCi", "µCi" };
            factors = new double[] { 1, 1e3, 1e6, 1e9, 3.7e10, 3.7e7, 3.7e4 };
        }
        from.Items.Clear(); to.Items.Clear();
        from.Items.AddRange(units); to.Items.AddRange(units);
        from.SelectedIndex = 0; to.SelectedIndex = 1;
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (cat.SelectedIndex == 4 || units.Length == 0) return;
        double v;
        if (!double.TryParse(value.Text.Trim(), out v)) { Kit.SetError(err, "数值格式不正确。"); res.Text = ""; return; }
        int fi = from.SelectedIndex, ti = to.SelectedIndex;
        if (fi < 0 || ti < 0) return;
        double baseVal = v * factors[fi];
        double outVal = baseVal / factors[ti];
        res.Text = value.Text.Trim() + " " + units[fi] + "  =  " + outVal.ToString("0.######E+0") + " " + units[ti] +
            "   （" + outVal.ToString("G6") + "）";
        Kit.SetError(err, "");
    }

    void Centrifuge()
    {
        Kit.SetError(err, "");
        double r = (double)radius.Value, n = (double)rpm.Value;
        double rcf = 1.118e-5 * r * n * n;
        res2.Text = string.Format("半径 {0} cm、转速 {1:N0} RPM  →  {2:N0} × g（约 {3:N0} g）\r\n静置分层/细胞沉淀常用 500-3000 g；核酸沉淀常用 12000-16000 g。", r, n, rcf, rcf);
    }

    void CentrifugeBack()
    {
        Kit.SetError(err, "");
        double r = (double)radius.Value;
        double target;
        if (!double.TryParse(value.Text.Trim(), out target) || target <= 0) { Kit.SetError(err, "先在「数值」中填入目标 RCF（×g）。"); return; }
        double n = Math.Sqrt(target / (1.118e-5 * r));
        res2.Text = string.Format("半径 {0} cm、目标 {1:N0} × g  →  需 {2:N0} RPM\r\n提示：超过转子额定转速会有炸转子风险，务必核对转子铭牌上限。", r, target, n);
    }
}
