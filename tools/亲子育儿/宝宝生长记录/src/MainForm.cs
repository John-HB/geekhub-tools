using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GrowthRec
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "宝宝生长记录");

        class Rec { public DateTime Date; public double H, W, Months; }

        // 0-36 月 P50 简化参考锚点（男女通用）：月龄 / 身高cm / 体重kg
        static readonly double[] MA = { 0, 3, 6, 9, 12, 18, 24, 30, 36 };
        static readonly double[] HT = { 50.0, 61.5, 67.5, 71.5, 75.5, 82.5, 88.0, 92.5, 96.5 };
        static readonly double[] WT = { 3.3, 6.7, 8.2, 9.2, 10.0, 11.5, 12.7, 13.7, 14.6 };

        DateTimePicker dtpBirth, dtpRec;
        TextBox txtH, txtW;
        Label lblMsg, lblLatest;
        ListView lv;
        ChartPanel pnlChart;
        readonly List<Rec> recs = new List<Rec>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "宝宝生长记录";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(740, 760);
            MinimumSize = new Size(720, 720);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "出生日期：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            dtpBirth = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            dtpBirth.Value = DateTime.Today.AddMonths(-6);
            dtpBirth.ValueChanged += (s, e) => RefreshAll();
            p1.Controls.Add(dtpBirth);
            root.Controls.Add(p1);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 2) };
            p2.Controls.Add(new Label { Text = "记录日期：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            dtpRec = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            p2.Controls.Add(dtpRec);
            p2.Controls.Add(new Label { Text = "身高(cm)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtH = new TextBox { Width = 70 };
            p2.Controls.Add(txtH);
            p2.Controls.Add(new Label { Text = "体重(kg)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtW = new TextBox { Width = 70 };
            p2.Controls.Add(txtW);
            var btnAdd = new Button { Text = "添加记录", Width = 86, Height = 27 };
            btnAdd.Click += (s, e) => AddRec();
            p2.Controls.Add(btnAdd);
            var btnDel = new Button { Text = "删除选中", Width = 86, Height = 27 };
            btnDel.Click += (s, e) => DelRec();
            p2.Controls.Add(btnDel);
            root.Controls.Add(p2);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg);

            lv = new ListView { Width = 680, Height = 180, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("日期", 100);
            lv.Columns.Add("月龄", 90);
            lv.Columns.Add("身高(cm)", 90);
            lv.Columns.Add("体重(kg)", 90);
            lv.Columns.Add("身高评价", 110);
            lv.Columns.Add("体重评价", 110);
            root.Controls.Add(lv);

            lblLatest = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 6, 0, 0), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            root.Controls.Add(lblLatest);

            pnlChart = new ChartPanel { Width = 680, Height = 250, Margin = new Padding(0, 8, 0, 0), BorderStyle = BorderStyle.FixedSingle };
            pnlChart.Paint += PaintChart;
            root.Controls.Add(pnlChart);

            root.Controls.Add(new Label
            {
                Text = "评价依据内置 0-36 月简化参考范围（P50 上下浮动 ±10%，男女通用）：高于上限为偏高，低于下限为偏低。\r\n生长评价请以儿童保健医生的连续动态评估为准。本工具仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            LoadData();
        }

        double Interp(double[] xs, double[] ys, double x)
        {
            if (x <= xs[0]) return ys[0];
            if (x >= xs[xs.Length - 1]) return ys[ys.Length - 1];
            for (int i = 1; i < xs.Length; i++)
                if (x <= xs[i])
                {
                    double t = (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
                    return ys[i - 1] + t * (ys[i] - ys[i - 1]);
                }
            return ys[ys.Length - 1];
        }

        string EvalOne(double months, double v, double[] p50)
        {
            if (months < 0 || months > 36) return "超出参考范围";
            double p = Interp(MA, p50, months);
            if (v > p * 1.10) return "偏高";
            if (v < p * 0.90) return "偏低";
            return "正常";
        }

        void AddRec()
        {
            lblMsg.Text = "";
            double h, w;
            DateTime d = dtpRec.Value.Date, b = dtpBirth.Value.Date;
            if (d < b) { lblMsg.Text = "记录日期早于出生日期"; return; }
            if (d > DateTime.Today) { lblMsg.Text = "记录日期不能晚于今天"; return; }
            if (!double.TryParse(txtH.Text.Trim(), out h) || h < 20 || h > 150) { lblMsg.Text = "身高请输入 20-150 cm 的数字"; return; }
            if (!double.TryParse(txtW.Text.Trim(), out w) || w < 1 || w > 60) { lblMsg.Text = "体重请输入 1-60 kg 的数字"; return; }
            recs.RemoveAll(r => r.Date == d);   // 同一日期覆盖更新
            recs.Add(new Rec { Date = d, H = h, W = w, Months = (d - b).TotalDays / 30.436875 });
            recs.Sort((x, y) => x.Date.CompareTo(y.Date));
            Save();
            RefreshAll();
        }

        void DelRec()
        {
            if (lv.SelectedItems.Count == 0) return;
            var it = lv.SelectedItems[0];
            if (MessageBox.Show("确定删除 " + it.Text + " 的记录吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            recs.RemoveAll(r => r.Date == (DateTime)it.Tag);
            Save();
            RefreshAll();
        }

        void RefreshAll()
        {
            double b = dtpBirth.Value.Date.ToOADate();
            DateTime bd = dtpBirth.Value.Date;
            lv.BeginUpdate();
            lv.Items.Clear();
            for (int i = recs.Count - 1; i >= 0; i--)   // 最新在前
            {
                var r = recs[i];
                r.Months = (r.Date - bd).TotalDays / 30.436875;
                var it = new ListViewItem(r.Date.ToString("yyyy-MM-dd"));
                it.SubItems.Add(r.Months.ToString("F1") + " 月");
                it.SubItems.Add(r.H.ToString("F1"));
                it.SubItems.Add(r.W.ToString("F2"));
                it.SubItems.Add(EvalOne(r.Months, r.H, HT));
                it.SubItems.Add(EvalOne(r.Months, r.W, WT));
                it.Tag = r.Date;
                if (it.SubItems[4].Text != "正常" || it.SubItems[5].Text != "正常") it.ForeColor = Color.DarkOrange;
                lv.Items.Add(it);
            }
            lv.EndUpdate();

            if (recs.Count > 0)
            {
                var r = recs[recs.Count - 1];
                lblLatest.Text = "最新：" + r.Date.ToString("yyyy-MM-dd") + "（" + r.Months.ToString("F1") + " 月龄）身高 " +
                    r.H.ToString("F1") + "cm " + EvalOne(r.Months, r.H, HT) + "｜体重 " + r.W.ToString("F2") + "kg " + EvalOne(r.Months, r.W, WT);
            }
            else lblLatest.Text = "暂无记录，请在上方添加";
            pnlChart.Invalidate();
        }

        void PaintChart(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            int padL = 48, padR = 50, padT = 28, padB = 26;
            int w = pnlChart.Width, h = pnlChart.Height;
            g.DrawLine(Pens.Gainsboro, padL, padT, padL, h - padB);
            g.DrawLine(Pens.Gainsboro, padL, h - padB, w - padR, h - padB);
            for (int i = 1; i <= 3; i++)
                g.DrawLine(Pens.Gainsboro, padL, padT + (h - padT - padB) * i / 4, w - padR, padT + (h - padT - padB) * i / 4);

            if (recs.Count == 0)
            {
                g.DrawString("暂无数据，添加记录后显示身高/体重双曲线", Font, Brushes.Gray, w / 2 - 130, h / 2 - 8);
                return;
            }

            double maxM = 36;
            double hMin = double.MaxValue, hMax = double.MinValue, wMin = hMin, wMax = hMax;
            foreach (var r in recs)
            {
                if (r.Months > maxM) maxM = r.Months;
                hMin = Math.Min(hMin, r.H); hMax = Math.Max(hMax, r.H);
                wMin = Math.Min(wMin, r.W); wMax = Math.Max(wMax, r.W);
            }
            maxM += 1;
            if (hMax - hMin < 2) { hMax += 1; hMin -= 1; }
            if (wMax - wMin < 0.5) { wMax += 0.3; wMin -= 0.3; }
            hMin -= (hMax - hMin) * 0.12; hMax += (hMax - hMin) * 0.12;
            wMin -= (wMax - wMin) * 0.12; wMax += (wMax - wMin) * 0.12;

            double X(double m) { return padL + m / maxM * (w - padL - padR); }
            double Y(double v, double min, double max) { return (h - padB) - (v - min) / (max - min) * (h - padT - padB); }

            var pH = new List<PointF>();
            var pW = new List<PointF>();
            foreach (var r in recs)
            {
                pH.Add(new PointF((float)X(r.Months), (float)Y(r.H, hMin, hMax)));
                pW.Add(new PointF((float)X(r.Months), (float)Y(r.W, wMin, wMax)));
            }
            using (var penH = new Pen(Color.RoyalBlue, 2))
            using (var penW = new Pen(Color.SeaGreen, 2))
            {
                g.DrawLines(penH, pH.ToArray());
                g.DrawLines(penW, pW.ToArray());
            }
            foreach (var p in pH) g.FillEllipse(Brushes.RoyalBlue, p.X - 3, p.Y - 3, 6, 6);
            foreach (var p in pW) g.FillEllipse(Brushes.SeaGreen, p.X - 3, p.Y - 3, 6, 6);

            g.DrawString(hMax.ToString("F0"), Font, Brushes.RoyalBlue, 2, padT - 6);
            g.DrawString(hMin.ToString("F0"), Font, Brushes.RoyalBlue, 2, h - padB - 14);
            g.DrawString(wMax.ToString("F1"), Font, Brushes.SeaGreen, w - padR + 8, padT - 6);
            g.DrawString(wMin.ToString("F1"), Font, Brushes.SeaGreen, w - padR + 8, h - padB - 14);
            g.DrawString("0月", Font, Brushes.Gray, padL - 10, h - padB + 4);
            g.DrawString(Math.Round(maxM) + "月", Font, Brushes.Gray, w - padR - 24, h - padB + 4);
            g.DrawString("● 身高(cm)（左）　● 体重(kg)（右）　横轴：月龄", Font, Brushes.Black, padL + 10, 4);
        }

        // ---------- 持久化（CSV，手写转义） ----------
        static string Esc(string s)
        {
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(Path.Combine(DataDir, "birth.txt"), dtpBirth.Value.ToString("yyyy-MM-dd"), Encoding.UTF8);
                var sb = new StringBuilder();
                foreach (var r in recs)
                    sb.AppendLine(r.Date.ToString("yyyy-MM-dd") + "," + r.H.ToString("F1") + "," + r.W.ToString("F2"));
                File.WriteAllText(Path.Combine(DataDir, "records.csv"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        void LoadData()
        {
            try
            {
                string bf = Path.Combine(DataDir, "birth.txt");
                if (File.Exists(bf))
                {
                    DateTime d;
                    if (DateTime.TryParseExact(File.ReadAllText(bf).Trim(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d))
                        dtpBirth.Value = d;
                }
                string f = Path.Combine(DataDir, "records.csv");
                if (File.Exists(f))
                {
                    foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                    {
                        var p = ParseLine(line);
                        if (p.Length < 3) continue;
                        DateTime d;
                        double hh, ww;
                        if (DateTime.TryParseExact(p[0], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d) &&
                            double.TryParse(p[1], out hh) && double.TryParse(p[2], out ww))
                            recs.Add(new Rec { Date = d, H = hh, W = ww, Months = (d - dtpBirth.Value.Date).TotalDays / 30.436875 });
                    }
                    recs.Sort((x, y) => x.Date.CompareTo(y.Date));
                }
            }
            catch { }
        }

        static string[] ParseLine(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQ)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQ = false;
                    }
                    else cur.Append(c);
                }
                else
                {
                    if (c == '"') inQ = true;
                    else if (c == ',') { list.Add(cur.ToString()); cur.Length = 0; }
                    else cur.Append(c);
                }
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }
    }

    // 双缓冲图表面板（避免闪烁）
    class ChartPanel : Panel { public ChartPanel() { DoubleBuffered = true; } }
}
