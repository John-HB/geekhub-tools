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
    const string Tool = "试剂配制计算";
    NumericUpDown c1, c2, v2, mw;
    ComboBox mode;
    Label err;
    TextBox res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(780, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("计算模式", 20, 22, 80, 23));
        mode = Kit.ComboBox(new string[] { "母液稀释（由母液配目标浓度）", "固体称量（由质量浓度算称样量）" }, 110, 19, 330);
        mode.SelectedIndexChanged += (s, e) => Sync();
        Controls.Add(mode);
        Controls.Add(Kit.Label("母液浓度 (mM)", 20, 62, 120, 23));
        c1 = Kit.Number(1000m, 0.0001m, 1000000m, 4, 150, 59, 140); Controls.Add(c1);
        Controls.Add(Kit.Label("目标浓度 (mM)", 20, 100, 120, 23));
        c2 = Kit.Number(10m, 0.0001m, 1000000m, 4, 150, 97, 140); Controls.Add(c2);
        Controls.Add(Kit.Label("目标体积 (mL)", 20, 138, 120, 23));
        v2 = Kit.Number(50m, 0.001m, 100000m, 3, 150, 135, 140); Controls.Add(v2);
        Controls.Add(Kit.Label("摩尔质量 (g/mol)", 20, 176, 120, 23));
        mw = Kit.Number(58.44m, 0.001m, 100000m, 3, 150, 173, 140); Controls.Add(mw);
        Controls.Add(Kit.Label("（固体称量模式使用；NaCl 约 58.44，Tris 约 121.14）", 300, 176, 460, 23));
        err = Kit.ErrorLabel(20, 212, 740); Controls.Add(err);
        Controls.Add(Kit.Button("计算", 20, 242, 110, Run));
        Controls.Add(Kit.Button("清空结果", 140, 242, 100, (s, e) => { res.Text = ""; Kit.SetError(err, ""); }));
        res = Kit.TextBox("", 20, 288, 740, true);
        res.Height = 270;
        res.ReadOnly = true;
        res.ScrollBars = ScrollBars.Vertical;
        Controls.Add(res);
        Sync();
    }

    void Sync()
    {
        bool solid = mode.SelectedIndex == 1;
        mw.Enabled = solid;
        c1.Enabled = !solid;
        Kit.SetError(err, "");
        res.Text = "";
    }

    void Run(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        res.Text = "";
        double v = (double)v2.Value;
        if (mode.SelectedIndex == 0)
        {
            double from = (double)c1.Value, to = (double)c2.Value;
            if (to > from) { Kit.SetError(err, "目标浓度不能高于母液浓度，请改用固体称量模式。"); return; }
            double need = to * v / from;
            double dil = from / to;
            res.Text = string.Format(
                "配制 {0} mL、{1} mM 的工作液：\r\n\r\n" +
                "  取母液（{2} mM）：{3:F4} mL（约 {4:F2} µL）\r\n" +
                "  加入溶剂定容至：{0} mL\r\n" +
                "  稀释倍数：{5:F2} 倍（1:{5:F2}）\r\n\r\n" +
                "操作建议：先在离心管/量筒中加入约 70% 体积溶剂，再加入母液，最后定容并混匀；\r\n" +
                "易挥发或见光分解的试剂需现配现用，配好后标注浓度、配制日期与配制人。",
                v, to, from, need, need * 1000, dil);
        }
        else
        {
            double mm = (double)c2.Value, m = (double)mw.Value;
            double grams = mm / 1000.0 * v / 1000.0 * m;
            res.Text = string.Format(
                "配制 {0} mL、{1} mM 溶液（摩尔质量 {2} g/mol）：\r\n\r\n" +
                "  理论称样量：{3:F4} g（{4:F2} mg）\r\n" +
                "  建议实际称量：{5:F4} g（考虑天平精度与纯度，可按实际称量反算体积）\r\n\r\n" +
                "反算：若实际称取 m 克，则定容体积 V = m / (M × C) 升。\r\n" +
                "注意：称量前确认试剂纯度（如 ≥99.5%）与是否含结晶水，必要时按纯度折算。",
                v, mm, m, grams, grams * 1000, grams);
        }
    }
}
