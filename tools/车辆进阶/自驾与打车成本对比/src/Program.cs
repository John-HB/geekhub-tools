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
    NumericUpDown km, fc, fuelPrice, toll, park, taxiStart, taxiPer, taxiExtra;
    ComboBox scene;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "自驾与打车成本对比";
        Font = Kit.UiFont;
        ClientSize = new Size(860, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("单程距离 km", 20, 22, 86, 23));
        km = Kit.Number(20m, 0.5m, 2000, 1, 108, 19, 80); Controls.Add(km);
        Controls.Add(Kit.Label("油耗 L/100km", 196, 22, 90, 23));
        fc = Kit.Number(8m, 1, 30, 1, 288, 19, 70); Controls.Add(fc);
        Controls.Add(Kit.Label("油价 元/L", 366, 22, 70, 23));
        fuelPrice = Kit.Number(7.8m, 3, 15, 2, 438, 19, 70); Controls.Add(fuelPrice);
        Controls.Add(Kit.Label("过路费 元", 516, 22, 70, 23));
        toll = Kit.Number(0m, 0, 5000, 1, 588, 19, 80); Controls.Add(toll);
        Controls.Add(Kit.Label("停车费 元", 20, 60, 70, 23));
        park = Kit.Number(10m, 0, 500, 1, 92, 57, 80); Controls.Add(park);
        Controls.Add(Kit.Label("打车起步价", 180, 60, 80, 23));
        taxiStart = Kit.Number(10m, 0, 100, 1, 262, 57, 70); Controls.Add(taxiStart);
        Controls.Add(Kit.Label("每公里", 340, 60, 50, 23));
        taxiPer = Kit.Number(2.3m, 0.5m, 20, 2, 392, 57, 70); Controls.Add(taxiPer);
        Controls.Add(Kit.Label("其他附加", 470, 60, 66, 23));
        taxiExtra = Kit.Number(1m, 0, 100, 1, 538, 57, 70); Controls.Add(taxiExtra);
        Controls.Add(Kit.Label("场景", 616, 60, 40, 23));
        scene = Kit.ComboBox(new string[] { "单次出行", "每周通勤", "每月通勤" }, 658, 57, 110); Controls.Add(scene);
        err = Kit.ErrorLabel(20, 94, 820); Controls.Add(err);
        Controls.Add(Kit.Button("对比成本", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 820, 34);
        res.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        res.ForeColor = Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 204, 820, true);
        detail.Height = 416;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double d = (double)km.Value;
        double fuel = d / 100.0 * (double)fc.Value * (double)fuelPrice.Value;
        double drive = fuel + (double)toll.Value + (double)park.Value;
        double taxi = (double)taxiStart.Value + d * (double)taxiPer.Value + (double)taxiExtra.Value;
        if (taxi < (double)taxiStart.Value) taxi = (double)taxiStart.Value;
        int times = scene.SelectedIndex == 0 ? 1 : (scene.SelectedIndex == 1 ? 2 : 44);
        string unit = scene.SelectedIndex == 0 ? "单次" : (scene.SelectedIndex == 1 ? "每周往返" : "每月通勤（44 趟）");
        double ds = drive * times, ts = taxi * times;
        res.Text = unit + "：自驾 " + ds.ToString("0.0") + " 元｜打车 " + ts.ToString("0.0") + " 元｜" +
            (ds < ts ? "自驾省 " + (ts - ds).ToString("0.0") + " 元" : "打车省 " + (ds - ts).ToString("0.0") + " 元");
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、单程成本拆解");
        sb.AppendLine("  自驾：油费 " + fuel.ToString("0.00") + "（" + d.ToString("0.0") + " km × " + ((double)fc.Value).ToString("0.0") + " L/100km × " +
            ((double)fuelPrice.Value).ToString("0.00") + " 元）＋ 过路 " + ((double)toll.Value).ToString("0.0") + " ＋ 停车 " + ((double)park.Value).ToString("0.0") + " = " + drive.ToString("0.00") + " 元");
        sb.AppendLine("  打车：起步 " + ((double)taxiStart.Value).ToString("0.0") + " ＋ " + d.ToString("0.0") + " km × " + ((double)taxiPer.Value).ToString("0.00") + " ＋ 附加 " +
            ((double)taxiExtra.Value).ToString("0.0") + " = " + taxi.ToString("0.00") + " 元");
        sb.AppendLine("  单程差额 " + Math.Abs(drive - taxi).ToString("0.00") + " 元（" + (drive < taxi ? "自驾更便宜" : "打车更便宜") + "）");
        sb.AppendLine();
        sb.AppendLine("二、" + unit + "合计");
        sb.AppendLine("  自驾 " + ds.ToString("0.00") + " 元，打车 " + ts.ToString("0.00") + " 元，差 " + Math.Abs(ds - ts).ToString("0.00") + " 元。");
        sb.AppendLine("  按 " + times + " 次计（" + unit + "）。");
        sb.AppendLine();
        sb.AppendLine("三、别忘了隐性成本");
        sb.AppendLine("  自驾还有折旧与保养：按 15 万元车、10 年折旧计，每公里折旧约 0.75–1.0 元；");
        sb.AppendLine("  本次 " + d.ToString("0.0") + " km 对应隐性成本约 " + (d * 0.85).ToString("0.0") + " 元，计入后自驾实为 " + (drive + d * 0.85).ToString("0.00") + " 元；");
        sb.AppendLine("  打车不含保险、年检、违章与找车位的时间成本，短途与市区拥堵时优势明显。");
        sb.AppendLine();
        sb.AppendLine("四、决策建议");
        sb.AppendLine("  · 单程 <5 km 且停车难：打车/骑行更划算；");
        sb.AppendLine("  · 单程 5–30 km 且需多点办事：自驾灵活度更高；");
        sb.AppendLine("  · 通勤固定路线且单程 >25 km：可对比地铁+打车组合；");
        sb.AppendLine("  · 长途（>200 km）：高铁+当地打车常比自驾省时省钱。");
        detail.Text = sb.ToString();
    }
}
