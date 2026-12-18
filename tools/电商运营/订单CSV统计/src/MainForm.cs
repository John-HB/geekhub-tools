using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    List<string[]> rows = new List<string[]>();
    List<string> headers = new List<string>();

    ComboBox cboTime, cboProduct, cboAmount, cboQty;
    CheckBox chkFilter;
    DateTimePicker dtpFrom, dtpTo;
    Label lblSum, lblStatus;
    ListView lvDaily, lvTop;
    Panel pnlChart;

    // 统计结果缓存（导出用）
    double totalAmount; int totalOrders; List<string[]> dailyRows, topRows;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "订单CSV统计";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(1000, 680);
        MinimumSize = new Size(880, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    static ComboBox Cbo(int x, int y, int w, Control p)
    {
        var c = new ComboBox { Location = new Point(x, y), Width = w, DropDownStyle = ComboBoxStyle.DropDownList };
        p.Controls.Add(c);
        return c;
    }

    void BuildUI()
    {
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 92 };
        var btnOpen = new Button { Text = "打开订单 CSV", Location = new Point(10, 8), Width = 120 };
        btnOpen.Click += (s, e) => OpenCsv();
        pnlTop.Controls.Add(btnOpen);
        new Label { Text = "订单时间列：", Location = new Point(145, 12), AutoSize = true, Parent = pnlTop };
        cboTime = Cbo(225, 8, 150, pnlTop);
        new Label { Text = "商品名列：", Location = new Point(145, 42), AutoSize = true, Parent = pnlTop };
        cboProduct = Cbo(225, 38, 150, pnlTop);
        new Label { Text = "金额列：", Location = new Point(390, 12), AutoSize = true, Parent = pnlTop };
        cboAmount = Cbo(450, 8, 150, pnlTop);
        new Label { Text = "数量列：", Location = new Point(390, 42), AutoSize = true, Parent = pnlTop };
        cboQty = Cbo(450, 38, 150, pnlTop);

        chkFilter = new CheckBox { Text = "时间筛选", Location = new Point(620, 10), AutoSize = true, Parent = pnlTop };
        dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(700, 8), Width = 100, Value = DateTime.Today.AddDays(-30), Parent = pnlTop };
        dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(810, 8), Width = 100, Value = DateTime.Today, Parent = pnlTop };

        var btnCalc = new Button { Text = "统 计", Location = new Point(620, 36), Width = 80 };
        btnCalc.Click += (s, e) => Calc();
        pnlTop.Controls.Add(btnCalc);
        var btnExport = new Button { Text = "导出汇总 CSV", Location = new Point(710, 36), Width = 110 };
        btnExport.Click += (s, e) => ExportSummary();
        pnlTop.Controls.Add(btnExport);
        lblSum = new Label { Location = new Point(830, 40), Size = new Size(160, 40), AutoSize = false, ForeColor = Color.Firebrick };
        pnlTop.Controls.Add(lblSum);
        Controls.Add(pnlTop);

        lvDaily = new ListView
        {
            Location = new Point(10, 100),
            Size = new Size(430, 280),
            View = View.Details, FullRowSelect = true, GridLines = true
        };
        lvDaily.Columns.Add("日期", 130);
        lvDaily.Columns.Add("单数", 90, HorizontalAlignment.Right);
        lvDaily.Columns.Add("金额", 140, HorizontalAlignment.Right);
        Controls.Add(lvDaily);

        pnlChart = new Panel { Location = new Point(10, 388), Size = new Size(430, 250), BorderStyle = BorderStyle.FixedSingle };
        pnlChart.Paint += (s, e) => DrawDailyChart(e.Graphics, pnlChart.ClientSize.Width, pnlChart.ClientSize.Height);
        Controls.Add(pnlChart);

        lvTop = new ListView
        {
            Location = new Point(450, 100),
            Size = new Size(530, 440),
            View = View.Details, FullRowSelect = true, GridLines = true
        };
        lvTop.Columns.Add("商品名", 240);
        lvTop.Columns.Add("单数", 70, HorizontalAlignment.Right);
        lvTop.Columns.Add("数量", 70, HorizontalAlignment.Right);
        lvTop.Columns.Add("金额", 110, HorizontalAlignment.Right);
        Controls.Add(lvTop);

        lblStatus = new Label { Location = new Point(450, 546), Size = new Size(530, 60), AutoSize = false };
        Controls.Add(lblStatus);
    }

    // ---------- 打开与列猜测 ----------
    void OpenCsv()
    {
        using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var parsed = Util.ParseCsv(Util.ReadTextSmart(dlg.FileName));
                if (parsed.Count < 2) { MessageBox.Show("文件不足两行（缺少表头或数据行）。", "提示"); return; }
                rows = parsed;
                headers = new List<string>();
                for (int i = 0; i < parsed[0].Length; i++)
                {
                    string h = parsed[0][i].Trim();
                    if (h.Length == 0) h = "列" + (i + 1);
                    headers.Add(h);
                }

                cboTime.Items.Clear(); cboProduct.Items.Clear(); cboAmount.Items.Clear(); cboQty.Items.Clear();
                cboTime.Items.Add("(不使用)"); cboProduct.Items.Add("(不使用)"); cboAmount.Items.Add("(不使用)"); cboQty.Items.Add("(不使用)");
                foreach (var h in headers) { cboTime.Items.Add(h); cboProduct.Items.Add(h); cboAmount.Items.Add(h); cboQty.Items.Add(h); }

                cboTime.SelectedIndex = Guess(new[] { "时间", "日期", "date", "time", "下单", "创建" });
                cboProduct.SelectedIndex = Guess(new[] { "商品", "品名", "货品", "标题", "product", "title", "item" });
                cboAmount.SelectedIndex = Guess(new[] { "金额", "实付", "付款", "实收", "总价", "amount", "price", "total", "pay" });
                cboQty.SelectedIndex = Guess(new[] { "数量", "件数", "qty", "quantity", "count" });

                lblStatus.Text = "已加载：" + dlg.FileName + "，数据行 " + (rows.Count - 1) + " 条。可修改列映射后点「统计」。";
            }
            catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
        }
    }

    int Guess(string[] keys)
    {
        for (int i = 0; i < headers.Count; i++)
        {
            string h = headers[i].ToLowerInvariant();
            foreach (var k in keys)
                if (h.Contains(k)) return i + 1; // +1 因为第 0 项是 (不使用)
        }
        return 0;
    }

    // ---------- 统计 ----------
    void Calc()
    {
        try
        {
            if (rows.Count < 2) { MessageBox.Show("请先打开订单 CSV。", "提示"); return; }
            int iTime = cboTime.SelectedIndex - 1;
            int iProd = cboProduct.SelectedIndex - 1;
            int iAmt = cboAmount.SelectedIndex - 1;
            int iQty = cboQty.SelectedIndex - 1;
            if (iAmt < 0) { MessageBox.Show("请选择金额列。", "提示"); return; }

            bool filter = chkFilter.Checked;
            DateTime from = dtpFrom.Value.Date, to = dtpTo.Value.Date.AddDays(1).AddSeconds(-1);

            totalAmount = 0; totalOrders = 0;
            int skipAmt = 0, skipTime = 0;
            var daily2 = new SortedDictionary<string, long>();
            var dailyAmt = new SortedDictionary<string, double>();
            var prod = new Dictionary<string, long>();     // 商品 → 单数
            var prodAmt = new Dictionary<string, double>();
            var prodQty = new Dictionary<string, double>();

            for (int r = 1; r < rows.Count; r++)
            {
                var cells = rows[r];
                string Get(int i) { return (i >= 0 && i < cells.Length) ? cells[i] : ""; }

                double amt; bool amtOk = Util.TryD(Get(iAmt), out amt);
                if (!amtOk) { skipAmt++; continue; }

                DateTime dt = DateTime.MinValue;
                bool timeOk = iTime >= 0 && Util.TryDate(Get(iTime), out dt);
                if (filter)
                {
                    if (!timeOk) { skipTime++; continue; }
                    if (dt < from || dt > to) continue;
                }

                double qty = 1;
                if (iQty >= 0) { double q; if (Util.TryD(Get(iQty), out q) && q > 0) qty = q; }

                totalAmount += amt;
                totalOrders++;

                if (timeOk)
                {
                    string day = dt.ToString("yyyy-MM-dd");
                    daily2[day] = (daily2.ContainsKey(day) ? daily2[day] : 0) + 1;
                    dailyAmt[day] = (dailyAmt.ContainsKey(day) ? dailyAmt[day] : 0) + amt;
                }

                string pname = iProd >= 0 ? Get(iProd).Trim() : "(未指定商品列)";
                if (pname.Length == 0) pname = "(空)";
                prod[pname] = (prod.ContainsKey(pname) ? prod[pname] : 0) + 1;
                prodAmt[pname] = (prodAmt.ContainsKey(pname) ? prodAmt[pname] : 0) + amt;
                prodQty[pname] = (prodQty.ContainsKey(pname) ? prodQty[pname] : 0) + qty;
            }

            // 按日表
            lvDaily.Items.Clear();
            dailyRows = new List<string[]>();
            foreach (var kv in daily2)
            {
                double amt = dailyAmt.ContainsKey(kv.Key) ? dailyAmt[kv.Key] : 0;
                var it = new ListViewItem(kv.Key);
                it.SubItems.Add(kv.Value.ToString());
                it.SubItems.Add(amt.ToString("N2"));
                lvDaily.Items.Add(it);
                dailyRows.Add(new[] { kv.Key, kv.Value.ToString(), amt.ToString("N2") });
            }

            // TOP10 按金额
            lvTop.Items.Clear();
            topRows = new List<string[]>();
            foreach (var kv in prodAmt.OrderByDescending(x => x.Value).Take(10))
            {
                var it = new ListViewItem(kv.Key);
                it.SubItems.Add(prod[kv.Key].ToString());
                it.SubItems.Add((prodQty.ContainsKey(kv.Key) ? prodQty[kv.Key] : 0).ToString("0.##"));
                it.SubItems.Add(kv.Value.ToString("N2"));
                lvTop.Items.Add(it);
                topRows.Add(new[] { kv.Key, prod[kv.Key].ToString(), (prodQty.ContainsKey(kv.Key) ? prodQty[kv.Key] : 0).ToString("0.##"), kv.Value.ToString("N2") });
            }

            double avg = totalOrders > 0 ? totalAmount / totalOrders : 0;
            lblSum.Text = "总金额：" + totalAmount.ToString("N2") + "\r\n平均客单价：" + avg.ToString("N2");

            string extra = "";
            if (skipAmt > 0) extra += " 金额无效跳过 " + skipAmt + " 行;";
            if (skipTime > 0) extra += " 无时间跳过 " + skipTime + " 行;";
            lblStatus.Text = "统计完成：总订单 " + totalOrders + " 单，总金额 " + totalAmount.ToString("N2") + " 元。" + extra;
            pnlChart.Invalidate();
        }
        catch (Exception ex) { MessageBox.Show("统计失败：" + ex.Message, "错误"); }
    }

    // ---------- 按日柱状图 ----------
    void DrawDailyChart(Graphics g, int w, int h)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        if (dailyRows == null || dailyRows.Count == 0)
        {
            g.DrawString("统计后在此显示按日金额柱状图", Font, Brushes.Gray, 20, h / 2 - 10);
            return;
        }
        int mLeft = 46, mRight = 8, mTop = 10, mBottom = 24;
        double maxV = 0;
        foreach (var r in dailyRows) { double v = double.Parse(r[2]); if (v > maxV) maxV = v; }
        if (maxV <= 0) maxV = 1;
        int n = dailyRows.Count;
        float areaW = w - mLeft - mRight, areaH = h - mTop - mBottom;
        float barW = Math.Max(2f, areaW / n - 3f);

        // Y 轴 4 条刻度线
        using (var fAxis = new Font("Microsoft YaHei UI", 7F))
        {
            for (int i = 0; i <= 4; i++)
            {
                float y = mTop + areaH * i / 4f;
                g.DrawLine(Pens.LightGray, mLeft, y, w - mRight, y);
                string label = (maxV * (4 - i) / 4).ToString("0.#");
                g.DrawString(label, fAxis, Brushes.Gray, 2, y - 6);
            }
            int labelStep = Math.Max(1, (int)Math.Ceiling(n / 10.0));
            for (int i = 0; i < n; i++)
            {
                float x = mLeft + (areaW / n) * i + (areaW / n - barW) / 2f;
                float bh = (float)(areaH * double.Parse(dailyRows[i][2]) / maxV);
                using (var br = new SolidBrush(Color.FromArgb(79, 129, 189)))
                    g.FillRectangle(br, x, mTop + areaH - bh, barW, bh);
                if (i % labelStep == 0)
                    g.DrawString(dailyRows[i][0].Substring(5), fAxis, Brushes.Gray, x - 8, mTop + areaH + 2);
            }
        }
    }

    // ---------- 导出 ----------
    void ExportSummary()
    {
        if (dailyRows == null) { MessageBox.Show("请先统计。", "提示"); return; }
        using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "订单汇总_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var sb = new StringBuilder();
                double avg = totalOrders > 0 ? totalAmount / totalOrders : 0;
                sb.AppendLine(Util.Esc("== 汇总 =="));
                sb.AppendLine(Util.Row("总订单数", totalOrders.ToString()));
                sb.AppendLine(Util.Row("总金额", totalAmount.ToString("N2")));
                sb.AppendLine(Util.Row("平均客单价", avg.ToString("N2")));
                sb.AppendLine();
                sb.AppendLine(Util.Esc("== 按日统计 =="));
                sb.AppendLine(Util.Row("日期", "单数", "金额"));
                foreach (var r in dailyRows) sb.AppendLine(Util.Row(r[0], r[1], r[2]));
                sb.AppendLine();
                sb.AppendLine(Util.Esc("== 商品 TOP10（按金额） =="));
                sb.AppendLine(Util.Row("商品名", "单数", "数量", "金额"));
                foreach (var r in topRows) sb.AppendLine(Util.Row(r[0], r[1], r[2], r[3]));
                System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
