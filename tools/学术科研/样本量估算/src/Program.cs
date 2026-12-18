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
    const string Tool = "样本量估算";
    ComboBox scene, alphaBox, powerBox;
    NumericUpDown d1, p1, p2, r, drop;
    Label err, res;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("研究场景", 20, 20, 90, 23));
        scene = Kit.ComboBox(new string[] { "两独立样本均值比较", "两独立样本比例比较", "相关分析（Pearson r）" }, 120, 17, 260);
        scene.SelectedIndexChanged += (s, e) => Sync();
        Controls.Add(scene);
        Controls.Add(Kit.Label("显著性水平 α", 20, 58, 110, 23));
        alphaBox = Kit.ComboBox(new string[] { "0.05（双侧 z=1.96）", "0.01（双侧 z=2.576）", "0.10（双侧 z=1.645）" }, 130, 55, 220);
        Controls.Add(alphaBox);
        Controls.Add(Kit.Label("检验功效 1-β", 20, 96, 110, 23));
        powerBox = Kit.ComboBox(new string[] { "0.80（z=0.842）", "0.90（z=1.282）", "0.95（z=1.645）" }, 130, 93, 220);
        Controls.Add(powerBox);
        Controls.Add(Kit.Label("效应量 d", 20, 134, 110, 23));
        d1 = Kit.Number(0.5m, 0.01m, 10m, 2, 130, 131, 140); Controls.Add(d1);
        Controls.Add(Kit.Label("（0.2 小 / 0.5 中 / 0.8 大）", 280, 134, 240, 23));
        Controls.Add(Kit.Label("组 1 比例 p1", 20, 172, 110, 23));
        p1 = Kit.Number(0.30m, 0.001m, 0.999m, 3, 130, 169, 140); Controls.Add(p1);
        Controls.Add(Kit.Label("组 2 比例 p2", 20, 210, 110, 23));
        p2 = Kit.Number(0.50m, 0.001m, 0.999m, 3, 130, 207, 140); Controls.Add(p2);
        Controls.Add(Kit.Label("相关系数 r", 20, 248, 110, 23));
        r = Kit.Number(0.30m, 0.01m, 0.99m, 2, 130, 245, 140); Controls.Add(r);
        Controls.Add(Kit.Label("预计失访率 %", 20, 286, 110, 23));
        drop = Kit.Number(10, 0, 80, 0, 130, 283, 140); Controls.Add(drop);
        err = Kit.ErrorLabel(20, 320, 700); Controls.Add(err);
        Controls.Add(Kit.Button("估算样本量", 20, 356, 130, Calc));
        res = Kit.Label("", 20, 400, 700, 130);
        res.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        Controls.Add(Kit.Label("公式：均值比较 n/组 = 2(zα+zβ)²/d²；比例比较 n/组 = (zα+zβ)²[p1(1-p1)+p2(1-p2)]/(p1-p2)²；相关 n = [(zα+zβ)/zr]²+3，zr = 0.5·ln[(1+r)/(1-r)]。结果为理论下限，仅供参考。", 20, 470, 700, 80));
        Sync();
    }

    void Sync()
    {
        int i = scene.SelectedIndex;
        d1.Enabled = i == 0;
        p1.Enabled = i == 1; p2.Enabled = i == 1;
        r.Enabled = i == 2;
        Kit.SetError(err, "");
        res.Text = "";
    }

    double ZAlpha()
    {
        if (alphaBox.SelectedIndex == 1) return 2.576;
        if (alphaBox.SelectedIndex == 2) return 1.645;
        return 1.96;
    }

    double ZBeta()
    {
        if (powerBox.SelectedIndex == 1) return 1.282;
        if (powerBox.SelectedIndex == 2) return 1.645;
        return 0.842;
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        res.Text = "";
        double za = ZAlpha(), zb = ZBeta(), n = 0;
        string detail = "";
        if (scene.SelectedIndex == 0)
        {
            double d = (double)d1.Value;
            if (d <= 0) { Kit.SetError(err, "效应量 d 必须大于 0。"); return; }
            n = 2 * Math.Pow(za + zb, 2) / (d * d);
            detail = string.Format("效应量 d={0:F2}，按两组等样本、双侧检验估算。", d);
        }
        else if (scene.SelectedIndex == 1)
        {
            double a = (double)p1.Value, b = (double)p2.Value;
            if (Math.Abs(a - b) < 0.0005) { Kit.SetError(err, "两组比例差过小，样本量会趋于无穷，请调整 p1 与 p2。"); return; }
            n = Math.Pow(za + zb, 2) * (a * (1 - a) + b * (1 - b)) / Math.Pow(a - b, 2);
            detail = string.Format("p1={0:F3}、p2={1:F3}，差值 {2:F3}。", a, b, Math.Abs(a - b));
        }
        else
        {
            double rv = (double)r.Value;
            if (rv >= 0.999) { Kit.SetError(err, "相关系数过接近 1，请调整 r。"); return; }
            double zr = 0.5 * Math.Log((1 + rv) / (1 - rv));
            n = Math.Pow((za + zb) / zr, 2) + 3;
            detail = string.Format("相关系数 r={0:F2}（Fisher z={1:F3}）。", rv, zr);
        }
        int per = (int)Math.Ceiling(n);
        double dropout = (double)drop.Value / 100.0;
        int inflate = dropout > 0 ? (int)Math.Ceiling(per / (1 - dropout)) : per;
        string unit = scene.SelectedIndex == 2 ? "总样本量" : "每组样本量";
        string total = scene.SelectedIndex == 2 ? "合计 " + inflate + " 例" : "合计 " + (inflate * 2) + " 例";
        res.Text = string.Format("建议{0}：{1} 例{2}考虑 {3:F0}% 失访后：{4} 例（{5}）{6}{7}",
            unit, per, Environment.NewLine, (double)drop.Value, inflate, total, Environment.NewLine, detail);
    }
}
