using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

class MainForm : Form
{
    List<string[]> rows = new List<string[]>();
    List<string> headers = new List<string>();
    string curFile = "";
    List<string> colValues = new List<string>();   // 当前列原始值
    bool isNumericCol;
    List<double> numCache = new List<double>();
    List<string> uniqueCache = new List<string>();

    ComboBox cboCol;
    CheckBox chkHeader;
    TextBox txtStats;
    ListView lvFreq;
    Label lblFile, lblBottom;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "CSV列统计";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(960, 640);
        MinimumSize = new Size(840, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    void BuildUI()
    {
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 66 };

        var btnOpen = new Button { Text = "打开 CSV", Location = new Point(10, 10), Width = 100 };
        btnOpen.Click += (s, e) => OpenCsv();
        pnlTop.Controls.Add(btnOpen);

        chkHeader = new CheckBox { Text = "首行为表头", Location = new Point(120, 12), AutoSize = true, Checked = true };
        chkHeader.CheckedChanged += (s, e) => RebuildColumns();
        pnlTop.Controls.Add(chkHeader);

        lblFile = new Label { Location = new Point(230, 13), Size = new Size(560, 22), AutoSize = false, ForeColor = Color.DimGray, Text = "尚未打开文件" };
        pnlTop.Controls.Add(lblFile);

        pnlTop.Controls.Add(new Label { Text = "列：", Location = new Point(10, 40), AutoSize = true });
        cboCol = new ComboBox { Location = new Point(44, 36), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
        cboCol.SelectedIndexChanged += (s, e) => Analyze();
        pnlTop.Controls.Add(cboCol);
        Controls.Add(pnlTop);

        txtStats = new TextBox
        {
            Location = new Point(10, 74),
            Size = new Size(430, 480),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White
        };
        Controls.Add(txtStats);

        lvFreq = new ListView
        {
            Location = new Point(450, 74),
            Size = new Size(490, 480),
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        lvFreq.Columns.Add("值", 280);
        lvFreq.Columns.Add("次数", 90, HorizontalAlignment.Right);
        lvFreq.Columns.Add("占比", 90, HorizontalAlignment.Right);
        Controls.Add(lvFreq);

        lblBottom = new Label { Location = new Point(10, 560), Size = new Size(300, 24), AutoSize = false };
        Controls.Add(lblBottom);

        var btnExport = new Button { Text = "导出该列唯一值列表 txt", Location = new Point(320, 556), Width = 190 };
        btnExport.Click += (s, e) => ExportUnique();
        Controls.Add(btnExport);
    }

    void OpenCsv()
    {
        using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                rows = Util.ParseCsv(Util.ReadTextSmart(dlg.FileName));
                curFile = dlg.FileName;
                lblFile.Text = curFile + "（" + Math.Max(0, rows.Count - 1) + " 数据行）";
                RebuildColumns();
            }
            catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
        }
    }

    void RebuildColumns()
    {
        if (rows.Count == 0) return;
        try
        {
            headers.Clear();
            bool hasHeader = chkHeader.Checked && rows.Count > 1;
            for (int i = 0; i < rows[0].Length; i++)
            {
                string h = hasHeader ? rows[0][i].Trim() : "";
                if (h.Length == 0) h = "列" + (i + 1);
                headers.Add(h);
            }
            cboCol.Items.Clear();
            foreach (var h in headers) cboCol.Items.Add(h);
            if (cboCol.Items.Count > 0) cboCol.SelectedIndex = 0;
        }
        catch (Exception ex) { MessageBox.Show("解析列失败：" + ex.Message, "错误"); }
    }

    void Analyze()
    {
        try
        {
            lvFreq.Items.Clear();
            txtStats.Text = "";
            if (rows.Count == 0 || cboCol.SelectedIndex < 0) { lblBottom.Text = ""; return; }

            int col = cboCol.SelectedIndex;
            int start = chkHeader.Checked && rows.Count > 1 ? 1 : 0;
            colValues.Clear();
            numCache.Clear();
            int empty = 0;
            for (int r = start; r < rows.Count; r++)
            {
                var row = rows[r];
                string v = col < row.Length ? row[col] : "";
                if (string.IsNullOrWhiteSpace(v)) { empty++; continue; }
                colValues.Add(v.Trim());
            }

            // 数值判定：≥80% 非空值可解析为数字
            int parsed = 0;
            foreach (var v in colValues)
            {
                double d;
                if (Util.TryD(v, out d)) { numCache.Add(d); parsed++; }
            }
            isNumericCol = colValues.Count > 0 && (double)parsed / colValues.Count >= 0.8;

            if (isNumericCol)
            {
                var sorted = numCache.OrderBy(x => x).ToArray();
                int n = sorted.Length;
                double sum = numCache.Sum();
                double mean = n > 0 ? sum / n : 0;
                double varp = numCache.Sum(x => (x - mean) * (x - mean)) / n;
                double std = Math.Sqrt(varp);

                var groups = numCache.GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
                string mode = "无";
                if (groups.Count > 0 && groups[0].Count() > 1)
                {
                    int maxc = groups[0].Count();
                    mode = string.Join(", ", groups.TakeWhile(g => g.Count() == maxc).Take(5).Select(g => Util.Fmt(g.Key)));
                }
                double q1, q3;
                Util.Quartiles(sorted, out q1, out q3);

                txtStats.Text = "列类型：数值列\r\n\r\n" +
                    "非空计数 N：" + n + "\r\n" +
                    "总和：" + Util.Fmt(sum) + "\r\n" +
                    "均值：" + Util.Fmt(mean) + "\r\n" +
                    "中位数：" + Util.Fmt(Util.Median(sorted)) + "\r\n" +
                    "众数：" + mode + "\r\n" +
                    "总体方差：" + Util.Fmt(varp) + "\r\n" +
                    "标准差 σ：" + Util.Fmt(std) + "\r\n" +
                    "最大值：" + Util.Fmt(sorted[n - 1]) + "\r\n" +
                    "最小值：" + Util.Fmt(sorted[0]) + "\r\n" +
                    "极差：" + Util.Fmt(sorted[n - 1] - sorted[0]) + "\r\n" +
                    "Q1：" + Util.Fmt(q1) + "\r\n" +
                    "Q3：" + Util.Fmt(q3) + "\r\n\r\n" +
                    "（另有 " + (colValues.Count - n) + " 个非空值无法解析为数字，已忽略）";
                uniqueCache = numCache.Select(x => Util.Fmt(x)).Distinct().ToList();
            }
            else
            {
                var groups = colValues.GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
                uniqueCache = groups.Select(g => g.Key).ToList();
                int total = colValues.Count;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("列类型：文本列\r\n");
                sb.AppendLine("非空计数：" + total);
                sb.AppendLine("去重计数：" + groups.Count);
                sb.AppendLine("空值数：" + empty + " / 数据行 " + (rows.Count - start));
                sb.AppendLine();
                sb.AppendLine("频次 TOP20（右侧表格）：");
                foreach (var g in groups.Take(20))
                    sb.AppendLine("  " + Trunc(g.Key, 40) + "  ×" + g.Count());
                txtStats.Text = sb.ToString();

                foreach (var g in groups.Take(20))
                {
                    var it = new ListViewItem(Trunc(g.Key, 60));
                    it.SubItems.Add(g.Count().ToString());
                    it.SubItems.Add(total > 0 ? (100.0 * g.Count() / total).ToString("0.0#") + "%" : "0%");
                    lvFreq.Items.Add(it);
                }
            }

            lblBottom.Text = "非空 " + colValues.Count + " 个，空值 " + empty + " 个。";
        }
        catch (Exception ex) { MessageBox.Show("分析失败：" + ex.Message, "错误"); }
    }

    static string Trunc(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return "(空)";
        s = s.Replace("\r", " ").Replace("\n", " ");
        return s.Length <= max ? s : s.Substring(0, max) + "…";
    }

    void ExportUnique()
    {
        if (uniqueCache.Count == 0) { MessageBox.Show("请先选择列分析。", "提示"); return; }
        using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "唯一值_" + (cboCol.SelectedIndex >= 0 ? cboCol.SelectedItem.ToString() : "") + ".txt" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (var v in uniqueCache) sb.AppendLine(v);
                System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), new System.Text.UTF8Encoding(true));
                MessageBox.Show("已导出 " + uniqueCache.Count + " 个唯一值：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
