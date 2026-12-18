using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 视频大小估算：分辨率/帧率/时长/编码 → 文件大小；反向：目标大小 → 推荐码率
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
    private ComboBox cboRes, cboFps, cboCodec, cboRevUnit;
    private NumericUpDown numW, numH, numMin, numAudio, numTarget, numRevMin;
    private Label lblResult, lblRevResult, lblHint;

    private static readonly double[] CodecK = { 0.09, 0.045 }; // H.264 / H.265 每像素每帧比特系数

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "视频大小估算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(660, 640);
        Size = new Size(680, 680);

        int y = 16;
        var gb1 = new GroupBox { Text = "正向：估算文件大小", Location = new Point(15, y), Size = new Size(630, 250) };
        AddRow(gb1, 25, "分辨率：", cboRes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 });
        cboRes.Items.AddRange(new object[] { "1280×720（720p）", "1920×1080（1080p）", "2560×1440（2K）", "3840×2160（4K）", "自定义" });
        cboRes.SelectedIndex = 1;
        cboRes.SelectedIndexChanged += (s, e) =>
        {
            bool custom = cboRes.SelectedIndex == 4;
            numW.Enabled = custom; numH.Enabled = custom;
        };

        var lW = new Label { Text = "宽：", AutoSize = true, Location = new Point(230, 29) };
        numW = new NumericUpDown { Location = new Point(265, 25), Width = 70, Minimum = 16, Maximum = 8192, Value = 1920, Enabled = false };
        var lH = new Label { Text = "高：", AutoSize = true, Location = new Point(345, 29) };
        numH = new NumericUpDown { Location = new Point(380, 25), Width = 70, Minimum = 16, Maximum = 8192, Value = 1080, Enabled = false };

        AddRow(gb1, 60, "帧率：", cboFps = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 });
        cboFps.Items.AddRange(new object[] { "24", "25", "30", "50", "60" });
        cboFps.SelectedIndex = 2;
        AddRow(gb1, 95, "时长（分钟）：", numMin = new NumericUpDown { Width = 120, Minimum = 0.1M, Maximum = 600M, DecimalPlaces = 1, Value = 3M });
        AddRow(gb1, 130, "编码：", cboCodec = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 });
        cboCodec.Items.AddRange(new object[] { "H.264（系数 0.09）", "H.265（系数 0.045）" });
        cboCodec.SelectedIndex = 0;
        AddRow(gb1, 165, "音频码率(kbps)：", numAudio = new NumericUpDown { Width = 120, Minimum = 0, Maximum = 512, Value = 128 });
        var btnCalc = new Button { Text = "估算大小", Location = new Point(230, 202), Width = 120 };
        btnCalc.Click += (s, e) => Calc();
        lblResult = new Label { Text = "", AutoSize = true, Location = new Point(360, 206), Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        gb1.Controls.AddRange(new Control[] { lW, numW, lH, numH, btnCalc, lblResult });

        y += 262;
        var gb2 = new GroupBox { Text = "反向：目标大小 → 推荐码率", Location = new Point(15, y), Size = new Size(630, 150) };
        var lt = new Label { Text = "目标大小：", AutoSize = true, Location = new Point(18, 34) };
        numTarget = new NumericUpDown { Location = new Point(95, 30), Width = 110, Minimum = 0.1M, Maximum = 100000M, DecimalPlaces = 1, Value = 100M };
        cboRevUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(215, 30), Width = 70 };
        cboRevUnit.Items.AddRange(new object[] { "MB", "GB" });
        cboRevUnit.SelectedIndex = 0;
        var lm = new Label { Text = "时长（分钟）：", AutoSize = true, Location = new Point(300, 34) };
        numRevMin = new NumericUpDown { Location = new Point(400, 30), Width = 110, Minimum = 0.1M, Maximum = 600M, DecimalPlaces = 1, Value = 3M };
        var btnRev = new Button { Text = "推荐码率", Location = new Point(95, 72), Width = 120 };
        btnRev.Click += (s, e) => CalcRev();
        lblRevResult = new Label { Text = "", AutoSize = true, Location = new Point(230, 76), Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        gb2.Controls.AddRange(new Control[] { lt, numTarget, cboRevUnit, lm, numRevMin, btnRev, lblRevResult });

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(20, y + 160) };

        var lblNote = new Label
        {
            Text = "估算公式：码率 ≈ 宽×高×帧率×编码系数（每像素比特），结果为近似值。\r\n实际大小还受画面复杂度、音频、封装格式影响，通常有 ±20% 波动。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(20, y + 190),
            Size = new Size(600, 60)
        };

        Controls.AddRange(new Control[] { gb1, gb2, lblHint, lblNote });
    }

    private static void AddRow(GroupBox gb, int y, string text, Control c)
    {
        var l = new Label { Text = text, AutoSize = true, Location = new Point(18, y + 4) };
        c.Location = new Point(95, y);
        gb.Controls.Add(l);
        gb.Controls.Add(c);
    }

    private double TotalBitrate(double w, double h, double fps, double k)
    {
        double videoBps = w * h * fps * k;
        double audioBps = (double)numAudio.Value * 1000;
        return videoBps + audioBps;
    }

    private void Calc()
    {
        lblHint.Text = "";
        bool custom = cboRes.SelectedIndex == 4;
        double w = custom ? (double)numW.Value : ResW();
        double h = custom ? (double)numH.Value : ResH();
        double fps;
        if (!double.TryParse(cboFps.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out fps) || fps <= 0)
        {
            lblHint.Text = "帧率不合法";
            return;
        }
        double k = CodecK[cboCodec.SelectedIndex];
        double seconds = (double)numMin.Value * 60;
        double bps = TotalBitrate(w, h, fps, k);
        double bytes = bps / 8.0 * seconds;
        double mb = bytes / 1048576.0;
        double videoMbps = (w * h * fps * k) / 1000000.0;
        lblResult.Text = string.Format(CultureInfo.InvariantCulture,
            "{0:0.##} Mbps ｜ 约 {1:0.#} MB（{2:0.00} GB）", videoMbps, mb, mb / 1024.0);
    }

    private double ResW()
    {
        switch (cboRes.SelectedIndex)
        {
            case 0: return 1280;
            case 2: return 2560;
            case 3: return 3840;
            default: return 1920;
        }
    }
    private double ResH()
    {
        switch (cboRes.SelectedIndex)
        {
            case 0: return 720;
            case 2: return 1440;
            case 3: return 2160;
            default: return 1080;
        }
    }

    private void CalcRev()
    {
        lblHint.Text = "";
        double mb = (double)numTarget.Value * (cboRevUnit.SelectedIndex == 1 ? 1024 : 1);
        double seconds = (double)numRevMin.Value * 60;
        double audioBps = (double)numAudio.Value * 1000;
        double kbps = mb * 8 * 1048576 / seconds / 1000 - audioBps / 1000;
        if (kbps <= 0)
        {
            lblHint.Text = "目标太小，扣除音频码率后视频码率为 0，请增大目标或缩短时长";
            lblRevResult.Text = "";
            return;
        }
        lblRevResult.Text = string.Format(CultureInfo.InvariantCulture,
            "推荐视频码率 ≈ {0:0} kbps（{1:0.00} Mbps）", kbps, kbps / 1000.0);
    }
}
