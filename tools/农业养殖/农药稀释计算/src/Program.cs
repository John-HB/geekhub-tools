using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PesticideMix
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("操作失败：" + e.Exception.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + ((Exception)e.ExceptionObject).Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox active = new TextBox(), dilution = new TextBox(), water = new TextBox(), sprayWater = new TextBox(), sprayDose = new TextBox(), area = new TextBox();
        private readonly ComboBox mode = new ComboBox(), waterUnit = new ComboBox(), outputUnit = new ComboBox();
        private readonly Label error = new Label(), result = new Label(), acreResult = new Label(), status = new Label();
        private readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "农药稀释计算", "settings.txt");
        private static readonly Dictionary<string, decimal> VolumeToLiter = new Dictionary<string, decimal> { { "升", 1m }, { "毫升", 0.001m }, { "千克", 1m }, { "克", 0.001m } };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "农药稀释计算"; Width = 950; Height = 760; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "农药稀释计算", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "按有效成分计算药剂量；默认水溶液密度约 1kg/L，结果用于配药前核对。", AutoSize = true, Location = new Point(20, 50) };
            var g = new GroupBox { Text = "稀释计算", Location = new Point(20, 88), Size = new Size(890, 255) };
            Add(g, "计算方式", 18, 48, mode, 170); Add(g, "原药有效成分（%）", 204, 48, active, 150); Add(g, "稀释倍数 / 目标 ppm", 370, 48, dilution, 180);
            Add(g, "水量", 18, 110, water, 150); Add(g, "水量单位", 184, 110, waterUnit, 110); Add(g, "药剂量单位", 310, 110, outputUnit, 110);
            mode.Items.AddRange(new object[] { "按稀释倍数", "按目标 ppm" }); mode.SelectedIndex = 0;
            waterUnit.Items.AddRange(new object[] { "升", "毫升", "千克", "克" }); waterUnit.SelectedIndex = 0;
            outputUnit.Items.AddRange(new object[] { "毫升", "升", "克", "千克" }); outputUnit.SelectedIndex = 0;
            var calc = new Button { Text = "计算药剂量", Location = new Point(450, 107), Size = new Size(130, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            result.SetBounds(18, 168, 840, 48); result.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold); result.ForeColor = Color.FromArgb(0, 100, 70); g.Controls.Add(calc); g.Controls.Add(result);
            var note = new Label { Text = "倍数法：药量 = 水量 ÷ 稀释倍数；ppm 法：药量(ml) = 目标 ppm × 水量(L) ÷ 有效成分(%) ÷ 10000。", Location = new Point(18, 220), Size = new Size(840, 25) }; g.Controls.Add(note);
            var ag = new GroupBox { Text = "常用亩用量换算", Location = new Point(20, 360), Size = new Size(890, 190) };
            Add(ag, "每亩水量（升）", 18, 48, sprayWater, 130); Add(ag, "每亩药量（毫升）", 164, 48, sprayDose, 140); Add(ag, "面积（亩）", 320, 48, area, 110);
            var p30 = new Button { Text = "30升/亩", Location = new Point(452, 45), Size = new Size(100, 32) }; var p45 = new Button { Text = "45升/亩", Location = new Point(562, 45), Size = new Size(100, 32) }; var p60 = new Button { Text = "60升/亩", Location = new Point(672, 45), Size = new Size(100, 32) };
            var acreCalc = new Button { Text = "换算总用量", Location = new Point(18, 105), Size = new Size(130, 34), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            acreResult.SetBounds(170, 108, 680, 35); acreResult.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold); ag.Controls.AddRange(new Control[] { p30, p45, p60, acreCalc, acreResult });
            var export = new Button { Text = "导出计算报告", Location = new Point(20, 566), Size = new Size(150, 34) };
            var reset = new Button { Text = "清空输入", Location = new Point(184, 566), Size = new Size(120, 34) };
            error.SetBounds(20, 612, 890, 42); error.ForeColor = Color.Red; status.SetBounds(20, 672, 890, 25);
            Controls.AddRange(new Control[] { title, intro, g, ag, error, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            result.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold); acreResult.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            calc.Click += delegate { Calculate(); }; acreCalc.Click += delegate { CalculateAcre(); }; export.Click += Export; reset.Click += Reset;
            p30.Click += delegate { sprayWater.Text = "30"; }; p45.Click += delegate { sprayWater.Text = "45"; }; p60.Click += delegate { sprayWater.Text = "60"; };
            Load += delegate { LoadSettings(); ApplyFont(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); result.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold); acreResult.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold); }
        private void Add(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }

        private decimal OutputFactor()
        {
            string u = outputUnit.Text; if (u == "毫升" || u == "克") return 0.001m; return 1m;
        }

        private bool Calculate()
        {
            decimal a, d, w; error.Text = "";
            if (!decimal.TryParse(active.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out a) || a <= 0 || a > 100) { error.Text = "有效成分须为大于 0 且不超过 100 的百分数。"; return false; }
            if (!decimal.TryParse(dilution.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out d) || d <= 0 || d > 100000000) { error.Text = mode.SelectedIndex == 0 ? "稀释倍数须为大于 0 的数字。" : "目标 ppm 须为大于 0 且不超过 100000000 的数字。"; return false; }
            if (!decimal.TryParse(water.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out w) || w <= 0 || w > 1000000000) { error.Text = "水量须为大于 0 且不超过 1000000000 的数字。"; return false; }
            decimal waterLiter = w * VolumeToLiter[waterUnit.Text]; decimal doseLiter;
            if (mode.SelectedIndex == 0) doseLiter = waterLiter / d;
            else doseLiter = d * waterLiter / (a / 100m * 1000000m);
            decimal output = doseLiter / OutputFactor();
            if (doseLiter > waterLiter) { error.Text = "计算所得药量超过水量，请检查有效成分、倍数或 ppm 是否填写正确。"; return false; }
            result.Text = string.Format("需要原药：{0:N4} {1}　（约 {2:N4} 升）", output, outputUnit.Text, doseLiter);
            result.Tag = output; SaveSettings(); return true;
        }

        private bool CalculateAcre()
        {
            decimal w, dose, ar; acreResult.Tag = null;
            if (!decimal.TryParse(sprayWater.Text, out w) || w <= 0 || !decimal.TryParse(sprayDose.Text, out dose) || dose < 0 || !decimal.TryParse(area.Text, out ar) || ar <= 0) { acreResult.ForeColor = Color.Red; acreResult.Text = "请填写有效的每亩水量、每亩药量和面积。"; return false; }
            decimal totalWater = w * ar, totalDose = dose * ar; acreResult.ForeColor = Color.FromArgb(0, 90, 160); acreResult.Text = string.Format("总面积 {0:N2} 亩：需水 {1:N2} 升，需药 {2:N2} 毫升（{3:N3} 升）", ar, totalWater, totalDose, totalDose / 1000m); acreResult.Tag = totalWater; SaveSettings(); return true;
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllLines(file, new[] { active.Text, dilution.Text, water.Text, waterUnit.Text, outputUnit.Text, mode.SelectedIndex.ToString(), sprayWater.Text, sprayDose.Text, area.Text }, Encoding.UTF8);
            }
            catch { }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(file)) return; var f = File.ReadAllLines(file); if (f.Length < 9) return;
                active.Text = f[0]; dilution.Text = f[1]; water.Text = f[2]; waterUnit.Text = f[3]; outputUnit.Text = f[4]; mode.SelectedIndex = int.Parse(f[5]); sprayWater.Text = f[6]; sprayDose.Text = f[7]; area.Text = f[8];
            }
            catch { }
        }

        private void Reset(object sender, EventArgs e)
        {
            foreach (var box in new Control[] { active, dilution, water, sprayWater, sprayDose, area }) box.Text = ""; result.Text = acreResult.Text = error.Text = ""; result.Tag = acreResult.Tag = null;
        }

        private void Export(object sender, EventArgs e)
        {
            if (!Calculate()) return; bool acreOk = CalculateAcre();
            using (var d = new SaveFileDialog { Filter = "文本报告 (*.txt)|*.txt", FileName = "农药稀释计算报告.txt" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = "农药稀释计算报告\r\n导出时间：" + DateTime.Now + "\r\n有效成分：" + active.Text + "%\r\n计算方式：" + mode.Text + "\r\n倍数或目标ppm：" + dilution.Text + "\r\n水量：" + water.Text + " " + waterUnit.Text + "\r\n" + result.Text + "\r\n\r\n" + (acreOk ? acreResult.Text : "亩用量数据未填写完整，未纳入报告。") + "\r\n\r\n安全提醒：请以农药登记标签为准，穿戴防护用品，严禁随意提高浓度。\r\n";
                    File.WriteAllText(d.FileName, text, Encoding.UTF8); status.Text = "计算报告已导出。";
                }
                catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }
    }
}
