using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PetWeight
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "宠物体重记录");

        class Rec { public DateTime Date; public double W; }

        DateTimePicker dtp;
        TextBox txtW;
        Label lblMsg, lblLatest;
        ListView lv;
        ChartPanel pnlChart;
        readonly List<Rec> recs = new List<Rec>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "宠物体重记录";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(700, 720);
            MinimumSize = new Size(680, 680);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "称重日期：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            p2.Controls.Add(dtp);
            p2.Controls.Add(new Label { Text = "体重(kg)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtW = new TextBox { Width = 80 };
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

            lv = new ListView { Width = 640, Height = 200, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("日期", 120);
            lv.Columns.Add("体重(kg)", 110);
            lv.Columns.Add("环比变化", 200);
            root.Controls.Add(lv);

            lblLatest = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 6, 0, 0), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            root.Controls.Add(lblLatest);

            pnlChart = new ChartPanel { Width = 640, Height = 260, Margin = new Padding(0, 8, 0, 0), BorderStyle = BorderStyle.FixedSingle };
            pnlChart.Paint += PaintChart;
            root.Controls.Add(pnlChart);

            root.Controls.Add(new Label { Text = "环比 = 与上一条记录比较；体重短期波动 5% 以内多属正常，持续上升或下降建议体检。\r\n犬猫体重判断请结合体况评分（BCS），本工具仅供参考。", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) });
            Controls.Add(root);

            LoadData();
            RefreshAll();
        }

        void AddRec()
        {
            lblMsg.Text = "";
            double w;
            if (!double.TryParse(txtW.Text.Trim(), out w) || w < 0.1 || w > 200)
            { lblMsg.Text = "体重请输入 0.1-200 kg 的数字"; return; }
            if (dtp.Value.Date > DateTime.Today) { lblMsg.Text = "日期不能晚于今天"; return; }
            recs.RemoveAll(r => r.Date == dtp.Value.Date);   // 同日覆盖
            recs.Add(new Rec { Date = dtp.Value.Date, W = w });
            recs.Sort((x, y) => x.Date.CompareTo(y.Date));
            txtW.Text = "";
            Save();
            RefreshAll();
        }

        void DelRec()
        {
            if (lv.SelectedItems.Count == 0) return;
            var it = lv.SelectedItems[0];
            if (MessageBox.Show("确定删除 " + it.Text + " 的体重记录吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            recs.RemoveAll(r => r.Date == (DateTime)it.Tag);
            Save();
            RefreshAll();
        }

        void RefreshAll()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            for (int i = recs.Count - 1; i >= 0; i--)   // 最新在前
            {
                var r = recs[i];
                var it = new ListViewItem(r.Date.ToString("yyyy-MM-dd"));
                it.SubItems.Add(r.W.ToString("F2"));
                if (i == 0) it.SubItems.Add("—（首条）");
                else
                {
                    double prev = recs[i - 1].W;
                    double d = r.W - prev;
                    double pct = prev == 0 ? 0 : d / prev * 100;
                    string s = string.Format("{0:+0.00;-0.00} kg（{1:+0.0;-0.0}%）", d, pct);
                    it.SubItems.Add(s);
                    if (d > 0) it.ForeColor = Color.DarkOrange;
                    else if (d < 0) it.ForeColor = Color.RoyalBlue;
                }
                it.Tag = r.Date;
                lv.Items.Add(it);
            }
            lv.EndUpdate();

            if (recs.Count > 0)
            {
                var r = recs[recs.Count - 1];
                lblLatest.Text = "最新：" + r.Date.ToString("yyyy-MM-dd") + " 体重 " + r.W.ToString("F2") + " kg";
            }
            else lblLatest.Text = "暂无记录";
            pnlChart.Invalidate();
        }

        void PaintChart(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            int padL = 52, padR = 20, padT = 30, padB = 26;
            int w = pnlChart.Width, h = pnlChart.Height;
            g.DrawLine(Pens.Gainsboro, padL, padT, padL, h - padB);
            g.DrawLine(Pens.Gainsboro, padL, h - padB, w - padR, h - padB);
            for (int i = 1; i <= 3; i++)
                g.DrawLine(Pens.Gainsboro, padL, padT + (h - padT - padB) * i / 4, w - padR, padT + (h - padT - padB) * i / 4);

            if (recs.Count == 0)
            {
                g.DrawString("暂无数据，添加记录后显示体重趋势曲线", Font, Brushes.Gray, w / 2 - 120, h / 2 - 8);
                return;
            }

            double min = double.MaxValue, max = double.MinValue;
            foreach (var r in recs) { min = Math.Min(min, r.W); max = Math.Max(max, r.W); }
            if (max - min < 0.4) { max += 0.2; min -= 0.2; }
            min -= (max - min) * 0.12; max += (max - min) * 0.12;

            DateTime d0 = recs[0].Date, d1 = recs[recs.Count - 1].Date;
            double span = Math.Max((d1 - d0).TotalDays, 1);

            double X(DateTime d) { return padL + (d - d0).TotalDays / span * (w - padL - padR); }
            double Y(double v) { return (h - padB) - (v - min) / (max - min) * (h - padT - padB); }

            var pts = new List<PointF>();
            foreach (var r in recs) pts.Add(new PointF((float)X(r.Date), (float)Y(r.W)));
            using (var pen = new Pen(Color.SeaGreen, 2))
                g.DrawLines(pen, pts.ToArray());
            foreach (var p in pts) g.FillEllipse(Brushes.SeaGreen, p.X - 3, p.Y - 3, 6, 6);

            g.DrawString(max.ToString("F1") + "kg", Font, Brushes.Gray, 2, padT - 6);
            g.DrawString(min.ToString("F1") + "kg", Font, Brushes.Gray, 2, h - padB - 14);
            g.DrawString(recs[0].Date.ToString("MM-dd"), Font, Brushes.Gray, padL - 14, h - padB + 4);
            g.DrawString(recs[recs.Count - 1].Date.ToString("MM-dd"), Font, Brushes.Gray, w - padR - 30, h - padB + 4);
            g.DrawString("体重趋势（横轴：日期）", Font, Brushes.Black, padL + 10, 4);
        }

        // ---------- 持久化（CSV） ----------
        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                foreach (var r in recs)
                    sb.AppendLine(r.Date.ToString("yyyy-MM-dd") + "," + r.W.ToString("F2"));
                File.WriteAllText(Path.Combine(DataDir, "records.csv"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        void LoadData()
        {
            try
            {
                string f = Path.Combine(DataDir, "records.csv");
                if (!File.Exists(f)) return;
                foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = line.Split(',');
                    if (p.Length < 2) continue;
                    DateTime d;
                    double w;
                    if (DateTime.TryParseExact(p[0], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d) &&
                        double.TryParse(p[1], out w))
                        recs.Add(new Rec { Date = d, W = w });
                }
                recs.Sort((x, y) => x.Date.CompareTo(y.Date));
            }
            catch { }
        }
    }

    // 双缓冲图表面板
    class ChartPanel : Panel { public ChartPanel() { DoubleBuffered = true; } }
}
