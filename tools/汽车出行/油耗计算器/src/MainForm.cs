using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FuelCalc
{
    public class FuelRecord
    {
        public DateTime Date;
        public double Odo;       // 里程表读数 km
        public double Liters;    // 加油量 L
        public double Price;     // 单价 元/L
        public bool Full;        // 是否加满
        public double? Interval; // 距上次加满区间的百公里油耗（仅加满记录有值）
        public double Amount { get { return Math.Round(Liters * Price, 2); } }
    }

    public class MainForm : Form
    {
        private readonly List<FuelRecord> _records = new List<FuelRecord>();
        private DateTimePicker _dtpDate;
        private NumericUpDown _numOdo, _numLiters, _numPrice;
        private CheckBox _chkFull;
        private ListView _lv;
        private Label _lblStats;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "油耗计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(980, 640);
            MinimumSize = new Size(880, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();
            LoadCsv();
            RecalcAll();
        }

        private static string CsvPath
        {
            get
            {
                // 数据目录兜底创建
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "油耗计算器");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "fuel.csv");
            }
        }

        private void BuildUi()
        {
            var top = new GroupBox { Text = "添加加油记录", Dock = DockStyle.Top, Height = 84 };

            var lblDate = new Label { Text = "日期:", AutoSize = true, Location = new Point(14, 38) };
            _dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(58, 34), Width = 108 };
            var lblOdo = new Label { Text = "里程表(km):", AutoSize = true, Location = new Point(182, 38) };
            _numOdo = new NumericUpDown { Location = new Point(278, 34), Width = 100, Maximum = 3000000, DecimalPlaces = 1 };
            var lblLiters = new Label { Text = "加油量(L):", AutoSize = true, Location = new Point(396, 38) };
            _numLiters = new NumericUpDown { Location = new Point(478, 34), Width = 84, Maximum = 500, DecimalPlaces = 2 };
            var lblPrice = new Label { Text = "单价(元/L):", AutoSize = true, Location = new Point(580, 38) };
            _numPrice = new NumericUpDown { Location = new Point(668, 34), Width = 84, Maximum = 30, DecimalPlaces = 2 };
            _chkFull = new CheckBox { Text = "本次加满", AutoSize = true, Location = new Point(772, 35), Checked = true };
            var btnAdd = new Button { Text = "添加记录", Location = new Point(852, 30), Width = 100, Height = 32 };
            btnAdd.Click += OnAdd;
            top.Controls.AddRange(new Control[] { lblDate, _dtpDate, lblOdo, _numOdo, lblLiters, _numLiters, lblPrice, _numPrice, _chkFull, btnAdd });

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 92 };
            _lblStats = new Label
            {
                Dock = DockStyle.Fill,
                Text = "暂无统计数据",
                Padding = new Padding(12, 10, 4, 4),
                BackColor = Color.FromArgb(245, 246, 250)
            };
            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 232,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(6, 6, 6, 6),
                WrapContents = false
            };
            var btnDel = new Button { Text = "删除选中记录", Width = 214, Height = 34 };
            btnDel.Click += OnDelete;
            var btnExport = new Button { Text = "导出 CSV", Width = 214, Height = 34 };
            btnExport.Click += OnExport;
            btnPanel.Controls.Add(btnDel);
            btnPanel.Controls.Add(btnExport);
            bottom.Controls.Add(_lblStats);
            bottom.Controls.Add(btnPanel);

            _lv = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = true,
                GridLines = true,
                HideSelection = false
            };
            _lv.Columns.Add("日期", 100);
            _lv.Columns.Add("里程表(km)", 110);
            _lv.Columns.Add("加油量(L)", 100);
            _lv.Columns.Add("单价(元/L)", 100);
            _lv.Columns.Add("金额(元)", 100);
            _lv.Columns.Add("加满", 70);
            _lv.Columns.Add("区间油耗(L/100km)", 160);

            Controls.Add(_lv);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void OnAdd(object sender, EventArgs e)
        {
            try
            {
                double odo = (double)_numOdo.Value;
                double liters = (double)_numLiters.Value;
                double price = (double)_numPrice.Value;
                if (liters <= 0) { MessageBox.Show("加油量必须大于 0。", "输入有误", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                if (price <= 0) { MessageBox.Show("单价必须大于 0。", "输入有误", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                double maxOdo = _records.Count == 0 ? -1 : _records.Max(r => r.Odo);
                if (odo <= maxOdo)
                {
                    var r = MessageBox.Show("里程表读数不大于已有记录的最大值，区间油耗可能不准，仍要添加吗？",
                        "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return;
                }

                var rec = new FuelRecord { Date = _dtpDate.Value.Date, Odo = odo, Liters = liters, Price = price, Full = _chkFull.Checked };
                _records.Add(rec);
                RecalcAll();
                // 顺手预填一个更大的里程，方便连续录入
                decimal next = _numOdo.Value + 400;
                if (next > _numOdo.Maximum) next = _numOdo.Value;
                _numOdo.Value = next;
                _numLiters.Value = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("添加记录失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelete(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) { MessageBox.Show("请先在列表中选中要删除的记录。", "提示"); return; }
            var r = MessageBox.Show("确定删除选中的 " + _lv.SelectedItems.Count + " 条记录吗？删除后不可恢复。",
                "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;
            foreach (ListViewItem it in _lv.SelectedItems)
            {
                var rec = it.Tag as FuelRecord;
                if (rec != null) _records.Remove(rec);
            }
            RecalcAll();
        }

        private void OnExport(object sender, EventArgs e)
        {
            try
            {
                if (_records.Count == 0) { MessageBox.Show("暂无记录可导出。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "油耗记录.csv" })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("日期,里程表(km),加油量(L),单价(元/L),金额(元),是否加满,区间油耗(L/100km)");
                    foreach (var r in _records.OrderByDescending(x => x.Odo))
                    {
                        sb.Append(r.Date.ToString("yyyy-MM-dd")).Append(',')
                          .Append(r.Odo.ToString("0.#", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Liters.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Price.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Amount.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                          .Append(r.Full ? "加满" : "未加满").Append(',')
                          .Append(r.Interval.HasValue ? r.Interval.Value.ToString("0.00", CultureInfo.InvariantCulture) : "")
                          .AppendLine();
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出到：\n" + dlg.FileName, "导出成功");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 重排序、计算满箱区间油耗并落盘
        private void RecalcAll()
        {
            try
            {
                _records.Sort((a, b) => a.Odo.CompareTo(b.Odo));
                for (int i = 0; i < _records.Count; i++) _records[i].Interval = null;
                int lastFull = -1;
                for (int i = 0; i < _records.Count; i++)
                {
                    if (!_records[i].Full) continue;
                    if (lastFull >= 0)
                    {
                        double dist = _records[i].Odo - _records[lastFull].Odo;
                        double liters = 0;
                        for (int j = lastFull + 1; j <= i; j++) liters += _records[j].Liters;
                        if (dist > 0 && liters > 0) _records[i].Interval = liters / dist * 100.0;
                    }
                    lastFull = i;
                }
                SaveCsv();
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshList();
            RefreshStats();
        }

        private void RefreshList()
        {
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var r in _records.OrderByDescending(x => x.Odo))
            {
                var item = new ListViewItem(r.Date.ToString("yyyy-MM-dd")) { Tag = r };
                item.SubItems.Add(r.Odo.ToString("0.#"));
                item.SubItems.Add(r.Liters.ToString("0.00"));
                item.SubItems.Add(r.Price.ToString("0.00"));
                item.SubItems.Add(r.Amount.ToString("0.00"));
                item.SubItems.Add(r.Full ? "加满" : "未加满");
                item.SubItems.Add(r.Interval.HasValue ? r.Interval.Value.ToString("0.00") : "—");
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();
        }

        private void RefreshStats()
        {
            var fulls = _records.Where(r => r.Full).OrderBy(r => r.Odo).ToList();
            string avg = "--", km = "--", cost = "--", litersTotal = "--", perKm = "--";
            double totalCost = _records.Sum(r => r.Amount);
            double totalLiters = _records.Sum(r => r.Liters);
            if (_records.Count >= 2)
            {
                double dist = _records.Max(r => r.Odo) - _records.Min(r => r.Odo);
                km = dist.ToString("0.#") + " km";
                cost = totalCost.ToString("0.00") + " 元";
                litersTotal = totalLiters.ToString("0.00") + " L";
                if (dist > 0 && totalCost > 0) perKm = (totalCost / dist).ToString("0.000") + " 元/km";
            }
            if (fulls.Count >= 2)
            {
                int iFirst = _records.IndexOf(fulls[0]);
                int iLast = _records.IndexOf(fulls[fulls.Count - 1]);
                double d = fulls[fulls.Count - 1].Odo - fulls[0].Odo;
                double l = 0;
                for (int j = iFirst + 1; j <= iLast; j++) l += _records[j].Liters;
                if (d > 0 && l > 0) avg = (l / d * 100.0).ToString("0.00") + " L/100km";
            }
            _lblStats.Text = "平均油耗(满箱区间): " + avg + "      总里程: " + km + "      总加油量: " + litersTotal +
                             "      总花费: " + cost + "      每公里成本: " + perKm;
        }

        private void SaveCsv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("日期,里程表km,加油量L,单价,是否加满");
            foreach (var r in _records)
            {
                sb.Append(r.Date.ToString("yyyy-MM-dd")).Append(',')
                  .Append(r.Odo.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(r.Liters.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(r.Price.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(r.Full ? "1" : "0").AppendLine();
            }
            File.WriteAllText(CsvPath, sb.ToString(), new UTF8Encoding(true));
        }

        private void LoadCsv()
        {
            try
            {
                _records.Clear();
                if (!File.Exists(CsvPath)) return;
                var lines = File.ReadAllLines(CsvPath);
                for (int i = 1; i < lines.Length; i++) // 首行为表头
                {
                    var parts = SplitCsvLine(lines[i]);
                    if (parts.Length < 5) continue;
                    DateTime d;
                    if (!DateTime.TryParse(parts[0], out d)) continue;
                    double v;
                    var rec = new FuelRecord { Date = d.Date };
                    if (double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) rec.Odo = v;
                    if (double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) rec.Liters = v;
                    if (double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) rec.Price = v;
                    rec.Full = parts[4].Trim() == "1" || parts[4].Trim() == "加满";
                    if (rec.Odo > 0 && rec.Liters > 0) _records.Add(rec);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取历史数据失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 极简 CSV 解析：支持带引号字段
        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            var cur = new StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else cur.Append(c);
                }
                else if (c == '"') inQuote = true;
                else if (c == ',') { result.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(c);
            }
            result.Add(cur.ToString());
            return result.ToArray();
        }
    }
}
