using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CloudCost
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

    internal sealed class Preset
    {
        public string Key, Vendor, Region, Spec, PriceText;
        public int Cpu, Memory, Bandwidth, Disk;
        public Preset(string key, string vendorName, string regionName, string specName, int cpuCount, int memorySize, int bandwidthSize, int diskSize, string price)
        { Key = key; Vendor = vendorName; Region = regionName; Spec = specName; Cpu = cpuCount; Memory = memorySize; Bandwidth = bandwidthSize; Disk = diskSize; PriceText = price; }
        public override string ToString() { return Vendor + " | " + Region + " | " + Spec; }
    }

    internal sealed class MainForm : Form
    {
        private static readonly Preset[] Presets = {
            new Preset("aliyun-ecs-c6", "阿里云", "华东1（杭州）", "2核4G 3Mbps 40G", 2, 4, 3, 40, "198"),
            new Preset("aliyun-ecs-g6", "阿里云", "华北2（北京）", "4核8G 5Mbps 100G", 4, 8, 5, 100, "498"),
            new Preset("tencent-cvm-s5", "腾讯云", "华南1（广州）", "2核4G 3Mbps 50G", 2, 4, 3, 50, "215"),
            new Preset("tencent-cvm-s5-8", "腾讯云", "华东1（上海）", "4核8G 5Mbps 100G", 4, 8, 5, 100, "528"),
            new Preset("huawei-ecs-s6", "华为云", "华东-上海一", "2核4G 3Mbps 40G", 2, 4, 3, 40, "188"),
            new Preset("huawei-ecs-s6-8", "华为云", "华北-北京四", "4核8G 5Mbps 100G", 4, 8, 5, 100, "468"),
            new Preset("aws-t3-medium", "AWS", "亚太东南1（新加坡）", "2核4G 按流量 30G", 2, 4, 0, 30, "260"),
            new Preset("azure-b2s", "Azure", "东亚（香港）", "2核4G 按流量 32G", 2, 4, 0, 32, "242")
        };
        private readonly ComboBox preset = new ComboBox(), vendor = new ComboBox(), region = new ComboBox();
        private readonly TextBox cpu = new TextBox(), memory = new TextBox(), bandwidth = new TextBox(), disk = new TextBox(), price = new TextBox();
        private readonly Label error = new Label(), monthly = new Label(), annualPay = new Label(), annual = new Label(), saved = new Label();
        private readonly string dataFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "云服务器成本估算", "custom_prices.csv");
        private readonly Dictionary<string, decimal> overrides = new Dictionary<string, decimal>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "云服务器成本估算"; Width = 860; Height = 680; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "云服务器成本估算", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(24, 18) };
            var intro = new Label { Text = "内置常见规格月付预设；选择预设后可按实际配置和手动价格重新计算。", AutoSize = true, Location = new Point(24, 54) };
            Add("规格预设", 24, 88, preset, 770); preset.DropDownStyle = ComboBoxStyle.DropDownList;
            preset.Items.AddRange(Presets); preset.SelectedIndex = 0;
            Add("厂商", 24, 132, vendor, 220); Add("地域", 272, 132, region, 522);
            vendor.Items.AddRange(new object[] { "阿里云", "腾讯云", "华为云", "AWS", "Azure", "其他" });
            Add("CPU（核）", 24, 178, cpu, 150); Add("内存（GB）", 198, 178, memory, 150); Add("带宽（Mbps）", 372, 178, bandwidth, 150); Add("系统盘（GB）", 546, 178, disk, 248);
            Add("预设月付价格（元，可修改）", 24, 224, price, 250);
            var save = new Button { Text = "保存当前价格", Location = new Point(294, 223), Size = new Size(128, 31) };
            var calc = new Button { Text = "重新计算", Location = new Point(438, 223), Size = new Size(110, 31), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var export = new Button { Text = "导出报告", Location = new Point(564, 223), Size = new Size(110, 31) };
            error.SetBounds(24, 267, 770, 45); error.ForeColor = Color.Red; error.AutoEllipsis = true;
            var group = new GroupBox { Text = "费用估算", Location = new Point(24, 316), Size = new Size(770, 220) };
            monthly.SetBounds(20, 35, 720, 40); annualPay.SetBounds(20, 80, 720, 30); annual.SetBounds(20, 118, 720, 30); saved.SetBounds(20, 156, 720, 35);
            group.Controls.AddRange(new Control[] { monthly, annualPay, annual, saved });
            Controls.AddRange(new Control[] { title, intro, group, error }); Font = new Font("Microsoft YaHei UI", 9F);
            foreach (Control c in Controls) if (c != title) c.Font = Font;
            monthly.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold); monthly.ForeColor = Color.FromArgb(0, 110, 70);
            preset.SelectedIndexChanged += delegate { FillPreset(); };
            save.Click += delegate { SavePrice(); }; calc.Click += delegate { Calculate(); }; export.Click += Export;
            Load += delegate { LoadPrices(); FillPreset(); ApplyFont(); };
        }

        private void ApplyFont()
        {
            Font = new Font("Microsoft YaHei UI", 9F); monthly.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        }

        private void FillPreset()
        {
            var p = (Preset)preset.SelectedItem;
            if (p == null) return;
            vendor.Text = p.Vendor; region.Text = p.Region; cpu.Text = p.Cpu.ToString(); memory.Text = p.Memory.ToString(); bandwidth.Text = p.Bandwidth.ToString(); disk.Text = p.Disk.ToString();
            price.Text = overrides.ContainsKey(p.Key) ? overrides[p.Key].ToString("0.00") : p.PriceText;
            saved.Text = "基础配置：" + p.Spec; Calculate();
        }

        private void LoadPrices()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dataFile));
                if (!File.Exists(dataFile)) return;
                foreach (var line in File.ReadAllLines(dataFile).Skip(1))
                {
                    var f = Split(line); decimal v;
                    if (f.Length == 2 && f[0].Length > 0 && decimal.TryParse(f[1], NumberStyles.Any, CultureInfo.InvariantCulture, out v)) overrides[f[0]] = v;
                }
            }
            catch { }
        }

        private void SavePrice()
        {
            decimal value;
            if (!decimal.TryParse(price.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out value) || value < 0)
            { error.Text = "请输入大于或等于 0 的有效月付价格。"; return; }
            var p = (Preset)preset.SelectedItem; overrides[p.Key] = value;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dataFile));
                var sb = new StringBuilder("预设,月付价格\r\n");
                foreach (var x in overrides) sb.AppendLine(Csv(x.Key) + "," + x.Value.ToString("0.00", CultureInfo.InvariantCulture));
                File.WriteAllText(dataFile, sb.ToString(), Encoding.UTF8); saved.Text = "自定义价格已保存在本机。";
            }
            catch (Exception ex) { error.Text = "保存失败：" + ex.Message; }
        }

        private bool Validate(out decimal basePrice)
        {
            error.Text = ""; basePrice = 0;
            if (string.IsNullOrWhiteSpace(vendor.Text) || string.IsNullOrWhiteSpace(region.Text)) { error.Text = "厂商和地域不能为空。"; return false; }
            int c, b, d; decimal m, p;
            if (!int.TryParse(cpu.Text, out c) || c < 1 || c > 256) { error.Text = "CPU 核数须为 1～256 的整数。"; return false; }
            if (!decimal.TryParse(memory.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out m) || m <= 0 || m > 4096) { error.Text = "内存须大于 0 且不超过 4096 GB。"; return false; }
            if (!int.TryParse(bandwidth.Text, out b) || b < 0 || b > 10000) { error.Text = "带宽须为 0～10000 Mbps 的整数，0 表示按流量。"; return false; }
            if (!int.TryParse(disk.Text, out d) || d < 1 || d > 100000) { error.Text = "系统盘须为 1～100000 GB 的整数。"; return false; }
            if (!decimal.TryParse(price.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out p) || p < 0) { error.Text = "月付价格须为大于或等于 0 的数字。"; return false; }
            var presetData = (Preset)preset.SelectedItem;
            decimal extra = Math.Max(0, c - presetData.Cpu) * 35m + Math.Max(0, m - presetData.Memory) * 18m + Math.Max(0, b - presetData.Bandwidth) * 12m + Math.Max(0, d - presetData.Disk) * 0.35m;
            basePrice = p + extra; return true;
        }

        private void Calculate()
        {
            decimal basePrice;
            if (!Validate(out basePrice)) { monthly.Text = "—"; annualPay.Text = "—"; annual.Text = "—"; return; }
            monthly.Text = "按月付费：￥" + basePrice.ToString("N2") + " / 月";
            annualPay.Text = "包年（约 8.5 折）：￥" + (basePrice * 12m * 0.85m).ToString("N2") + " / 年，折合 " + (basePrice * 0.85m).ToString("N2") + " 元/月";
            annual.Text = "按月支付全年：￥" + (basePrice * 12m).ToString("N2") + "；包年预计节省 ￥" + (basePrice * 12m * 0.15m).ToString("N2");
            saved.Text = "超出预设的 CPU/内存/带宽/磁盘按差量估算，实际价格以厂商账单为准。";
        }

        private void Export(object sender, EventArgs e)
        {
            decimal basePrice;
            if (!Validate(out basePrice)) return;
            using (var dialog = new SaveFileDialog { Filter = "文本报告 (*.txt)|*.txt", FileName = "云服务器成本估算.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var text = "云服务器成本估算报告\r\n导出时间：" + DateTime.Now + "\r\n厂商：" + vendor.Text + "\r\n地域：" + region.Text + "\r\n配置：" + cpu.Text + "核 / " + memory.Text + "GB / " + bandwidth.Text + "Mbps / " + disk.Text + "GB\r\n" + monthly.Text + "\r\n" + annualPay.Text + "\r\n" + annual.Text + "\r\n说明：价格为估算值，不含按量流量、快照、税费等费用。\r\n";
                    File.WriteAllText(dialog.FileName, text, Encoding.UTF8); saved.Text = "报告已导出：" + dialog.FileName;
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private static string Csv(string s) { return "\"" + s.Replace("\"", "\"\"") + "\""; }
        private static string[] Split(string s)
        {
            var list = new List<string>(); var b = new StringBuilder(); bool q = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { if (q && i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else q = !q; }
                else if (c == ',' && !q) { list.Add(b.ToString()); b.Clear(); }
                else b.Append(c);
            }
            list.Add(b.ToString()); return list.ToArray();
        }

        private void Add(string text, int x, int y, Control box, int width)
        {
            var label = new Label { Text = text, Location = new Point(x, y - 24), AutoSize = true };
            box.SetBounds(x, y, width, 27); Controls.Add(label); Controls.Add(box);
        }
    }
}
