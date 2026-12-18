using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MetricConverter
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

    internal sealed class Threshold
    {
        public string Metric, Expression, Note;
        public Threshold(string metric, string expression, string note) { Metric = metric; Expression = expression; Note = note; }
    }

    internal sealed class MainForm : Form
    {
        private readonly ComboBox category = new ComboBox(), from = new ComboBox(), to = new ComboBox(), diskFrom = new ComboBox(), diskTo = new ComboBox();
        private readonly TextBox value = new TextBox(), used = new TextBox(), total = new TextBox(), search = new TextBox();
        private readonly Label error = new Label(), result = new Label(), usageResult = new Label();
        private readonly DataGridView alerts = new DataGridView();
        private readonly List<Threshold> thresholds = new List<Threshold>{
            new Threshold("CPU 使用率", "avg(cpu_usage) > 80 for 5m", "持续 5 分钟超过 80% 告警"),
            new Threshold("CPU 高负载", "load5 > cpu_cores * 0.8 for 10m", "按核数设置动态负载阈值"),
            new Threshold("内存可用量", "mem_available_bytes / mem_total_bytes < 0.1 for 5m", "可用内存低于 10%"),
            new Threshold("磁盘使用率", "disk_used_percent > 85 for 5m", "数据盘空间使用率"),
            new Threshold("inode 使用率", "node_filesystem_files_free / node_filesystem_files < 0.1", "小文件过多时 inode 也会耗尽"),
            new Threshold("网络出流量", "rate(net_out_bytes_total[5m]) * 8 > 80e6 for 10m", "连续 10 分钟出带宽超过 80Mbps"),
            new Threshold("TCP 重传", "rate(node_netstat_Tcp_RetransSegs[5m]) > 20", "TCP 重传速率持续偏高"),
            new Threshold("接口延迟", "histogram_quantile(0.95, http_duration_seconds_bucket) > 0.5 for 5m", "P95 延迟超过 500ms"),
            new Threshold("HTTP 5xx", "sum(rate(http_requests_total{status=~\"5..\"}[5m])) / sum(rate(http_requests_total[5m])) > 0.05 for 5m", "5xx 错误率超过 5%"),
            new Threshold("Pod 重启", "increase(kube_pod_container_status_restarts_total[15m]) > 3", "15 分钟内容器重启超过 3 次"),
            new Threshold("证书到期", "ssl_cert_expiry_seconds < 604800", "证书将在 7 天内到期")
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "监控指标换算"; Width = 1000; Height = 760; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "监控指标换算", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "时间、百分比、容量和带宽换算，并附常用阈值告警表达式。", AutoSize = true, Location = new Point(20, 50) };
            category.SetBounds(20, 86, 240, 28); category.Items.AddRange(new object[] { "时间（ms / s / min）", "百分比（% / ppm / 小数）", "容量（KB / MB / GB / TB）", "带宽（bps / Kbps / Mbps / Gbps）" });
            category.SelectedIndex = 0;
            Add("数值", 20, 140, value, 180); Add("原单位", 218, 140, from, 170); Add("目标单位", 406, 140, to, 170);
            var convert = new Button { Text = "换算", Location = new Point(594, 138), Size = new Size(100, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var copy = new Button { Text = "复制结果", Location = new Point(708, 138), Size = new Size(110, 32) };
            error.SetBounds(20, 179, 900, 26); error.ForeColor = Color.Red;
            result.SetBounds(20, 212, 920, 42); result.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold); result.ForeColor = Color.FromArgb(0, 110, 70);
            var usage = new GroupBox { Text = "容量使用率（CPU / 内存 / 磁盘占用）", Location = new Point(20, 264), Size = new Size(940, 105) };
            var ul = new Label { Text = "已用量", Location = new Point(18, 32), AutoSize = true }; used.SetBounds(75, 28, 125, 27);
            var tl = new Label { Text = "总量", Location = new Point(218, 32), AutoSize = true }; total.SetBounds(263, 28, 125, 27);
            var fl = new Label { Text = "单位", Location = new Point(406, 32), AutoSize = true }; diskFrom.SetBounds(454, 28, 105, 27); diskTo.SetBounds(574, 28, 105, 27);
            var ub = new Button { Text = "计算占用率", Location = new Point(698, 27), Size = new Size(118, 30) };
            usageResult.SetBounds(18, 65, 880, 25); usageResult.ForeColor = Color.FromArgb(0, 90, 160);
            usage.Controls.AddRange(new Control[] { ul, used, tl, total, fl, diskFrom, diskTo, ub, usageResult });
            var alertTitle = new Label { Text = "阈值告警表达式速查（PromQL 风格）", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 390) };
            search.SetBounds(430, 384, 380, 27);
            var export = new Button { Text = "导出报告", Location = new Point(826, 382), Size = new Size(110, 32) };
            alerts.SetBounds(20, 425, 940, 270); alerts.AutoGenerateColumns = false; alerts.ReadOnly = true; alerts.AllowUserToAddRows = false; alerts.RowHeadersVisible = false;
            alerts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; alerts.SelectionMode = DataGridViewSelectionMode.FullRowSelect; alerts.MultiSelect = false;
            alerts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "指标", DataPropertyName = "Metric", FillWeight = 20 });
            alerts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "告警表达式", DataPropertyName = "Expression", FillWeight = 55 });
            alerts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "说明", DataPropertyName = "Note", FillWeight = 25 });
            LayoutSafety.FillLastColumn(alerts);
            Controls.AddRange(new Control[] { title, intro, alertTitle, error, result, usage, alerts, export });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            result.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold); alerts.Font = Font; alerts.DefaultCellStyle.Font = new Font("Consolas", 9F);
            category.SelectedIndexChanged += delegate { ChangeCategory(); }; convert.Click += delegate { Convert(); }; ub.Click += delegate { CalculateUsage(); }; copy.Click += Copy; export.Click += Export;
            search.TextChanged += delegate { BindAlerts(); }; alerts.CellDoubleClick += delegate { CopyAlert(); };
            Load += delegate { ApplyFont(); ChangeCategory(); BindAlerts(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); result.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold); }

        private static readonly Dictionary<string, decimal> Factors = new Dictionary<string, decimal>{
            {"ns", 0.000001m}, {"us", 0.001m}, {"ms", 1m}, {"s", 1000m}, {"min", 60000m}, {"h", 3600000m},
            {"%", 1m}, {"‰", 0.1m}, {"ppm", 0.0001m}, {"小数(0-1)", 100m},
            {"B", 1m}, {"KB", 1024m}, {"MB", 1048576m}, {"GB", 1073741824m}, {"TB", 1099511627776m},
            {"bps", 1m}, {"Kbps", 1000m}, {"Mbps", 1000000m}, {"Gbps", 1000000000m}
        };

        private void SetUnits(params string[] units)
        {
            from.Items.Clear(); to.Items.Clear(); from.Items.AddRange(units); to.Items.AddRange(units); from.SelectedIndex = 0; to.SelectedIndex = Math.Min(1, units.Length - 1);
        }

        private void ChangeCategory()
        {
            error.Text = ""; result.Text = "";
            int index = category.SelectedIndex;
            if (index == 0) SetUnits("ns", "us", "ms", "s", "min", "h");
            else if (index == 1) SetUnits("%", "‰", "ppm", "小数(0-1)");
            else if (index == 2) SetUnits("B", "KB", "MB", "GB", "TB");
            else SetUnits("bps", "Kbps", "Mbps", "Gbps");
            diskFrom.Items.Clear(); diskTo.Items.Clear(); diskFrom.Items.AddRange(new object[] { "KB", "MB", "GB", "TB" }); diskTo.Items.AddRange(new object[] { "KB", "MB", "GB", "TB" });
            diskFrom.SelectedIndex = 1; diskTo.SelectedIndex = 1; usageResult.Text = "";
        }

        private void Convert()
        {
            decimal v;
            if (!decimal.TryParse(value.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out v) || v < 0) { error.Text = "请输入大于或等于 0 的有效数值。"; result.Text = ""; return; }
            if (from.SelectedItem == null || to.SelectedItem == null) return;
            decimal answer = v * Factors[(string)from.SelectedItem] / Factors[(string)to.SelectedItem];
            result.Text = v.ToString("G29") + " " + from.SelectedItem + "  =  " + answer.ToString("G29") + " " + to.SelectedItem;
            error.Text = ""; result.Tag = answer.ToString("G29", CultureInfo.InvariantCulture) + " " + to.SelectedItem;
        }

        private void CalculateUsage()
        {
            decimal u, t;
            if (!decimal.TryParse(used.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out u) || u < 0) { usageResult.ForeColor = Color.Red; usageResult.Text = "已用量须为大于或等于 0 的数字。"; return; }
            if (!decimal.TryParse(total.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out t) || t <= 0) { usageResult.ForeColor = Color.Red; usageResult.Text = "总量必须大于 0。"; return; }
            decimal uf = u * Factors[(string)diskFrom.SelectedItem], tf = t * Factors[(string)diskTo.SelectedItem];
            decimal percent = uf / tf * 100m;
            usageResult.ForeColor = percent >= 85 ? Color.Red : Color.FromArgb(0, 90, 160);
            usageResult.Text = "占用率：" + percent.ToString("0.00") + "%；" + (percent >= 85 ? "已超过 85% 常用告警阈值。" : "低于 85% 常用告警阈值。");
        }

        private void BindAlerts()
        {
            string key = search.Text.Trim();
            var list = thresholds.Where(x => (x.Metric + " " + x.Expression + " " + x.Note).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            alerts.DataSource = list;
        }

        private void Copy(object sender, EventArgs e)
        {
            if (result.Tag == null) { MessageBox.Show("请先完成换算。", "提示"); return; }
            Clipboard.SetText(result.Tag.ToString());
        }

        private void CopyAlert()
        {
            if (alerts.CurrentRow == null || alerts.CurrentRow.DataBoundItem == null) return;
            Clipboard.SetText(((Threshold)alerts.CurrentRow.DataBoundItem).Expression);
        }

        private void Export(object sender, EventArgs e)
        {
            string key = search.Text.Trim();
            var list = thresholds.Where(x => (x.Metric + " " + x.Expression + " " + x.Note).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            using (var dialog = new SaveFileDialog { Filter = "文本报告 (*.txt)|*.txt", FileName = "监控指标换算报告.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder("监控指标换算报告\r\n导出时间：" + DateTime.Now + "\r\n\r\n单位换算：\r\n" + result.Text + "\r\n容量占用：" + usageResult.Text + "\r\n\r\n阈值表达式：\r\n");
                    foreach (var x in list) sb.AppendLine(x.Metric + "\r\n" + x.Expression + "\r\n" + x.Note + "\r\n");
                    File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void Add(string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); Controls.Add(l); Controls.Add(box); }
    }
}
