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
    NumericUpDown area, height, persons, floor;
    ComboBox orient, window, insulation;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "空调制冷量与房间面积匹配";
        Font = Kit.UiFont;
        ClientSize = new Size(840, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("房间面积 m²", 20, 22, 90, 23));
        area = Kit.Number(15m, 3, 500, 1, 114, 19, 80); Controls.Add(area);
        Controls.Add(Kit.Label("层高 m", 204, 22, 50, 23));
        height = Kit.Number(2.8m, 2, 6, 1, 256, 19, 70); Controls.Add(height);
        Controls.Add(Kit.Label("朝向", 336, 22, 40, 23));
        orient = Kit.ComboBox(new string[] { "北", "东", "南", "西", "顶楼/西晒" }, 378, 19, 110); Controls.Add(orient);
        Controls.Add(Kit.Label("窗户", 20, 60, 40, 23));
        window = Kit.ComboBox(new string[] { "小窗", "普通", "落地窗" }, 62, 57, 100); Controls.Add(window);
        Controls.Add(Kit.Label("保温", 174, 60, 40, 23));
        insulation = Kit.ComboBox(new string[] { "较好", "一般", "较差" }, 216, 57, 100); Controls.Add(insulation);
        Controls.Add(Kit.Label("常驻人数", 328, 60, 66, 23));
        persons = Kit.Number(2m, 1, 20, 0, 396, 57, 60); Controls.Add(persons);
        Controls.Add(Kit.Label("所在楼层", 468, 60, 66, 23));
        floor = Kit.Number(3m, 1, 60, 0, 536, 57, 60); Controls.Add(floor);
        err = Kit.ErrorLabel(20, 94, 800); Controls.Add(err);
        Controls.Add(Kit.Button("计算冷量", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 800, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 204, 800, true);
        detail.Height = 396;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double a = (double)area.Value;
        double h = (double)height.Value;
        int oi = orient.SelectedIndex;
        double wPer = 120;
        if (oi == 1) wPer = 130;
        else if (oi == 2) wPer = 145;
        else if (oi == 3) wPer = 165;
        else if (oi == 4) wPer = 190;
        wPer *= window.SelectedIndex == 0 ? 0.92 : (window.SelectedIndex == 2 ? 1.12 : 1.0);
        wPer *= insulation.SelectedIndex == 0 ? 0.9 : (insulation.SelectedIndex == 2 ? 1.15 : 1.0);
        wPer *= h > 2.8 ? (1 + (h - 2.8) * 0.08) : 1.0;
        double load = a * wPer + (double)persons.Value * 130 + 150;
        double hp = load / 2324.0;
        double[] caps = new double[] { 2324, 2500, 2600, 3200, 3500, 5000, 5100, 7100, 7200, 12000 };
        double pick = caps[caps.Length - 1];
        foreach (double c in caps) if (c >= load * 1.1) { pick = c; break; }
        res.Text = "估算冷负荷 " + load.ToString("0") + " W（" + (wPer).ToString("0") + " W/m²）｜建议 " + Hp(pick) + "（" + pick.ToString("0") + " W）";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、负荷构成");
        sb.AppendLine("  面积 " + a.ToString("0.0") + " m² × 单位冷负荷 " + wPer.ToString("0") + " W/m² = " + (a * wPer).ToString("0") + " W；");
        sb.AppendLine("  人员 " + ((int)persons.Value) + " 人 × 130 W = " + ((double)persons.Value * 130).ToString("0") + " W；照明与其他 +150 W。");
        sb.AppendLine("  合计 " + load.ToString("0") + " W ≈ " + (load / 2324).ToString("0.0") + " 匹（1 匹 ≈ 2324 W 制冷量）。");
        sb.AppendLine();
        sb.AppendLine("二、选型建议");
        sb.AppendLine("  按 10% 余量取整，推荐 " + Hp(pick) + "（额定制冷量约 " + pick.ToString("0") + " W）。");
        if (floor.Value == 1) sb.AppendLine("  一层或有返潮问题，除湿需求高，可上浮半档并优先选带独立除湿的机型。");
        if (oi == 4) sb.AppendLine("  顶楼/西晒房间热负荷大，建议再上浮 10–15%，或加装遮阳。");
        sb.AppendLine("  匹数不是越大越好：过大会频繁启停、除湿差、体感忽冷忽热，变频机按 1.1 倍余量足够。");
        sb.AppendLine();
        sb.AppendLine("三、安装与使用");
        sb.AppendLine("  挂机内机距顶 ≥15 cm、距侧墙 ≥15 cm，室外机前方留 30 cm 散热空间；");
        sb.AppendLine("  制冷设定 26℃、风速自动最省电，每降 1℃ 约多耗 7–10% 电；");
        sb.AppendLine("  每年清洗滤网 2–3 次，用 3 年以上建议深度清洗蒸发器。");
        sb.AppendLine();
        sb.AppendLine("四、能耗粗算");
        sb.AppendLine("  变频机按额定功率约 " + (pick / 3.2).ToString("0") + " W 计，日均运行 8 小时、负载率 60%，日耗电约 " +
            (pick / 3.2 * 8 * 0.6 / 1000).ToString("0.0") + " 度。");
        detail.Text = sb.ToString();
    }

    static string Hp(double w)
    {
        double hp = w / 2324.0;
        if (hp < 1.15) return "1 匹";
        if (hp < 1.4) return "大 1 匹";
        if (hp < 1.6) return "1.5 匹";
        if (hp < 2.2) return "2 匹";
        if (hp < 2.7) return "2.5 匹";
        if (hp < 3.3) return "3 匹";
        return "5 匹";
    }
}
