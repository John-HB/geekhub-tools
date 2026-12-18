using System;
using System.Drawing;
using System.Windows.Forms;

// 穿衣建议：温度 + 风力等级 + 天气 → 分级穿衣建议 + 风寒体感修正
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private NumericUpDown numTemp;
    private ComboBox cboWind, cboWeather;
    private TextBox txtOut;
    private Label lblHint;

    // 蒲福风级对应风速（米/秒，取区间中值）
    private static readonly double[] WindSpeed = { 0, 0.9, 2.5, 4.5, 6.7, 9.4, 12.3, 15.5, 18.9, 22.6, 26.5, 30.6, 34.8 };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "穿衣建议";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(600, 560);
        Size = new Size(620, 580);

        var l1 = new Label { Text = "气温（°C）：", AutoSize = true, Location = new Point(18, 30) };
        numTemp = new NumericUpDown { Location = new Point(110, 26), Width = 90, Minimum = -40, Maximum = 50, DecimalPlaces = 1, Value = 10 };
        var l2 = new Label { Text = "风力等级：", AutoSize = true, Location = new Point(230, 30) };
        cboWind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(305, 26), Width = 90 };
        for (int i = 0; i <= 12; i++) cboWind.Items.Add(i + " 级");
        cboWind.SelectedIndex = 3;
        var l3 = new Label { Text = "天气：", AutoSize = true, Location = new Point(430, 30) };
        cboWeather = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(478, 26), Width = 100 };
        cboWeather.Items.AddRange(new object[] { "晴", "多云", "阴", "小雨", "大雨", "雪" });
        cboWeather.SelectedIndex = 0;

        var btn = new Button { Text = "生成穿衣建议", Location = new Point(18, 66), Size = new Size(160, 38), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        btn.Click += (s, e) => Advise();
        var btnCopy = new Button { Text = "复制建议", Location = new Point(195, 66), Size = new Size(90, 38) };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text.Length == 0) { lblHint.Text = "请先生成建议"; return; }
            try { Clipboard.SetText(txtOut.Text); lblHint.ForeColor = Color.Gray; lblHint.Text = "建议已复制"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(300, 76), Size = new Size(280, 22) };

        txtOut = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Microsoft YaHei UI", 10F)
        };
        txtOut.SetBounds(18, 116, ClientSize.Width - 36, ClientSize.Height - 116 - 16);
        txtOut.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        Controls.AddRange(new Control[] { l1, numTemp, l2, cboWind, l3, cboWeather, btn, btnCopy, lblHint, txtOut });
        // 初始给一份默认建议
        Load += (s, e) => Advise();
    }

    private void Advise()
    {
        lblHint.ForeColor = Color.Firebrick;
        double t = (double)numTemp.Value;
        int level = cboWind.SelectedIndex;
        string weather = cboWeather.Text;
        double v = WindSpeed[level];

        // 风寒体感温度（仅低温 + 有风时应用）
        double feels = t;
        string feelNote = "体感与实际气温基本一致";
        if (t <= 10 && level >= 1)
        {
            double p = Math.Pow(v, 0.16);
            double wc = 13.12 + 0.6215 * t - 11.37 * p + 0.3965 * t * p;
            feels = Math.Min(t, Math.Round(wc, 1));
            feelNote = "风寒效应明显，体感约 " + feels.ToString("0.0") + "°C";
        }
        if (t >= 30 && level >= 4)
            feelNote = "高温 + " + level + " 级风，蒸发降温有限，仍按 " + t.ToString("0.0") + "°C 防暑";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("── 穿衣建议 ──");
        sb.AppendLine("气温 " + t.ToString("0.0") + "°C ｜ " + level + " 级风（约 " + v.ToString("0.0") + " m/s）｜ " + weather);
        sb.AppendLine(feelNote);
        sb.AppendLine();

        if (feels > 28)
            sb.AppendLine("▶ 炎热（>28°C）：短袖短裤/短裙，轻薄透气面料，防晒帽、防晒霜，多补水");
        else if (feels > 24)
            sb.AppendLine("▶ 偏热（24~28°C）：短袖或薄衬衫，早晚可备一件薄外套");
        else if (feels > 20)
            sb.AppendLine("▶ 舒适（20~24°C）：长袖T恤、薄卫衣，怕冷可加开衫");
        else if (feels > 15)
            sb.AppendLine("▶ 微凉（15~20°C）：卫衣/薄夹克，长裤为主");
        else if (feels > 10)
            sb.AppendLine("▶ 凉（10~15°C）：毛衣或外套，早出晚归加围巾");
        else if (feels > 5)
            sb.AppendLine("▶ 较冷（5~10°C）：厚外套/风衣 + 毛衣打底");
        else if (feels > 0)
            sb.AppendLine("▶ 冷（0~5°C）：棉服/大衣，保暖内搭，注意头部保暖");
        else if (feels > -10)
            sb.AppendLine("▶ 严寒（-10~0°C）：羽绒服 + 保暖内搭，帽子手套");
        else
            sb.AppendLine("▶ 极寒（<-10°C）：厚羽绒服，帽子、围巾、手套齐全，防寒靴，减少户外停留");

        if (level >= 6)
            sb.AppendLine("▶ " + level + " 级风较大：穿防风外套，骑行/登山注意侧风，远离临时搭建物");
        if (weather == "小雨" || weather == "大雨")
            sb.AppendLine("▶ " + weather + "：带雨伞或雨衣，穿防水鞋，避免纯棉衣物贴身（湿后难干）");
        if (weather == "雪")
            sb.AppendLine("▶ 雪：防滑保暖靴，多层穿搭（内层排汗+中层保暖+外层防风），备暖宝宝");
        if (weather == "晴" && feels > 20)
            sb.AppendLine("▶ 晴天高温：防晒霜、太阳镜、遮阳帽，避开正午暴晒时段");

        sb.AppendLine();
        sb.AppendLine("提示：以上为通用参考，请结合个人耐寒程度与行程强度调整。");
        txtOut.Text = sb.ToString();
        lblHint.Text = "";
    }
}
