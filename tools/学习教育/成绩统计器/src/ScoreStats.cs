using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace ScoreStats
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class Student { public string Name; public double Score; }

    internal class MainForm : Form
    {
        TextBox _txtInput;
        NumericUpDown _numPass, _numGood;
        ListView _lv;
        Label _lblSummary;
        Panel _chart;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "成绩统计器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 600);
            DoubleBuffered = true;

            var left = new Panel { Dock = DockStyle.Left, Width = 330, Padding = new Padding(8) };
            _txtInput = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10F), Text = "张三\t85\r\n李四\t92\r\n王五\t47\r\n赵六\t66\r\n钱七\t78\r\n孙八\t90\r\n周九\t58\r\n吴十\t83" };
            var btnLoad = new Button { Text = "导入 txt", Dock = DockStyle.Top, Height = 30 };
            var btnCalc = new Button { Text = "统 计", Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            var opt = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, FlowDirection = FlowDirection.LeftToRight };
            opt.Controls.Add(new Label { Text = "及格线", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _numPass = new NumericUpDown { Width = 50, Minimum = 0, Maximum = 150, Value = 60 };
            opt.Controls.Add(_numPass);
            opt.Controls.Add(new Label { Text = " 优秀线", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _numGood = new NumericUpDown { Width = 50, Minimum = 0, Maximum = 150, Value = 85 };
            opt.Controls.Add(_numGood);
            var btnExport = new Button { Text = "导出 CSV", Dock = DockStyle.Top, Height = 30 };
            left.Controls.Add(_txtInput);
            left.Controls.Add(opt);
            left.Controls.Add(btnCalc);
            left.Controls.Add(btnLoad);
            left.Controls.Add(btnExport);
            btnLoad.BringToFront();
            opt.BringToFront();
            btnCalc.BringToFront();
            btnExport.BringToFront();

            _lblSummary = new Label { Dock = DockStyle.Top, Height = 46, Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(40, 80, 150), Text = "输入左侧名单（每行：姓名<Tab>分数），点「统 计」" };
            _chart = new Panel { Dock = DockStyle.Top, Height = 180, BackColor = Color.White };
            _lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, Font = new Font("Microsoft YaHei UI", 9.5F) };
            _lv.Columns.Add("排名", 60);
            _lv.Columns.Add("姓名", 120);
            _lv.Columns.Add("分数", 80);
            _lv.Columns.Add("等级", 80);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            right.Controls.Add(_lv);
            right.Controls.Add(_chart);
            right.Controls.Add(_lblSummary);
            _chart.BringToFront();
            _lblSummary.BringToFront();

            Controls.Add(right);
            Controls.Add(left);

            btnCalc.Click += (s, e) => Calc();
            btnLoad.Click += (s, e) => LoadTxt();
            btnExport.Click += (s, e) => ExportCsv();
            Paint += (s, e) => { };
            _chart.Paint += Chart_Paint;
        }

        List<Student> _students = new List<Student>();

        void LoadTxt()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string text = File.ReadAllText(dlg.FileName, DetectEncoding(dlg.FileName));
                    _txtInput.Text = text;
                    Calc();
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
            }
        }

        static Encoding DetectEncoding(string path)
        {
            var bytes = new byte[3];
            using (var fs = File.OpenRead(path)) fs.Read(bytes, 0, 3);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return new UTF8Encoding(false);
            try
            {
                var strict = new UTF8Encoding(false, true);
                strict.GetString(File.ReadAllBytes(path));
                return new UTF8Encoding(false);
            }
            catch { return Encoding.GetEncoding("GB18030"); }
        }

        void Calc()
        {
            _students.Clear();
            int bad = 0;
            foreach (var line in _txtInput.Lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split('\t');
                if (parts.Length < 2) parts = line.Split(new[] { ' ', ',', '，' }, StringSplitOptions.RemoveEmptyEntries);
                double v;
                if (parts.Length < 2 || !double.TryParse(parts[parts.Length - 1].Trim(), out v)) { bad++; continue; }
                _students.Add(new Student { Name = parts[0].Trim(), Score = v });
            }

            var sorted = _students.OrderByDescending(x => x.Score).ToList();
            _lv.BeginUpdate();
            _lv.Items.Clear();
            for (int i = 0; i < sorted.Count; i++)
            {
                var stu = sorted[i];
                double pass = (double)_numPass.Value, good = (double)_numGood.Value;
                string grade = stu.Score >= good ? "优秀" : stu.Score >= pass ? "及格" : "不及格";
                var item = new ListViewItem((i + 1).ToString());
                item.SubItems.Add(stu.Name);
                item.SubItems.Add(stu.Score.ToString("0.#"));
                item.SubItems.Add(grade);
                item.ForeColor = stu.Score < pass ? Color.Firebrick : stu.Score >= good ? Color.SeaGreen : Color.Black;
                _lv.Items.Add(item);
            }
            _lv.EndUpdate();

            if (_students.Count > 0)
            {
                double pass = (double)_numPass.Value, good = (double)_numGood.Value;
                double avg = _students.Average(x => x.Score);
                int passCnt = _students.Count(x => x.Score >= pass);
                int goodCnt = _students.Count(x => x.Score >= good);
                _lblSummary.Text = string.Format("人数 {0}   平均 {1:0.0}   最高 {2:0.#}   最低 {3:0.#}   及格率 {4:0.0}%   优秀率 {5:0.0}%{6}",
                    _students.Count, avg, _students.Max(x => x.Score), _students.Min(x => x.Score),
                    100.0 * passCnt / _students.Count, 100.0 * goodCnt / _students.Count,
                    bad > 0 ? "   （跳过无效行 " + bad + "）" : "");
            }
            else
                _lblSummary.Text = "未解析到有效数据（每行：姓名<Tab>分数）";
            _chart.Invalidate();
        }

        void Chart_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            if (_students.Count == 0) return;
            double pass = (double)_numPass.Value, good = (double)_numGood.Value;
            var bins = new[] { "0-59", "60-69", "70-79", "80-89", "90-100" };
            var cnt = new int[5];
            foreach (var s in _students)
            {
                if (s.Score < 60) cnt[0]++;
                else if (s.Score < 70) cnt[1]++;
                else if (s.Score < 80) cnt[2]++;
                else if (s.Score < 90) cnt[3]++;
                else cnt[4]++;
            }
            int max = Math.Max(1, cnt.Max());
            int w = _chart.ClientSize.Width, h = _chart.ClientSize.Height;
            int padL = 30, padB = 28, padT = 10;
            int areaW = w - padL - 10, areaH = h - padB - padT;
            var colors = new[] { Color.Firebrick, Color.Orange, Color.Goldenrod, Color.MediumSeaGreen, Color.SeaGreen };
            int bw = Math.Max(20, areaW / 5 - 18);
            for (int i = 0; i < 5; i++)
            {
                int x = padL + (int)((i + 0.5) * areaW / 5.0) - bw / 2;
                int bh = (int)(1.0 * cnt[i] / max * (areaH - 20));
                int y = h - padB - bh;
                using (var b = new SolidBrush(colors[i]))
                    g.FillRectangle(b, x, y, bw, Math.Max(2, bh));
                g.DrawRectangle(Pens.Gray, x, y, bw, Math.Max(2, bh));
                using (var f = new Font("Microsoft YaHei UI", 8.5F))
                {
                    var fmt = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString(cnt[i].ToString(), f, Brushes.DimGray, x + bw / 2f, y - 16, fmt);
                    g.DrawString(bins[i], f, Brushes.DimGray, x + bw / 2f, h - padB + 4, fmt);
                }
            }
            g.DrawString("分数段人数分布", new Font("Microsoft YaHei UI", 9F, FontStyle.Bold), Brushes.Gray, 8, 4);
        }

        void ExportCsv()
        {
            if (_students.Count == 0) { MessageBox.Show("请先统计数据。", "提示"); return; }
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "成绩统计.csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("排名,姓名,分数,等级");
                    double pass = (double)_numPass.Value, good = (double)_numGood.Value;
                    var sorted = _students.OrderByDescending(x => x.Score).ToList();
                    for (int i = 0; i < sorted.Count; i++)
                    {
                        string grade = sorted[i].Score >= good ? "优秀" : sorted[i].Score >= pass ? "及格" : "不及格";
                        sb.AppendLine((i + 1) + "," + Csv(sorted[i].Name) + "," + sorted[i].Score + "," + grade);
                    }
                    double avg = _students.Average(x => x.Score);
                    sb.AppendLine(",,,");
                    sb.AppendLine("统计,平均," + avg.ToString("0.00") + ",");
                    sb.AppendLine("统计,及格率," + (100.0 * _students.Count(x => x.Score >= pass) / _students.Count).ToString("0.0") + "%,");
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出：" + dlg.FileName, "完成");
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
            }
        }

        static string Csv(string s) { if (s == null) return ""; return s.Contains(",") || s.Contains("\"") || s.Contains("\n") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
    }
}
