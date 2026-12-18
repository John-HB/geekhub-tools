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
    NumericUpDown loops, acCount, kitchen, bath, lamp, socket, floorArea;
    CheckBox waterHeater, evCharger, hob;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "回路与漏保选型";
        Font = Kit.UiFont;
        ClientSize = new Size(840, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("空调回路数", 20, 22, 76, 23));
        acCount = Kit.Number(3m, 0, 10, 0, 100, 19, 60); Controls.Add(acCount);
        Controls.Add(Kit.Label("厨房回路", 176, 22, 66, 23));
        kitchen = Kit.Number(1m, 0, 4, 0, 244, 19, 60); Controls.Add(kitchen);
        Controls.Add(Kit.Label("卫生间回路", 320, 22, 76, 23));
        bath = Kit.Number(2m, 0, 4, 0, 398, 19, 60); Controls.Add(bath);
        Controls.Add(Kit.Label("照明回路", 474, 22, 66, 23));
        lamp = Kit.Number(2m, 0, 6, 0, 542, 19, 60); Controls.Add(lamp);
        Controls.Add(Kit.Label("普通插座回路", 618, 22, 90, 23));
        socket = Kit.Number(3m, 0, 10, 0, 712, 19, 60); Controls.Add(socket);
        waterHeater = new CheckBox(); waterHeater.Text = "电热水器（独立回路）"; waterHeater.Location = new Point(20, 58); waterHeater.AutoSize = true; Controls.Add(waterHeater);
        evCharger = new CheckBox(); evCharger.Text = "充电桩"; evCharger.Location = new Point(220, 58); evCharger.AutoSize = true; Controls.Add(evCharger);
        hob = new CheckBox(); hob.Text = "大功率烤箱/即热式热水器"; hob.Location = new Point(320, 58); hob.AutoSize = true; Controls.Add(hob);
        err = Kit.ErrorLabel(20, 92, 800); Controls.Add(err);
        Controls.Add(Kit.Button("生成配电方案", 20, 120, 130, Calc));
        res = Kit.Label("", 20, 160, 800, 34);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 202, 800, true);
        detail.Height = 418;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        int loops = 0;
        sb.AppendLine("回路清单（估算，单相 220V，铜芯线穿管）：");
        sb.AppendLine("  序号 | 回路 | 线径 | 断路器 | 漏保 | 说明");
        int i = 1;
        for (int k = 0; k < (int)acCount.Value; k++)
        {
            sb.AppendLine("  " + i + " | 空调 " + (k + 1) + " | 2.5 mm² | C20 | 可不带 | 1.5 匹以下可 2.5 mm²，3 匹柜机用 4 mm² + C25");
            i++;
        }
        for (int k = 0; k < (int)kitchen.Value; k++)
        {
            sb.AppendLine("  " + i + " | 厨房 " + (k + 1) + " | 4 mm² | C25 | 30 mA | 微波炉、电饭煲、洗碗机共用需算总功率");
            i++;
        }
        for (int k = 0; k < (int)bath.Value; k++)
        {
            sb.AppendLine("  " + i + " | 卫生间 " + (k + 1) + " | 2.5 mm² | C16–C20 | 30 mA 必装 | 浴霸另算，电热水器单独回路");
            i++;
        }
        for (int k = 0; k < (int)lamp.Value; k++)
        {
            sb.AppendLine("  " + i + " | 照明 " + (k + 1) + " | 1.5 mm² | C10 | 可不带 | 单回路灯具不超过 25 盏、功率 ≤1 kW");
            i++;
        }
        for (int k = 0; k < (int)socket.Value; k++)
        {
            sb.AppendLine("  " + i + " | 普通插座 " + (k + 1) + " | 2.5 mm² | C16–C20 | 30 mA 建议 | 单回路插座不超过 10 个");
            i++;
        }
        if (waterHeater.Checked)
        {
            sb.AppendLine("  " + i + " | 电热水器 | 4 mm² | C25 | 30 mA 必装 | 2 kW 以上必须独立回路，建议 6 mm² + C32");
            i++;
        }
        if (hob.Checked)
        {
            sb.AppendLine("  " + i + " | 大功率厨电 | 6 mm² | C32–C40 | 30 mA | 即热式热水器 8 kW 需 6 mm² + C40，单独计量");
            i++;
        }
        if (evCharger.Checked)
        {
            sb.AppendLine("  " + i + " | 充电桩 | 6 mm² | C40 | 30 mA A 型 | 7 kW 交流桩需 6 mm²，建议专用电表与独立漏保");
            i++;
        }
        loops = i - 1;
        sb.AppendLine();
        sb.AppendLine("二级配电：");
        sb.AppendLine("  总开关 " + (loops > 12 ? "C63 2P" : "C50 2P") + "（按总功率估：" + (loops * 2.2).ToString("0") + " kW 量级），带过欠压保护；");
        sb.AppendLine("  照明与空调回路可不带漏保，插座、厨房、卫生间必须带 30 mA 漏保；");
        sb.AppendLine("  漏保动作电流 30 mA / 动作时间 ≤0.1 s，每月按一次试验按钮。");
        sb.AppendLine();
        sb.AppendLine("注意事项：");
        sb.AppendLine("  · 回路数不是越多越好，但插座回路超过 10 个插座或线路超过 30 m 就要拆分；");
        sb.AppendLine("  · 断路器额定电流必须小于导线载流量（2.5 mm² 配 C20、4 mm² 配 C25），否则线烧了闸不跳；");
        sb.AppendLine("  · 厨房与卫生间插座要带防溅盒，插座底边距地 1.3 m（厨房台面上 0.3 m）；");
        sb.AppendLine("  · 强电箱内零线排与地线排必须分开，地线不得串接开关；");
        sb.AppendLine("  · 以上为估算方案，实际须由持证电工按 GB 50303 / GB 50054 设计与验收。");
        detail.Text = sb.ToString();
        res.Text = "共 " + loops + " 个回路｜总开 C" + (loops > 12 ? "63" : "50") + " 2P｜插座类回路均配 30 mA 漏保";
    }
}
