using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox txtData;
    ComboBox cboType, cboScheme;
    CheckBox chkTitle, chkValue, chkLegend, chkSort;
    TextBox txtTitle;
    Panel pnlChart;
    Label lblStatus;

    List<KeyValuePair<string, double>> data = new List<KeyValuePair<string, double>>();
    // 显示用列表（排序 / 饼图合并后的结果）
    List<KeyValuePair<string, double>> view = new List<KeyValuePair<string, double>>();
    string pieOtherLabel = null; double pieOtherValue = 0;

    // 三套配色预设，各 12 色
    static readonly Color[][] Schemes =
    {
        new[] { Color.FromArgb(68,114,196), Color.FromArgb(237,125,49), Color.FromArgb(165,165,165), Color.FromArgb(255,192,0),
                Color.FromArgb(91,155,213), Color.FromArgb(112,173,71), Color.FromArgb(38,68,120), Color.FromArgb(158,72,14),
                Color.FromArgb(99,99,99), Color.FromArgb(153,115,0), Color.FromArgb(37,94,145), Color.FromArgb(67,104,43) },
        new[] { Color.FromArgb(89,89,89), Color.FromArgb(175,160,94), Color.FromArgb(140,140,140), Color.FromArgb(201,178,124),
                Color.FromArgb(117,113,113), Color.FromArgb(224,210,160), Color.FromArgb(191,191,191), Color.FromArgb(150,140,90),
                Color.FromArgb(108,108,108), Color.FromArgb(212,196,145), Color.FromArgb(84,84,84), Color.FromArgb(129,120,80) },
        new[] { Color.FromArgb(174,198,207), Color.FromArgb(255,179,71), Color.FromArgb(181,234,215), Color.FromArgb(255,154,162),
                Color.FromArgb(199,206,234), Color.FromArgb(255,229,180), Color.FromArgb(226,240,203), Color.FromArgb(244,199,195),
                Color.FromArgb(180,225,214), Color.FromArgb(215,189,226), Color.FromArgb(200,230,201), Color.FromArgb(247,220,192) }
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "简易图表绘制";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(960, 660);
        MinimumSize = new Size(840, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    void BuildUI()
    {
        var pnlLeft = new Panel { Dock = DockStyle.Left, Width = 360, Padding = new Padding(10) };

        pnlLeft.Controls.Add(new Label { Text = "数据（每行：标签TAB数值，逗号分隔也可）：", Location = new Point(10, 8), AutoSize = true, Parent = pnlLeft });
        txtData = new TextBox { Location = new Point(10, 30), Size = new Size(330, 240), Multiline = true, ScrollBars = ScrollBars.Vertical };
        txtData.Text = "一月\t120\r\n二月\t90\r\n三月\t150\r\n四月\t80";
        pnlLeft.Controls.Add(txtData);

        var btnDraw = new Button { Text = "绘 制", Location = new Point(10, 280), Width = 90 };
        btnDraw.Click += (s, e) => Draw();
        pnlLeft.Controls.Add(btnDraw);

        var btnCsv = new Button { Text = "从 CSV 导入", Location = new Point(110, 280), Width = 110 };
        btnCsv.Click += (s, e) => LoadCsv();
        pnlLeft.Controls.Add(btnCsv);

        pnlLeft.Controls.Add(new Label { Text = "图表类型：", Location = new Point(10, 322), AutoSize = true, Parent = pnlLeft });
        cboType = new ComboBox { Location = new Point(90, 318), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
        cboType.Items.AddRange(new object[] { "柱状图", "折线图", "饼图" });
        cboType.SelectedIndex = 0;
        pnlLeft.Controls.Add(cboType);

        pnlLeft.Controls.Add(new Label { Text = "配色：", Location = new Point(210, 322), AutoSize = true, Parent = pnlLeft });
        cboScheme = new ComboBox { Location = new Point(260, 318), Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
        cboScheme.Items.AddRange(new object[] { "经典蓝橙", "商务灰金", "柔和粉彩" });
        cboScheme.SelectedIndex = 0;
        pnlLeft.Controls.Add(cboScheme);

        pnlLeft.Controls.Add(new Label { Text = "图表标题：", Location = new Point(10, 356), AutoSize = true, Parent = pnlLeft });
        txtTitle = new TextBox { Location = new Point(90, 352), Width = 200 };
        pnlLeft.Controls.Add(txtTitle);

        chkTitle = new CheckBox { Text = "显示标题", Location = new Point(10, 384), AutoSize = true, Checked = true, Parent = pnlLeft };
        chkValue = new CheckBox { Text = "数值标签", Location = new Point(100, 384), AutoSize = true, Checked = true, Parent = pnlLeft };
        chkLegend = new CheckBox { Text = "图例(饼图)", Location = new Point(190, 384), AutoSize = true, Checked = true, Parent = pnlLeft };
        chkSort = new CheckBox { Text = "数值降序", Location = new Point(10, 410), AutoSize = true, Parent = pnlLeft };

        lblStatus = new Label { Location = new Point(10, 440), Size = new Size(330, 60), AutoSize = false };
        pnlLeft.Controls.Add(lblStatus);
        Controls.Add(pnlLeft);

        var pnlRight = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        pnlChart = new Panel { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
        pnlChart.Paint += (s, e) => DrawChart(e.Graphics, pnlChart.ClientSize.Width, pnlChart.ClientSize.Height);
        pnlRight.Controls.Add(pnlChart);

        var btnPng = new Button { Text = "导出 PNG", Dock = DockStyle.Bottom, Height = 34 };
        btnPng.Click += (s, e) => ExportPng();
        pnlRight.Controls.Add(btnPng);
        Controls.Add(pnlRight);
        pnlRight.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }

    // ---------- 数据 ----------
    bool ParseInput()
    {
        data.Clear();
        var lines = txtData.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            string s = line.Trim();
            if (s.Length == 0) continue;
            string[] p = s.Split(new[] { '\t', ',', '，' });
            double v;
            if (p.Length >= 2 && Util.TryD(p[p.Length - 1], out v))
            {
                string label = p[0].Trim();
                if (label.Length == 0) label = "项" + (data.Count + 1);
                data.Add(new KeyValuePair<string, double>(label, v));
            }
        }
        return data.Count > 0;
    }

    void BuildView()
    {
        view = new List<KeyValuePair<string, double>>(data);
        if (chkSort.Checked)
            view = view.OrderByDescending(x => x.Value).ToList();

        pieOtherLabel = null;
        if (cboType.SelectedIndex == 2 && view.Count > 12)
        {
            // 饼图超过 12 项：保留前 11 项，其余合并为「其他」
            var head = view.Take(11).ToList();
            double rest = view.Skip(11).Sum(x => x.Value);
            head.Add(new KeyValuePair<string, double>("其他(" + (view.Count - 11) + "项)", rest));
            pieOtherLabel = "其他(" + (view.Count - 11) + "项)";
            pieOtherValue = rest;
            view = head;
        }
    }

    void Draw()
    {
        try
        {
            if (!ParseInput()) { MessageBox.Show("没有可解析的数据行，请检查格式（标签TAB数值）。", "提示"); return; }
            BuildView();
            lblStatus.Text = "已绘制 " + view.Count + " 项" + (pieOtherLabel != null ? "（超过 12 项已合并尾部为「" + pieOtherLabel + "」）" : "") + "。";
            pnlChart.Invalidate();
        }
        catch (Exception ex) { MessageBox.Show("绘制失败：" + ex.Message, "错误"); }
    }

    // ---------- 绘制 ----------
    void DrawChart(Graphics g, int w, int h)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Color.White);

        int top = 6;
        using (var fTitle = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold))
        using (var fSmall = new Font("Microsoft YaHei UI", 7.5F))
        {
            if (chkTitle.Checked && txtTitle.Text.Trim().Length > 0)
            {
                var sz = g.MeasureString(txtTitle.Text, fTitle);
                g.DrawString(txtTitle.Text, fTitle, Brushes.Black, (w - sz.Width) / 2, top);
                top += (int)sz.Height + 6;
            }

            int type = cboType.SelectedIndex;
            if (view.Count == 0)
            {
                g.DrawString("填入数据后点「绘 制」", Font, Brushes.Gray, w / 2 - 60, h / 2);
                return;
            }
            var colors = Schemes[Math.Max(0, Math.Min(2, cboScheme.SelectedIndex))];
            if (type == 0) DrawBars(g, w, h, top, colors, fSmall);
            else if (type == 1) DrawLine(g, w, h, top, colors, fSmall);
            else DrawPie(g, w, h, top, colors, fSmall);
        }
    }

    void DrawBars(Graphics g, int w, int h, int top, Color[] colors, Font fSmall)
    {
        int mL = 46, mR = 10, mB = 30;
        float aw = w - mL - mR, ah = h - top - mB;
        double maxV = view.Max(x => x.Value);
        if (maxV <= 0) maxV = 1;
        int n = view.Count;
        float slot = aw / n;
        float bw = Math.Max(3f, Math.Min(slot - 6f, 60f));

        for (int i = 0; i <= 4; i++)
        {
            float y = top + ah * i / 4f;
            g.DrawLine(Pens.LightGray, mL, y, w - mR, y);
            g.DrawString((maxV * (4 - i) / 4).ToString("0.##"), fSmall, Brushes.Gray, 4, y - 6);
        }

        for (int i = 0; i < n; i++)
        {
            float x = mL + slot * i + (slot - bw) / 2f;
            float bh = (float)(ah * view[i].Value / maxV);
            using (var br = new SolidBrush(colors[i % colors.Length]))
                g.FillRectangle(br, x, top + ah - bh, bw, bh);
            g.DrawRectangle(Pens.Gray, x, top + ah - bh, bw, bh);
            if (chkValue.Checked && slot > 30)
                g.DrawString(view[i].Value.ToString("0.##"), fSmall, Brushes.Black, x + bw / 2 - 8, top + ah - bh - 13);
            if (slot > 14)
                g.DrawString(view[i].Key, fSmall, Brushes.Black, x - 2, top + ah + 3);
        }
    }

    void DrawLine(Graphics g, int w, int h, int top, Color[] colors, Font fSmall)
    {
        int mL = 46, mR = 20, mB = 30;
        float aw = w - mL - mR, ah = h - top - mB;
        double maxV = view.Max(x => x.Value);
        double minV = Math.Min(0, view.Min(x => x.Value));
        if (maxV <= minV) maxV = minV + 1;
        int n = view.Count;
        float step = n == 1 ? aw / 2 : aw / (n - 1);

        for (int i = 0; i <= 4; i++)
        {
            float y = top + ah * i / 4f;
            g.DrawLine(Pens.LightGray, mL, y, w - mR, y);
            g.DrawString((maxV + (minV - maxV) * i / 4.0).ToString("0.##"), fSmall, Brushes.Gray, 4, y - 6);
        }

        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            float x = n == 1 ? mL + aw / 2 : mL + step * i;
            float y = top + ah - (float)(ah * (view[i].Value - minV) / (maxV - minV));
            pts[i] = new PointF(x, y);
        }
        using (var pen = new Pen(colors[0], 2.2f))
            g.DrawLines(pen, pts);
        for (int i = 0; i < n; i++)
        {
            using (var br = new SolidBrush(colors[i % colors.Length]))
                g.FillEllipse(br, pts[i].X - 3.5f, pts[i].Y - 3.5f, 7, 7);
            if (chkValue.Checked && n <= 40)
                g.DrawString(view[i].Value.ToString("0.##"), fSmall, Brushes.Black, pts[i].X - 8, pts[i].Y - 16);
            float lx = n == 1 ? mL + aw / 2 - 10 : mL + step * i - 10;
            if (n <= 30 || i % 2 == 0)
                g.DrawString(view[i].Key, fSmall, Brushes.Black, lx, top + ah + 3);
        }
    }

    void DrawPie(Graphics g, int w, int h, int top, Color[] colors, Font fSmall)
    {
        double total = view.Sum(x => x.Value);
        if (total <= 0) { g.DrawString("数值总和需大于 0", fSmall, Brushes.Gray, w / 2 - 50, h / 2); return; }

        // 预留图例宽度
        int legendW = 0;
        if (chkLegend.Checked)
        {
            float maxNameW = 0;
            using (var f = new Font("Microsoft YaHei UI", 8F))
                foreach (var kv in view) maxNameW = Math.Max(maxNameW, g.MeasureString(kv.Key, f).Width);
            legendW = (int)Math.Min(180, maxNameW + 30);
        }
        int dia = Math.Min(w - 20 - legendW, h - top - 20);
        if (dia < 30) dia = 30;
        var rect = new Rectangle(10, top, dia, dia);
        float start = -90f;

        for (int i = 0; i < view.Count; i++)
        {
            float sweep = (float)(360.0 * view[i].Value / total);
            using (var br = new SolidBrush(colors[i % colors.Length]))
                g.FillPie(br, rect, start, sweep);
            g.DrawPie(Pens.White, rect, start, sweep);
            if (chkValue.Checked && sweep >= 12)
            {
                float mid = start + sweep / 2;
                double rad = mid * Math.PI / 180;
                float r = rect.Width / 2f;
                float cx = rect.X + r + (float)(r * 0.62 * Math.Cos(rad));
                float cy = rect.Y + r + (float)(r * 0.62 * Math.Sin(rad));
                string label = (100.0 * view[i].Value / total).ToString("0.#") + "%";
                var sz = g.MeasureString(label, fSmall);
                g.DrawString(label, fSmall, Brushes.Black, cx - sz.Width / 2, cy - sz.Height / 2);
            }
            start += sweep;
        }

        if (chkLegend.Checked)
        {
            int lx = rect.X + dia + 16;
            int ly = rect.Y;
            using (var f = new Font("Microsoft YaHei UI", 8F))
                for (int i = 0; i < view.Count; i++)
                {
                    if (ly > rect.Bottom - 14) break;
                    using (var br = new SolidBrush(colors[i % colors.Length]))
                        g.FillRectangle(br, lx, ly + 1, 12, 12);
                    g.DrawRectangle(Pens.Gray, lx, ly + 1, 12, 12);
                    g.DrawString(view[i].Key, f, Brushes.Black, lx + 18, ly);
                    ly += 18;
                }
        }
    }

    // ---------- 导出 PNG ----------
    void ExportPng()
    {
        if (view.Count == 0 && !ParseInput()) { MessageBox.Show("请先填入数据并绘制。", "提示"); return; }
        if (view.Count == 0) { BuildView(); }
        using (var dlg = new SaveFileDialog { Filter = "PNG 图片|*.png", FileName = "图表_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                int w = Math.Max(400, pnlChart.ClientSize.Width);
                int h = Math.Max(300, pnlChart.ClientSize.Height);
                using (var bmp = new Bitmap(w, h))
                {
                    using (var g = Graphics.FromImage(bmp))
                        DrawChart(g, w, h);
                    bmp.Save(dlg.FileName, System.Drawing.Imaging.ImageFormat.Png);
                }
                lblStatus.Text = "已导出：" + dlg.FileName;
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }

    // ---------- CSV 导入 ----------
    void LoadCsv()
    {
        using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var rows = Util.ParseCsv(Util.ReadTextSmart(dlg.FileName));
                if (rows.Count == 0) { MessageBox.Show("文件为空。", "提示"); return; }
                var headers = new List<string>();
                for (int i = 0; i < rows[0].Length; i++)
                {
                    string hd = rows[0][i].Trim();
                    if (hd.Length == 0) hd = "列" + (i + 1);
                    headers.Add(hd);
                }
                using (var pick = new ColumnPickDialog(headers))
                {
                    if (pick.ShowDialog() != DialogResult.OK) return;
                    int lc = pick.LabelCol, vc = pick.ValueCol;
                    var sb = new System.Text.StringBuilder();
                    int skip = 0;
                    for (int r = 1; r < rows.Count; r++) // 首行视为表头
                    {
                        var row = rows[r];
                        if (vc >= row.Length) { skip++; continue; }
                        double v;
                        if (!Util.TryD(row[vc], out v)) { skip++; continue; }
                        string label = lc >= 0 && lc < row.Length ? row[lc].Trim() : "项" + r;
                        if (label.Length == 0) label = "项" + r;
                        sb.AppendLine(label + "\t" + row[vc].Trim());
                    }
                    txtData.Text = sb.ToString();
                    lblStatus.Text = "已导入 " + (rows.Count - 1 - skip) + " 行，跳过 " + skip + " 行无效数据。点「绘 制」生成图表。";
                }
            }
            catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
        }
    }
}
