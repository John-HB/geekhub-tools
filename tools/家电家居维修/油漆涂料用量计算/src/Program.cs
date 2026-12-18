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
    NumericUpDown wall, ceil, doors, windows, coats, tile;
    ComboBox paint, room;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "油漆涂料用量计算";
        Font = Kit.UiFont;
        ClientSize = new Size(840, 650);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("墙面周长 m", 20, 22, 80, 23));
        wall = Kit.Number(16m, 2, 500, 1, 104, 19, 80); Controls.Add(wall);
        Controls.Add(Kit.Label("层高 m", 194, 22, 50, 23));
        ceil = Kit.Number(2.8m, 2, 8, 1, 246, 19, 70); Controls.Add(ceil);
        Controls.Add(Kit.Label("门数", 326, 22, 40, 23));
        doors = Kit.Number(1m, 0, 20, 0, 368, 19, 60); Controls.Add(doors);
        Controls.Add(Kit.Label("窗数", 438, 22, 40, 23));
        windows = Kit.Number(2m, 0, 30, 0, 480, 19, 60); Controls.Add(windows);
        Controls.Add(Kit.Label("涂刷遍数", 20, 60, 66, 23));
        coats = Kit.Number(2m, 1, 5, 0, 88, 57, 60); Controls.Add(coats);
        Controls.Add(Kit.Label("涂料类型", 164, 60, 66, 23));
        paint = Kit.ComboBox(new string[] { "乳胶漆（10 m²/L/遍）", "防水涂料（1.5 kg/m²）", "木器漆（12 m²/L/遍）" }, 232, 57, 200); Controls.Add(paint);
        Controls.Add(Kit.Label("是否含吊顶", 444, 60, 80, 23));
        room = Kit.ComboBox(new string[] { "否", "是" }, 526, 57, 80); Controls.Add(room);
        Controls.Add(Kit.Label("已扣瓷砖面积 m²", 620, 60, 110, 23));
        tile = Kit.Number(0m, 0, 500, 1, 732, 57, 70); Controls.Add(tile);
        err = Kit.ErrorLabel(20, 94, 800); Controls.Add(err);
        Controls.Add(Kit.Button("计算用量", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 800, 34);
        res.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 204, 800, true);
        detail.Height = 406;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double p = (double)wall.Value, h = (double)ceil.Value;
        double wallArea = p * h - (double)doors.Value * 1.8 - (double)windows.Value * 1.5 - (double)tile.Value;
        if (wallArea < 0) wallArea = 0;
        double area;
        int type = paint.SelectedIndex;
        if (type == 1)
        {
            area = wallArea;
            double kg = area * 1.5 * (double)coats.Value * 1.05;
            res.Text = "施工面积 " + area.ToString("0.0") + " m²｜需防水涂料约 " + kg.ToString("0.0") + " kg（含 5% 损耗）";
            System.Text.StringBuilder s2 = new System.Text.StringBuilder();
            s2.AppendLine("一、面积");
            s2.AppendLine("  墙面 " + p.ToString("0.0") + " × " + h.ToString("0.0") + " = " + (p * h).ToString("0.0") + " m²，扣门窗 " +
                ((double)doors.Value * 1.8 + (double)windows.Value * 1.5).ToString("0.0") + " m²，扣瓷砖 " + ((double)tile.Value).ToString("0.0") + " m²，净 " + area.ToString("0.0") + " m²。");
            s2.AppendLine();
            s2.AppendLine("二、用法");
            s2.AppendLine("  按 1.5 kg/m²/遍、共 " + ((int)coats.Value) + " 遍，加 5% 损耗，需 " + kg.ToString("0.0") + " kg。");
            s2.AppendLine("  常见规格 20 kg/桶 → 约 " + Math.Ceiling(kg / 20).ToString("0") + " 桶；18 kg/桶 → 约 " + Math.Ceiling(kg / 18).ToString("0") + " 桶。");
            s2.AppendLine("  建议分 2 遍交叉涂刷，第一遍表干（约 4 小时）后再刷第二遍。");
            s2.AppendLine();
            s2.AppendLine("三、施工提醒");
            s2.AppendLine("  · 基层含水率 <9%、无浮灰空鼓，阴阳角做圆弧；");
            s2.AppendLine("  · 卫生间淋浴区建议刷到 1.8 m 高，其余墙面 30 cm；");
            s2.AppendLine("  · 闭水试验 24 小时无渗漏再做保护层。");
            detail.Text = s2.ToString();
            return;
        }
        area = wallArea + (room.SelectedIndex == 1 ? 0 : 0);
        double l = area / (type == 2 ? 12.0 : 10.0) * (double)coats.Value * 1.1;
        res.Text = "施工面积 " + area.ToString("0.0") + " m²｜需 " + (type == 2 ? "木器漆" : "乳胶漆") + "约 " + l.ToString("0.1") + " L（含 10% 损耗）";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、面积计算");
        sb.AppendLine("  墙面周长 " + p.ToString("0.0") + " m × 层高 " + h.ToString("0.0") + " m = " + (p * h).ToString("0.0") + " m²。");
        sb.AppendLine("  扣除门（" + ((int)doors.Value) + " × 1.8 m²）与窗（" + ((int)windows.Value) + " × 1.5 m²）及已贴瓷砖 " + ((double)tile.Value).ToString("0.0") + " m²。");
        sb.AppendLine("  顶面如需涂刷，请把顶面面积另加（约等于地面面积）。");
        sb.AppendLine("  净施工面积 " + area.ToString("0.0") + " m²。");
        sb.AppendLine();
        sb.AppendLine("二、用量");
        sb.AppendLine("  单遍涂布率 " + (type == 2 ? "12" : "10") + " m²/L，" + ((int)coats.Value) + " 遍，加 10% 损耗 → " + l.ToString("0.1") + " L。");
        sb.AppendLine("  常见规格：5 L/桶 → 约 " + Math.Ceiling(l / 5).ToString("0") + " 桶；15 L/桶 → 约 " + Math.Ceiling(l / 15).ToString("0") + " 桶；18 L/桶 → 约 " + Math.Ceiling(l / 18).ToString("0") + " 桶。");
        sb.AppendLine("  底漆按面漆用量的 1/3 估算：约 " + (l / 3).ToString("0.1") + " L。");
        sb.AppendLine();
        sb.AppendLine("三、配色与施工");
        sb.AppendLine("  · 深色漆覆盖力差，通常需多刷一遍，用量上浮 15–20%；");
        sb.AppendLine("  · 同一房间一次调足量，避免分批调色出现色差；");
        sb.AppendLine("  · 腻子干透、打磨后刷底漆一遍，面漆两遍，间隔 2–4 小时；");
        sb.AppendLine("  · 刷完保持通风 7 天再入住，有孕婴建议延长至 1 个月并做甲醛检测。");
        detail.Text = sb.ToString();
    }
}
