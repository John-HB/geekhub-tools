using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace WeightChart
{
    public class WeightEntry
    {
        public DateTime Date;
        public double Weight;
        public string Note;
    }

    public class MainForm : Form
    {
        List<WeightEntry> entries = new List<WeightEntry>();
        ListView lv;
        ChartPanel chart;
        ComboBox cbRange;
        TextBox txtTarget;
        Label lblTrend;

        string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "体重记录曲线");
        }

        string CsvPath() { return Path.Combine(Dir(), "weight.csv"); }
        string TargetPath() { return Path.Combine(Dir(), "target.txt"); }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "体重记录曲线";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(900, 600);
            MinimumSize = new Size(800, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 76, Padding = new Padding(10, 8, 0, 0), WrapContents = true };
            var btnAdd = new Button { Text = "添加记录", AutoSize = true };
            btnAdd.Click += (s, e) => AddEntry();
            var btnDel = new Button { Text = "删除选中", AutoSize = true };
            btnDel.Click += (s, e) => DeleteSelected();
            top.Controls.Add(btnAdd);
            top.Controls.Add(btnDel);
            top.Controls.Add(new Label { Text = "曲线范围：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            cbRange = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            cbRange.Items.AddRange(new object[] { "最近 30 天", "最近 90 天", "全部" });
            cbRange.SelectedIndex = 2;
            cbRange.SelectedIndexChanged += (s, e) => RefreshAll();
            top.Controls.Add(cbRange);
            top.Controls.Add(new Label { Text = "目标体重(kg)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtTarget = new TextBox { Width = 70 };
            txtTarget.TextChanged += (s, e) => { SaveTarget(); chart.Target = GetTarget(); chart.Invalidate(); };
            top.Controls.Add(txtTarget);

            lblTrend = new Label { Dock = DockStyle.Top, Height = 26, AutoSize = false, Padding = new Padding(12, 4, 0, 0), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue };

            chart = new ChartPanel { Dock = DockStyle.Fill };
            chart.Target = GetTarget();

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("日期", 90);
            lv.Columns.Add("体重(kg)", 90, HorizontalAlignment.Right);
            lv.Columns.Add("较上次", 80, HorizontalAlignment.Right);
            lv.Columns.Add("备注", 240);

            var split = new SplitContainer { Dock = DockStyle.Fill };
            split.Panel1.Controls.Add(lv);
            split.Panel2.Controls.Add(chart);
            SplitterSafety.Set(split, 380);
            split.SplitterWidth = 6;

            Controls.Add(split);
            Controls.Add(lblTrend);
            Controls.Add(top);

            LoadEntries();
            LoadTarget();
            RefreshAll();
        }

        double? GetTarget()
        {
            double v;
            if (double.TryParse(txtTarget.Text.Trim(), out v) && v > 20 && v < 400) return v;
            return null;
        }

        void LoadEntries()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                if (!File.Exists(CsvPath())) return;
                foreach (var line in File.ReadAllLines(CsvPath(), Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var p = SplitCsv(line);
                    if (p.Length < 2) continue;
                    DateTime d; double w;
                    if (!DateTime.TryParseExact(p[0], "yyyy-MM-dd", null, DateTimeStyles.None, out d)) continue;
                    if (!double.TryParse(p[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out w) || w <= 0 || w > 500) continue;
                    entries.Add(new WeightEntry { Date = d, Weight = w, Note = p.Length >= 3 ? UnCsv(p[2]) : "" });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取体重记录失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        bool SaveEntries()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                var sb = new StringBuilder();
                foreach (var e in entries.OrderBy(x => x.Date))
                {
                    sb.AppendLine(e.Date.ToString("yyyy-MM-dd") + "," +
                        e.Weight.ToString("0.##", CultureInfo.InvariantCulture) + "," + Csv(e.Note));
                }
                File.WriteAllText(CsvPath(), sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存体重记录失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        void SaveTarget()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                File.WriteAllText(TargetPath(), txtTarget.Text.Trim(), Encoding.UTF8);
            }
            catch { /* 忽略 */ }
        }

        void LoadTarget()
        {
            try
            {
                if (File.Exists(TargetPath())) txtTarget.Text = File.ReadAllText(TargetPath(), Encoding.UTF8).Trim();
            }
            catch { /* 忽略 */ }
        }

        static string Csv(string s)
        {
            s = s ?? "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n")) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
        static string UnCsv(string s) { return (s ?? "").Replace("\"\"", "\""); }

        static string[] SplitCsv(string line)
        {
            var list = new List<string>();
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
                else if (c == ',') { list.Add(cur.ToString()); cur.Clear(); }
                else cur.Append(c);
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        IEnumerable<WeightEntry> Filtered()
        {
            int days = cbRange.SelectedIndex == 0 ? 30 : cbRange.SelectedIndex == 1 ? 90 : int.MaxValue;
            if (days == int.MaxValue) return entries.OrderBy(x => x.Date);
            var from = DateTime.Today.AddDays(-days);
            return entries.Where(x => x.Date >= from).OrderBy(x => x.Date);
        }

        void RefreshAll()
        {
            var list = Filtered().ToList();
            lv.BeginUpdate();
            lv.Items.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                string diff = "";
                if (i > 0)
                {
                    double d = list[i].Weight - list[i - 1].Weight;
                    diff = (d >= 0 ? "+" : "") + d.ToString("0.##");
                }
                var row = new ListViewItem(list[i].Date.ToString("yyyy-MM-dd"));
                row.SubItems.Add(list[i].Weight.ToString("0.##"));
                row.SubItems.Add(diff);
                row.SubItems.Add(list[i].Note ?? "");
                row.Tag = list[i];
                lv.Items.Add(row);
            }
            lv.EndUpdate();

            chart.SetData(list);

            // 趋势：最新一条 vs 上一次记录
            if (list.Count >= 2)
            {
                double d = list[list.Count - 1].Weight - list[list.Count - 2].Weight;
                lblTrend.Text = string.Format("最新 {0:F1} kg（{1:yyyy-MM-dd}），较上次{2}{3:F2} kg",
                    list[list.Count - 1].Weight, list[list.Count - 1].Date, d >= 0 ? "增 " : "减 ", Math.Abs(d));
            }
            else if (list.Count == 1)
                lblTrend.Text = string.Format("最新 {0:F1} kg（{1:yyyy-MM-dd}），暂无上次记录可比", list[0].Weight, list[0].Date);
            else
                lblTrend.Text = "暂无记录，点击「添加记录」开始";
        }

        void AddEntry()
        {
            using (var dlg = new AddWeightForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    entries.Add(dlg.Result);
                    if (SaveEntries()) RefreshAll();
                }
            }
        }

        void DeleteSelected()
        {
            if (lv.SelectedItems.Count == 0) { MessageBox.Show("请先在列表中选中要删除的记录。", "提示"); return; }
            if (MessageBox.Show(string.Format("确定删除选中的 {0} 条体重记录吗？删除后不可恢复。", lv.SelectedItems.Count),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (ListViewItem it in lv.SelectedItems)
                entries.Remove((WeightEntry)it.Tag);
            if (SaveEntries()) RefreshAll();
        }
    }

    // 自绘折线图：自动缩放坐标 + 目标体重虚线
    public class ChartPanel : Panel
    {
        List<WeightEntry> data = new List<WeightEntry>();
        double? target;
        public double? Target { set { target = value; } }

        public ChartPanel() { DoubleBuffered = true; BackColor = Color.White; }

        public void SetData(List<WeightEntry> d)
        {
            data = d ?? new List<WeightEntry>();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.White);
            int left = 56, right = 20, top = 24, bottom = 36;
            int w = Width - left - right, h = Height - top - bottom;
            if (w < 50 || h < 50)
            {
                g.DrawString("窗口太小", Font, Brushes.Gray, 10, 10);
                return;
            }
            if (data.Count == 0)
            {
                g.DrawString("暂无数据", Font, Brushes.Gray, 10, 10);
                return;
            }

            double min = data.Min(x => x.Weight), max = data.Max(x => x.Weight);
            if (target.HasValue) { min = Math.Min(min, target.Value); max = Math.Max(max, target.Value); }
            double pad = Math.Max((max - min) * 0.15, 0.8);
            min -= pad; max += pad;

            var d0 = data[0].Date;
            var d1 = data[data.Count - 1].Date;
            double days = Math.Max((d1 - d0).TotalDays, 1);

            Func<DateTime, float> xOf = dt => (float)(left + (dt - d0).TotalDays / days * w);
            Func<double, float> yOf = v => (float)(top + (1 - (v - min) / (max - min)) * h);

            // 网格与 Y 轴刻度
            int gridN = 5;
            using (var penGrid = new Pen(Color.Gainsboro))
            using (var font = new Font("Microsoft YaHei UI", 8F))
            {
                for (int i = 0; i <= gridN; i++)
                {
                    float y = top + i * h / gridN;
                    g.DrawLine(penGrid, left, y, left + w, y);
                    double v = max - (max - min) * i / gridN;
                    g.DrawString(v.ToString("0.#"), font, Brushes.Gray, 4, y - 7);
                }
                // X 轴首尾日期
                g.DrawString(d0.ToString("MM-dd"), font, Brushes.Gray, left, top + h + 6);
                string endLabel = d1.ToString("MM-dd");
                g.DrawString(endLabel, font, Brushes.Gray, left + w - g.MeasureString(endLabel, font).Width, top + h + 6);
            }

            // 目标体重虚线
            if (target.HasValue)
            {
                float ty = yOf(target.Value);
                using (var penT = new Pen(Color.Green) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                {
                    g.DrawLine(penT, left, ty, left + w, ty);
                    g.DrawString("目标 " + target.Value.ToString("0.#"), Font, Brushes.Green, left + 6, ty - 16);
                }
            }

            // 折线与数据点
            if (data.Count >= 2)
            {
                var pts = data.Select(x => new PointF(xOf(x.Date), yOf(x.Weight))).ToArray();
                using (var penLine = new Pen(Color.SteelBlue, 2f))
                    g.DrawLines(penLine, pts);
            }
            using (var brushDot = new SolidBrush(Color.IndianRed))
            {
                foreach (var x in data)
                    g.FillEllipse(brushDot, xOf(x.Date) - 3, yOf(x.Weight) - 3, 6, 6);
            }
            // 最新值标注
            var last = data[data.Count - 1];
            g.DrawString(last.Weight.ToString("0.#"), Font, Brushes.IndianRed, xOf(last.Date) + 6, yOf(last.Weight) - 14);
        }
    }

    public class AddWeightForm : Form
    {
        public WeightEntry Result;
        DateTimePicker dtp;
        TextBox txtWeight, txtNote;
        Label lblMsg;

        public AddWeightForm()
        {
            Text = "添加体重记录";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(400, 240);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;

            var l1 = new Label { Text = "日期：", AutoSize = true, Location = new Point(20, 22) };
            dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(110, 18), Width = 180 };
            var l2 = new Label { Text = "体重(kg)：", AutoSize = true, Location = new Point(20, 56) };
            txtWeight = new TextBox { Location = new Point(110, 52), Width = 180 };
            var l3 = new Label { Text = "备注：", AutoSize = true, Location = new Point(20, 90) };
            txtNote = new TextBox { Location = new Point(110, 86), Width = 240 };
            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Location = new Point(110, 118) };
            var btnOk = new Button { Text = "保存", Location = new Point(110, 150), Width = 80 };
            btnOk.Click += (s, e) =>
            {
                double w;
                if (!double.TryParse(txtWeight.Text.Trim(), out w) || w < 20 || w > 500)
                { lblMsg.Text = "请输入有效体重（20-500 kg）"; return; }
                Result = new WeightEntry { Date = dtp.Value.Date, Weight = w, Note = txtNote.Text.Trim() };
                DialogResult = DialogResult.OK;
            };
            var btnCancel = new Button { Text = "取消", Location = new Point(210, 150), Width = 80, DialogResult = DialogResult.Cancel };
            Controls.AddRange(new Control[] { l1, dtp, l2, txtWeight, l3, txtNote, lblMsg, btnOk, btnCancel });
            AcceptButton = btnOk;
        }
    }
}
