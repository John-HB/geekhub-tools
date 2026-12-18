using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace UtilityBill
{
    public class BillRow
    {
        public string Month; // yyyy-MM
        public double Elec;      // 用电度数
        public double Water;     // 用水吨数
        public double ElecPrice;
        public double WaterPrice;
        public double? Manual;   // 手动填写的总金额，覆盖自动计算
        public double ElecCost { get { return Math.Round(Elec * ElecPrice, 2); } }
        public double WaterCost { get { return Math.Round(Water * WaterPrice, 2); } }
        public double Total { get { return Manual ?? Math.Round(Elec * ElecPrice + Water * WaterPrice, 2); } }
    }

    public class DbPanel : Panel
    {
        public DbPanel() { DoubleBuffered = true; }
    }

    public class MainForm : Form
    {
        private readonly List<BillRow> _rows = new List<BillRow>();
        private DateTimePicker _dtpMonth;
        private NumericUpDown _numElec, _numWater, _numElecPrice, _numWaterPrice, _numManual;
        private CheckBox _chkManual;
        private ListView _lv;
        private DbPanel _chart;
        private Label _lblSummary;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "水电费记录";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(1000, 680);
            MinimumSize = new Size(880, 580);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadCsv();
            RefreshAll();
        }

        private static string CsvPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "水电费记录");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "bills.csv");
            }
        }

        private void BuildUi()
        {
            var top = new GroupBox { Text = "添加 / 更新月度记录", Dock = DockStyle.Top, Height = 88 };
            var lblMonth = new Label { Text = "月份:", AutoSize = true, Location = new Point(14, 40) };
            _dtpMonth = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM", ShowUpDown = true, Location = new Point(56, 36), Width = 90 };
            var lblElec = new Label { Text = "用电(度):", AutoSize = true, Location = new Point(160, 40) };
            _numElec = new NumericUpDown { Location = new Point(230, 36), Width = 78, Maximum = 99999, DecimalPlaces = 1 };
            var lblWater = new Label { Text = "用水(吨):", AutoSize = true, Location = new Point(322, 40) };
            _numWater = new NumericUpDown { Location = new Point(392, 36), Width = 78, Maximum = 99999, DecimalPlaces = 1 };
            var lblEp = new Label { Text = "电价:", AutoSize = true, Location = new Point(486, 40) };
            _numElecPrice = new NumericUpDown { Location = new Point(526, 36), Width = 62, Maximum = 100, DecimalPlaces = 3, Value = 0.55M };
            var lblWp = new Label { Text = "水价:", AutoSize = true, Location = new Point(600, 40) };
            _numWaterPrice = new NumericUpDown { Location = new Point(640, 36), Width = 62, Maximum = 100, DecimalPlaces = 3, Value = 3.20M };
            _chkManual = new CheckBox { Text = "手动金额:", AutoSize = true, Location = new Point(718, 40) };
            _numManual = new NumericUpDown { Location = new Point(794, 36), Width = 70, Maximum = 100000, DecimalPlaces = 2, Enabled = false };
            _chkManual.CheckedChanged += (s, e) => _numManual.Enabled = _chkManual.Checked;
            var btnAdd = new Button { Text = "添加/更新", Location = new Point(876, 32), Width = 100, Height = 34 };
            btnAdd.Click += OnAddOrUpdate;
            top.Controls.AddRange(new Control[] { lblMonth, _dtpMonth, lblElec, _numElec, lblWater, _numWater,
                lblEp, _numElecPrice, lblWp, _numWaterPrice, _chkManual, _numManual, btnAdd });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 92 };
            _lblSummary = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 246, 250),
                Padding = new Padding(12, 10, 4, 4)
            };
            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 232, FlowDirection = FlowDirection.TopDown, Padding = new Padding(6, 6, 6, 6), WrapContents = false };
            var btnDel = new Button { Text = "删除选中月份", Width = 214, Height = 34 };
            btnDel.Click += OnDelete;
            var btnExport = new Button { Text = "导出 CSV", Width = 214, Height = 34 };
            btnExport.Click += OnExport;
            btnPanel.Controls.Add(btnDel);
            btnPanel.Controls.Add(btnExport);
            bottom.Controls.Add(_lblSummary);
            bottom.Controls.Add(btnPanel);

            var right = new GroupBox { Dock = DockStyle.Right, Width = 440, Text = "月度费用折线图" };
            _chart = new DbPanel { Dock = DockStyle.Fill, Padding = new Padding(4) };
            _chart.Paint += ChartPaint;
            _chart.Resize += (s, e) => _chart.Invalidate();
            right.Controls.Add(_chart);

            _lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = true, GridLines = true, HideSelection = false };
            _lv.Columns.Add("月份", 90);
            _lv.Columns.Add("电量(度)", 80, HorizontalAlignment.Right);
            _lv.Columns.Add("水量(吨)", 80, HorizontalAlignment.Right);
            _lv.Columns.Add("电费", 80, HorizontalAlignment.Right);
            _lv.Columns.Add("水费", 80, HorizontalAlignment.Right);
            _lv.Columns.Add("总金额", 90, HorizontalAlignment.Right);
            _lv.Columns.Add("环比上月", 110, HorizontalAlignment.Right);

            Controls.Add(_lv);
            Controls.Add(right);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void OnAddOrUpdate(object sender, EventArgs e)
        {
            try
            {
                string month = _dtpMonth.Value.ToString("yyyy-MM");
                var row = new BillRow
                {
                    Month = month,
                    Elec = (double)_numElec.Value,
                    Water = (double)_numWater.Value,
                    ElecPrice = (double)_numElecPrice.Value,
                    WaterPrice = (double)_numWaterPrice.Value,
                    Manual = _chkManual.Checked ? (double?)_numManual.Value : null
                };
                if (row.Manual.HasValue && row.Manual.Value < 0) { MessageBox.Show("手动金额不能为负数。", "输入有误"); return; }
                var old = _rows.FirstOrDefault(x => x.Month == month);
                if (old != null)
                {
                    var r = MessageBox.Show("月份 " + month + " 已有记录，要覆盖吗？", "覆盖确认",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return;
                    _rows.Remove(old);
                }
                _rows.Add(row);
                // 沿用本月单价，方便下月连续录入
                SaveCsv();
                RefreshAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存记录失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) { MessageBox.Show("请先选中要删除的月份。", "提示"); return; }
            var r = MessageBox.Show("确定删除选中的 " + _lv.SelectedItems.Count + " 个月的记录吗？删除后不可恢复。",
                "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            foreach (ListViewItem it in _lv.SelectedItems)
            {
                var row = it.Tag as BillRow;
                if (row != null) _rows.Remove(row);
            }
            SaveCsv();
            RefreshAll();
        }

        private void OnExport(object sender, EventArgs e)
        {
            try
            {
                if (_rows.Count == 0) { MessageBox.Show("暂无记录可导出。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "水电费记录.csv" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("月份,电量(度),水量(吨),电价,水价,电费,水费,总金额,环比上月");
                    foreach (var r in _rows.OrderByDescending(x => x.Month))
                        sb.Append(r.Month).Append(',')
                          .Append(r.Elec.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Water.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.ElecPrice.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.WaterPrice.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.ElecCost.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.WaterCost.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Total.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(DiffText(r)).AppendLine();
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出到：\n" + dlg.FileName, "导出成功");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string DiffText(BillRow r)
        {
            var dt = DateTime.ParseExact(r.Month, "yyyy-MM", CultureInfo.InvariantCulture);
            string prevKey = dt.AddMonths(-1).ToString("yyyy-MM");
            var prev = _rows.FirstOrDefault(x => x.Month == prevKey);
            if (prev == null) return "—";
            double diff = r.Total - prev.Total;
            return (diff >= 0 ? "+" : "") + diff.ToString("0.00") + " 元";
        }

        private void SaveCsv()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("月份,电量,水量,电价,水价,手动金额");
                foreach (var r in _rows)
                    sb.Append(r.Month).Append(',')
                      .Append(r.Elec.ToString(CultureInfo.InvariantCulture)).Append(',')
                      .Append(r.Water.ToString(CultureInfo.InvariantCulture)).Append(',')
                      .Append(r.ElecPrice.ToString(CultureInfo.InvariantCulture)).Append(',')
                      .Append(r.WaterPrice.ToString(CultureInfo.InvariantCulture)).Append(',')
                      .Append(r.Manual.HasValue ? r.Manual.Value.ToString(CultureInfo.InvariantCulture) : "")
                      .AppendLine();
                File.WriteAllText(CsvPath, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCsv()
        {
            try
            {
                _rows.Clear();
                if (!File.Exists(CsvPath)) return;
                var lines = File.ReadAllLines(CsvPath);
                for (int i = 1; i < lines.Length; i++)
                {
                    var p = lines[i].Split(',');
                    if (p.Length < 5) continue;
                    DateTime d;
                    if (!DateTime.TryParseExact(p[0], "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                    double v;
                    var row = new BillRow { Month = p[0] };
                    if (double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) row.Elec = v;
                    if (double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) row.Water = v;
                    if (double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) row.ElecPrice = v;
                    if (double.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) row.WaterPrice = v;
                    if (p.Length > 5 && !string.IsNullOrWhiteSpace(p[5]) &&
                        double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) row.Manual = v;
                    _rows.Add(row);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取历史数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshAll()
        {
            RefreshList();
            _chart.Invalidate();
            RefreshSummary();
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var r in _rows.OrderByDescending(x => x.Month))
            {
                var item = new ListViewItem(r.Month) { Tag = r };
                item.SubItems.Add(r.Elec.ToString("0.0"));
                item.SubItems.Add(r.Water.ToString("0.0"));
                item.SubItems.Add(r.ElecCost.ToString("0.00"));
                item.SubItems.Add(r.WaterCost.ToString("0.00"));
                item.SubItems.Add(r.Total.ToString("0.00"));
                string diff = DiffText(r);
                item.SubItems.Add(diff);
                if (diff.StartsWith("-")) item.ForeColor = Color.Green;
                else if (diff.StartsWith("+")) item.ForeColor = Color.Firebrick;
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
        }

        private void RefreshSummary()
        {
            double year = _rows.Sum(x => x.Total);
            var latest = _rows.OrderByDescending(x => x.Month).FirstOrDefault();
            string latestInfo = latest == null ? "" : "  最近月份 " + latest.Month + "：" + latest.Total.ToString("0.00") + " 元（" + DiffText(latest) + "）";
            _lblSummary.Text = "已记录 " + _rows.Count + " 个月，合计支出：" + year.ToString("0.00") + " 元。" + latestInfo;
        }

        private void ChartPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(_chart.BackColor);
            var data = _rows.OrderBy(x => x.Month).ToList();
            if (data.Count == 0)
            {
                using (var f = new Font("Microsoft YaHei UI", 10F))
                    g.DrawString("暂无数据，先在左侧添加月度记录", f, Brushes.Gray, 30, 40);
                return;
            }
            int left = 56, top = 26, right = 16, bottom = 34;
            int w = _chart.Width - left - right, h = _chart.Height - top - bottom;
            if (w < 60 || h < 40) return;
            double maxY = Math.Max(10, data.Max(x => x.Total)) * 1.15;
            Func<double, int> yOf = v => top + h - (int)(v / maxY * h);
            int stepX = data.Count == 1 ? w / 2 : w / (data.Count - 1);
            Func<int, int> xOf = i => left + (data.Count == 1 ? w / 2 : i * stepX);

            // 网格与 Y 轴刻度
            using (var gridPen = new Pen(Color.Gainsboro))
            using (var axisPen = new Pen(Color.Gray))
            using (var fAxis = new Font("Microsoft YaHei UI", 7.5f))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = top + h * i / 4;
                    g.DrawLine(gridPen, left, y, left + w, y);
                    double val = maxY * (4 - i) / 4;
                    g.DrawString(val.ToString("0"), fAxis, Brushes.Gray, 6, y - 6);
                }
                g.DrawLine(axisPen, left, top, left, top + h);
                g.DrawLine(axisPen, left, top + h, left + w, top + h);
            }

            // 三条折线：总额 / 电费 / 水费
            Action<Func<BillRow, double>, Color, string> drawLine = (sel, color, name) =>
            {
                using (var pen = new Pen(color, 2))
                {
                    if (data.Count == 1)
                    {
                        var rect = new Rectangle(xOf(0) - 3, yOf(sel(data[0])) - 3, 6, 6);
                        g.FillEllipse(new SolidBrush(color), rect);
                    }
                    else
                    {
                        var pts = data.Select((r, i) => new Point(xOf(i), yOf(sel(r)))).ToArray();
                        g.DrawLines(pen, pts);
                        foreach (var p in pts) g.FillEllipse(new SolidBrush(color), p.X - 3, p.Y - 3, 6, 6);
                    }
                }
            };
            drawLine(r => r.Total, Color.FromArgb(70, 70, 70), "总金额");
            drawLine(r => r.ElecCost, Color.OrangeRed, "电费");
            drawLine(r => r.WaterCost, Color.SteelBlue, "水费");

            // X 轴月份标签
            using (var fX = new Font("Microsoft YaHei UI", 7.5f))
            {
                int labelStep = data.Count > 14 ? 2 : 1;
                for (int i = 0; i < data.Count; i += labelStep)
                    g.DrawString(data[i].Month.Substring(5), fX, Brushes.Gray, xOf(i) - 12, top + h + 4);
            }
            // 图例
            using (var fL = new Font("Microsoft YaHei UI", 8.5f))
            {
                int lx = left + 10;
                g.FillRectangle(Brushes.DimGray, lx, 6, 22, 3); g.DrawString("总金额", fL, Brushes.DimGray, lx + 26, 0);
                g.FillRectangle(Brushes.OrangeRed, lx + 100, 6, 22, 3); g.DrawString("电费", fL, Brushes.OrangeRed, lx + 126, 0);
                g.FillRectangle(Brushes.SteelBlue, lx + 180, 6, 22, 3); g.DrawString("水费", fL, Brushes.SteelBlue, lx + 206, 0);
            }
        }
    }
}
