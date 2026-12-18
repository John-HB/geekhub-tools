using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace UtilityBillLedger
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class BillRecord
    {
        public string Month;   // yyyy-MM
        public double Elec;    // 电表读数
        public double Water;   // 水表读数
        public double Gas;     // 燃气读数
    }

    public class ChartPanel : Panel
    {
        public ChartPanel() { DoubleBuffered = true; }
    }

    public class MainForm : Form
    {
        private readonly List<BillRecord> _records = new List<BillRecord>();
        private double _priceElec = 0.58, _priceWater = 3.50, _priceGas = 3.00;

        private TextBox txtMonth, txtElec, txtWater, txtGas;
        private TextBox txtPriceElec, txtPriceWater, txtPriceGas;
        private DataGridView dgv;
        private ChartPanel pnlChart;
        private Label lblErr;

        private static string DataDir
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeekHubTools", "水电抄表台账");
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                return p;
            }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "水电抄表台账";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(860, 640);
            StartPosition = FormStartPosition.CenterScreen;

            // 单价设置
            var grpPrice = new GroupBox();
            grpPrice.Text = "单价设置";
            grpPrice.SetBounds(12, 10, 836, 64);
            grpPrice.Parent = this;
            txtPriceElec = PriceField(grpPrice, "电价(元/度)：", 14);
            txtPriceWater = PriceField(grpPrice, "水价(元/吨)：", 300);
            txtPriceGas = PriceField(grpPrice, "燃气价(元/m³)：", 580);
            var btnSavePrice = new Button();
            btnSavePrice.Text = "保存单价";
            btnSavePrice.SetBounds(740, 22, 84, 28);
            btnSavePrice.Parent = grpPrice;
            btnSavePrice.Click += (s, e) => SavePrices();

            // 新增记录
            var grpAdd = new GroupBox();
            grpAdd.Text = "新增抄表记录";
            grpAdd.SetBounds(12, 80, 836, 64);
            grpAdd.Parent = this;
            txtMonth = RecordField(grpAdd, "月份：", 14, "yyyy-MM");
            txtElec = RecordField(grpAdd, "电表读数：", 250, "如 3152.6");
            txtWater = RecordField(grpAdd, "水表读数：", 460, "如 128.3");
            txtGas = RecordField(grpAdd, "燃气读数：", 640, "如 46.8");
            var btnAdd = new Button();
            btnAdd.Text = "保存记录";
            btnAdd.SetBounds(740, 22, 84, 28);
            btnAdd.Parent = grpAdd;
            btnAdd.Click += OnAddRecord;

            var btnDel = new Button();
            btnDel.Text = "删除选中记录";
            btnDel.SetBounds(12, 148, 110, 28);
            btnDel.Parent = this;
            btnDel.Click += OnDelRecord;

            var btnExport = new Button();
            btnExport.Text = "导出 CSV";
            btnExport.SetBounds(132, 148, 100, 28);
            btnExport.Parent = this;
            btnExport.Click += OnExport;

            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(244, 152, 600, 24);
            lblErr.Parent = this;

            // 台账列表
            dgv = new DataGridView();
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.GridColor = Color.FromArgb(225, 225, 225);
            dgv.SetBounds(12, 180, 836, 190);
            dgv.Parent = this;
            AddCol(dgv, "月份", 60);
            AddCol(dgv, "电用量(度)", 70);
            AddCol(dgv, "电费(元)", 65);
            AddCol(dgv, "水用量(吨)", 70);
            AddCol(dgv, "水费(元)", 65);
            AddCol(dgv, "燃气用量(m³)", 80);
            AddCol(dgv, "燃气费(元)", 75);
            AddCol(dgv, "合计(元)", 70);

            // 柱状图
            pnlChart = new ChartPanel();
            pnlChart.SetBounds(12, 378, 836, 200);
            pnlChart.BorderStyle = BorderStyle.FixedSingle;
            pnlChart.BackColor = Color.White;
            pnlChart.Parent = this;
            pnlChart.Paint += OnChartPaint;

            var lblNote = new Label();
            lblNote.SetBounds(12, 586, 836, 44);
            lblNote.ForeColor = Color.DimGray;
            lblNote.Text = "用量 = 本期读数 - 上期读数（首期无上期读数按 0 计）。数据保存在 %LOCALAPPDATA%\\GeekHubTools\\水电抄表台账\\，导出 CSV 带表头可直接用 Excel 打开。";
            lblNote.Parent = this;

            Load += (s, e) => { LoadData(); RefreshAll(); };
        }

        private TextBox PriceField(Control parent, string label, int x)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, 26, 100, 24);
            lbl.Parent = parent;
            var tb = new TextBox();
            tb.SetBounds(x + 100, 22, 100, 26);
            tb.Parent = parent;
            return tb;
        }

        private TextBox RecordField(Control parent, string label, int x, string tip)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, 26, 84, 24);
            lbl.Parent = parent;
            var tb = new TextBox();
            tb.SetBounds(x + 84, 22, 110, 26);
            tb.Parent = parent;
            return tb;
        }

        private static void AddCol(DataGridView dgv, string header, int weight)
        {
            var c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.ReadOnly = true;
            c.FillWeight = weight;
            dgv.Columns.Add(c);
        }

        // ---------- 持久化 ----------
        private void LoadData()
        {
            _records.Clear();
            try
            {
                string rf = Path.Combine(DataDir, "records.tsv");
                if (File.Exists(rf))
                {
                    foreach (string line in File.ReadAllLines(rf, Encoding.UTF8))
                    {
                        string[] p = line.Split('\t');
                        if (p.Length < 4) continue;
                        double e2, w, g;
                        if (!double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out e2)) continue;
                        if (!double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out w)) continue;
                        if (!double.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out g)) continue;
                        _records.Add(new BillRecord { Month = p[0], Elec = e2, Water = w, Gas = g });
                    }
                }
                string pf = Path.Combine(DataDir, "prices.tsv");
                if (File.Exists(pf))
                {
                    string[] pp = File.ReadAllText(pf, Encoding.UTF8).Split('\t');
                    double v;
                    if (pp.Length > 0 && double.TryParse(pp[0], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0) _priceElec = v;
                    if (pp.Length > 1 && double.TryParse(pp[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0) _priceWater = v;
                    if (pp.Length > 2 && double.TryParse(pp[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0) _priceGas = v;
                }
            }
            catch { }
            txtPriceElec.Text = _priceElec.ToString("0.####");
            txtPriceWater.Text = _priceWater.ToString("0.####");
            txtPriceGas.Text = _priceGas.ToString("0.####");
        }

        private void SaveRecords()
        {
            var sb = new StringBuilder();
            foreach (BillRecord r in _records)
            {
                sb.Append(r.Month).Append('\t')
                  .Append(r.Elec.ToString("0.####", CultureInfo.InvariantCulture)).Append('\t')
                  .Append(r.Water.ToString("0.####", CultureInfo.InvariantCulture)).Append('\t')
                  .Append(r.Gas.ToString("0.####", CultureInfo.InvariantCulture)).Append('\n');
            }
            File.WriteAllText(Path.Combine(DataDir, "records.tsv"), sb.ToString(), Encoding.UTF8);
        }

        private void SavePrices()
        {
            double pe, pw, pg;
            if (!TryNum(txtPriceElec.Text, out pe) || pe < 0 || !TryNum(txtPriceWater.Text, out pw) || pw < 0
                || !TryNum(txtPriceGas.Text, out pg) || pg < 0)
            {
                lblErr.Text = "单价必须为不小于 0 的数字";
                return;
            }
            lblErr.Text = "";
            _priceElec = pe; _priceWater = pw; _priceGas = pg;
            File.WriteAllText(Path.Combine(DataDir, "prices.tsv"),
                pe.ToString("0.####", CultureInfo.InvariantCulture) + "\t" +
                pw.ToString("0.####", CultureInfo.InvariantCulture) + "\t" +
                pg.ToString("0.####", CultureInfo.InvariantCulture), Encoding.UTF8);
            RefreshAll();
        }

        private static bool TryNum(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim(), NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out v);
        }

        // ---------- 操作 ----------
        private void OnAddRecord(object sender, EventArgs e)
        {
            DateTime m;
            if (!DateTime.TryParseExact(txtMonth.Text.Trim(), "yyyy-MM", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out m))
            {
                lblErr.Text = "月份格式应为 yyyy-MM，例如 2025-07";
                return;
            }
            double e2, w, g;
            if (!TryNum(txtElec.Text, out e2) || e2 < 0) { lblErr.Text = "电表读数必须为不小于 0 的数字"; return; }
            if (!TryNum(txtWater.Text, out w) || w < 0) { lblErr.Text = "水表读数必须为不小于 0 的数字"; return; }
            if (!TryNum(txtGas.Text, out g) || g < 0) { lblErr.Text = "燃气读数必须为不小于 0 的数字"; return; }
            lblErr.Text = "";

            string month = m.ToString("yyyy-MM");
            int existIdx = -1;
            for (int i = 0; i < _records.Count; i++)
                if (_records[i].Month == month) { existIdx = i; break; }
            if (existIdx >= 0)
            {
                DialogResult dr = MessageBox.Show("月份 " + month + " 已有记录，确定覆盖原记录吗？",
                    "确认覆盖", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (dr != DialogResult.Yes) return;
                _records[existIdx] = new BillRecord { Month = month, Elec = e2, Water = w, Gas = g };
            }
            else
            {
                _records.Add(new BillRecord { Month = month, Elec = e2, Water = w, Gas = g });
            }
            _records.Sort((a, b) => string.CompareOrdinal(a.Month, b.Month));
            SaveRecords();
            txtMonth.Text = "";
            txtElec.Text = "";
            txtWater.Text = "";
            txtGas.Text = "";
            RefreshAll();
        }

        private void OnDelRecord(object sender, EventArgs e)
        {
            if (dgv.SelectedRows.Count == 0)
            {
                lblErr.Text = "请先在台账列表中选中要删除的记录";
                return;
            }
            string month = dgv.SelectedRows[0].Cells[0].Value as string;
            DialogResult dr = MessageBox.Show("确定删除 " + month + " 的记录吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (dr != DialogResult.Yes) return;
            lblErr.Text = "";
            for (int i = 0; i < _records.Count; i++)
            {
                if (_records[i].Month == month) { _records.RemoveAt(i); break; }
            }
            SaveRecords();
            RefreshAll();
        }

        // ---------- 刷新 ----------
        private void RefreshAll()
        {
            dgv.Rows.Clear();
            for (int i = 0; i < _records.Count; i++)
            {
                BillRecord r = _records[i];
                double ue = i == 0 ? 0 : r.Elec - _records[i - 1].Elec;
                double uw = i == 0 ? 0 : r.Water - _records[i - 1].Water;
                double ug = i == 0 ? 0 : r.Gas - _records[i - 1].Gas;
                double ce = ue * _priceElec, cw = uw * _priceWater, cg = ug * _priceGas;
                string ueStr = i == 0 ? "—" : ue.ToString("0.##");
                string uwStr = i == 0 ? "—" : uw.ToString("0.##");
                string ugStr = i == 0 ? "—" : ug.ToString("0.##");
                string ceStr = i == 0 ? "—" : ce.ToString("N2");
                string cwStr = i == 0 ? "—" : cw.ToString("N2");
                string cgStr = i == 0 ? "—" : cg.ToString("N2");
                string totalStr = i == 0 ? "—" : (ce + cw + cg).ToString("N2");
                dgv.Rows.Add(r.Month, ueStr, ceStr, uwStr, cwStr, ugStr, cgStr, totalStr);
            }
            pnlChart.Invalidate();
        }

        private void OnChartPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            int w = pnlChart.ClientSize.Width, h = pnlChart.ClientSize.Height;
            g.DrawString("月度费用柱状图（电 / 水 / 燃气）", Font, Brushes.DimGray, 8, 4);

            // 图例
            Color[] colors = { Color.FromArgb(230, 140, 50), Color.FromArgb(60, 130, 210), Color.FromArgb(80, 170, 90) };
            string[] names = { "电费", "水费", "燃气费" };
            int lx = 280;
            for (int i = 0; i < 3; i++)
            {
                using (var b = new SolidBrush(colors[i]))
                {
                    g.FillRectangle(b, lx, 8, 12, 12);
                }
                g.DrawString(names[i], Font, Brushes.Black, lx + 16, 6);
                lx += 90;
            }

            if (_records.Count == 0)
            {
                g.DrawString("暂无数据：请先添加抄表记录", Font, Brushes.Gray, w / 2 - 80, h / 2);
                return;
            }

            var amounts = new List<double[]>(); // [电,水,燃气]
            double max = 0;
            for (int i = 0; i < _records.Count; i++)
            {
                double ae = i == 0 ? 0 : (_records[i].Elec - _records[i - 1].Elec) * _priceElec;
                double aw = i == 0 ? 0 : (_records[i].Water - _records[i - 1].Water) * _priceWater;
                double ag = i == 0 ? 0 : (_records[i].Gas - _records[i - 1].Gas) * _priceGas;
                amounts.Add(new[] { Math.Max(0, ae), Math.Max(0, aw), Math.Max(0, ag) });
                if (ae > max) max = ae;
                if (aw > max) max = aw;
                if (ag > max) max = ag;
            }

            int left = 44, top = 30, bottom = 26;
            int plotW = w - left - 12, plotH = h - top - bottom;
            if (max <= 0 || plotW <= 0 || plotH <= 0)
            {
                g.DrawString("本期暂无费用（首期按 0 计）", Font, Brushes.Gray, w / 2 - 80, h / 2);
                return;
            }

            // 网格线
            using (var pen = new Pen(Color.FromArgb(235, 235, 235)))
            {
                for (int i = 0; i <= 4; i++)
                {
                    int y = top + plotH * i / 4;
                    g.DrawLine(pen, left, y, left + plotW, y);
                }
            }

            int n = _records.Count;
            float bandW = (float)plotW / n;
            float barW = Math.Min(26f, bandW / 4.6f);
            for (int i = 0; i < n; i++)
            {
                float bandX = left + bandW * i;
                for (int k = 0; k < 3; k++)
                {
                    double v = amounts[i][k];
                    float bh = (float)(v / max * plotH);
                    float bx = bandX + bandW / 2 - barW * 1.7f + k * barW * 1.15f;
                    float by = top + plotH - bh;
                    using (var b = new SolidBrush(colors[k]))
                    {
                        g.FillRectangle(b, bx, by, barW, bh);
                    }
                    if (v > 0 && bh > 12)
                        g.DrawString(v.ToString("0"), new Font("Microsoft YaHei UI", 7F), Brushes.DimGray, bx - 4, by - 13);
                }
                // 月份标签（太密时隔行显示）
                if (bandW >= 30 || i % 2 == 0)
                    g.DrawString(_records[i].Month, new Font("Microsoft YaHei UI", 7.5F), Brushes.Black,
                        bandX + bandW / 2 - 22, top + plotH + 4);
            }
        }

        private void OnExport(object sender, EventArgs e)
        {
            if (_records.Count == 0)
            {
                MessageBox.Show("暂无记录可导出", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "导出台账 CSV";
                dlg.Filter = "CSV 文件 (*.csv)|*.csv";
                dlg.FileName = "水电台账_" + DateTime.Now.ToString("yyyyMMdd") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.Append("月份,电表读数,水表读数,燃气读数,电用量(度),电费(元),水用量(吨),水费(元),燃气用量(m3),燃气费(元),合计(元)\r\n");
                    for (int i = 0; i < _records.Count; i++)
                    {
                        BillRecord r = _records[i];
                        double ue = i == 0 ? 0 : r.Elec - _records[i - 1].Elec;
                        double uw = i == 0 ? 0 : r.Water - _records[i - 1].Water;
                        double ug = i == 0 ? 0 : r.Gas - _records[i - 1].Gas;
                        double ce = ue * _priceElec, cw = uw * _priceWater, cg = ug * _priceGas;
                        sb.Append(r.Month).Append(',')
                          .Append(r.Elec.ToString("0.##")).Append(',')
                          .Append(r.Water.ToString("0.##")).Append(',')
                          .Append(r.Gas.ToString("0.##")).Append(',')
                          .Append((i == 0 ? "—" : ue.ToString("0.##"))).Append(',')
                          .Append((i == 0 ? "—" : ce.ToString("N2"))).Append(',')
                          .Append((i == 0 ? "—" : uw.ToString("0.##"))).Append(',')
                          .Append((i == 0 ? "—" : cw.ToString("N2"))).Append(',')
                          .Append((i == 0 ? "—" : ug.ToString("0.##"))).Append(',')
                          .Append((i == 0 ? "—" : cg.ToString("N2"))).Append(',')
                          .Append((i == 0 ? "—" : (ce + cw + cg).ToString("N2"))).Append("\r\n");
                    }
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("已导出到：" + dlg.FileName, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
