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
    NumericUpDown cap, load;
    ComboBox water, soil, kind;
    CheckBox preWash;
    Label err, res;
    TextBox detail;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "洗衣液配比与用量计算";
        Font = Kit.UiFont;
        ClientSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("洗衣机容量 (kg)", 20, 22, 110, 23));
        cap = Kit.Number(8m, 1, 30, 1, 134, 19, 80); Controls.Add(cap);
        Controls.Add(Kit.Label("本次衣物干重 (kg)", 236, 22, 120, 23));
        load = Kit.Number(4m, 0.5m, 30, 1, 360, 19, 80); Controls.Add(load);
        Controls.Add(Kit.Label("水质硬度", 20, 60, 70, 23));
        water = Kit.ComboBox(new string[] { "软水", "中等", "硬水" }, 92, 57, 90); Controls.Add(water);
        Controls.Add(Kit.Label("污渍程度", 200, 60, 70, 23));
        soil = Kit.ComboBox(new string[] { "轻度", "一般", "重度" }, 272, 57, 90); Controls.Add(soil);
        Controls.Add(Kit.Label("洗涤剂类型", 380, 60, 70, 23));
        kind = Kit.ComboBox(new string[] { "普通洗衣液", "浓缩洗衣液", "洗衣凝珠(按颗)" }, 454, 57, 130); Controls.Add(kind);
        preWash = new CheckBox();
        preWash.Text = "先用预涂/浸泡处理";
        preWash.Location = new System.Drawing.Point(600, 58);
        preWash.AutoSize = true;
        Controls.Add(preWash);
        err = Kit.ErrorLabel(20, 94, 780); Controls.Add(err);
        Controls.Add(Kit.Button("计算用量", 20, 122, 110, Calc));
        res = Kit.Label("", 20, 162, 780, 34);
        res.Font = new System.Drawing.Font("Microsoft YaHei UI", 13F, System.Drawing.FontStyle.Bold);
        res.ForeColor = System.Drawing.Color.SeaGreen;
        Controls.Add(res);
        detail = Kit.TextBox("", 20, 204, 780, true);
        detail.Height = 392;
        detail.ReadOnly = true;
        detail.ScrollBars = ScrollBars.Vertical;
        Controls.Add(detail);
        Calc(null, null);
    }

    void Calc(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        double c = (double)cap.Value;
        double l = (double)load.Value;
        if (l > c * 1.05) Kit.SetError(err, "衣物干重已超过机器容量，建议分成两次洗涤。");
        double baseMl = l * 9.0;
        double waterF = water.SelectedIndex == 0 ? 0.9 : (water.SelectedIndex == 1 ? 1.0 : 1.15);
        double soilF = soil.SelectedIndex == 0 ? 0.85 : (soil.SelectedIndex == 1 ? 1.0 : 1.25);
        double kindF = kind.SelectedIndex == 1 ? 0.5 : 1.0;
        double ml = baseMl * waterF * soilF * kindF;
        if (preWash.Checked) ml *= 0.95;
        double fill = l / c * 100;
        string unit;
        if (kind.SelectedIndex == 2)
        {
            double pods = Math.Max(1, Math.Round(l / 4.0));
            res.Text = "建议用量：约 " + pods.ToString("0") + " 颗洗衣凝珠";
            unit = pods.ToString("0") + " 颗";
        }
        else
        {
            res.Text = "建议用量：约 " + ml.ToString("0") + " ml（" + (ml / 15).ToString("0.0") + " 瓶盖，按 15 ml/盖）";
            unit = ml.ToString("0") + " ml";
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("一、参数");
        sb.AppendLine("  机器容量 " + c.ToString("0.0") + " kg，本次衣物 " + l.ToString("0.0") + " kg，装载率约 " + fill.ToString("0") + "%。");
        sb.AppendLine("  水质：" + water.SelectedItem + "（系数 ×" + waterF.ToString("0.00") + "）；污渍：" + soil.SelectedItem + "（×" + soilF.ToString("0.00") + "）；剂型：" + kind.SelectedItem + "（×" + kindF.ToString("0.00") + "）。");
        sb.AppendLine("  基准量为每公斤干衣 9 ml（普通洗衣液常规浓度）。");
        sb.AppendLine();
        sb.AppendLine("二、推荐做法");
        sb.AppendLine("  1. 洗涤剂用量：" + unit + "，先倒入投放盒或用稀释液预溶，避免直接倒在衣物上。");
        sb.AppendLine("  2. 装载：衣物松散放入，留出一掌高度；" + (fill > 85 ? "当前装载偏满，脱水与漂洗效果会下降。" : "装载量适中。"));
        sb.AppendLine("  3. 程序：棉麻/" + (soil.SelectedIndex == 2 ? "强力洗 + 加漂一次" : "标准洗") + "，" + (water.SelectedIndex == 2 ? "硬水建议水温 40℃ 并加 10 g 软水剂。" : "水温 30–40℃ 即可。"));
        sb.AppendLine("  4. 漂洗：" + (soil.SelectedIndex == 2 || water.SelectedIndex == 2 ? "建议增加一次漂洗，减少残留。" : "默认漂洗次数足够。"));
        sb.AppendLine("  5. 柔顺剂：约 " + (l * 3).ToString("0") + " ml，只倒入柔顺剂格，勿与洗衣液混用。");
        sb.AppendLine();
        sb.AppendLine("三、注意事项");
        sb.AppendLine("  · 羊毛、真丝、羽绒请改用专用洗涤剂，用量取本结果的一半。");
        sb.AppendLine("  · 浓缩洗衣液按体积减半即可，不要同时加普通洗衣液。");
        sb.AppendLine("  · 用量随品牌浓度不同有差异，首次使用以瓶身标注为准，本结果仅作参考。");
        detail.Text = sb.ToString();
    }
}
