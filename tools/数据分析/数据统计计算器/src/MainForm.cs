using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox txtInput;
    TextBox txtStats;
    ListBox lbOutliers;
    Panel pnlHist;
    Label lblStatus;
    ComboBox cboCsvCol;
    CheckBox chkHeader;
    List<double> data = new List<double>();
    int histBins;
    double histMin, histMax;
    int[] histCounts;

    // 分隔符：空格/Tab/中英文逗号/分号/换行
    static readonly Regex ReSplit = new Regex(@"[\s,，;；]+");

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "数据统计计算器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(960, 660);
        MinimumSize = new Size(840, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    void BuildUI()
    {
        var pnlLeft = new Panel { Dock = DockStyle.Left, Width = 380, Padding = new Padding(10) };

        pnlLeft.Controls.Add(new Label { Text = "粘贴一列数字（空格/逗号/Tab/换行分隔均可）：", Location = new Point(10, 8), AutoSize = true, Parent = pnlLeft });
        txtInput = new TextBox
        {
            Location = new Point(10, 30),
            Size = new Size(350, 330),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };
        pnlLeft.Controls.Add(txtInput);

        var btnCalc = new Button { Text = "统 计", Location = new Point(10, 372), Width = 100 };
        btnCalc.Click += (s, e) => Calc();
        pnlLeft.Controls.Add(btnCalc);

        var btnCsv = new Button { Text = "从 CSV 导入", Location = new Point(118, 372), Width = 110 };
        btnCsv.Click += (s, e) => LoadCsv();
        pnlLeft.Controls.Add(btnCsv);

        chkHeader = new CheckBox { Text = "首行为表头", Location = new Point(236, 376), AutoSize = true, Checked = true, Parent = pnlLeft };

        cboCsvCol = new ComboBox { Location = new Point(10, 404), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false };
        pnlLeft.Controls.Add(cboCsvCol);
        var btnPick = new Button { Text = "取该列", Location = new Point(218, 402), Width = 80, Enabled = false };
        btnPick.Click += (s, e) => TakeCsvCol();
        pnlLeft.Controls.Add(btnPick);
        csvColCache = btnPick;

        var btnClear = new Button { Text = "清空输入", Location = new Point(10, 434), Width = 100 };
        btnClear.Click += (s, e) => { txtInput.Text = ""; lblStatus.Text = ""; };
        pnlLeft.Controls.Add(btnClear);

        lblStatus = new Label { Location = new Point(10, 470), Size = new Size(350, 44), AutoSize = false };
        pnlLeft.Controls.Add(lblStatus);
        Controls.Add(pnlLeft);

        var pnlRight = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        txtStats = new TextBox
        {
            Location = new Point(10, 10),
            Size = new Size(540, 210),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White
        };
        pnlRight.Controls.Add(txtStats);

        pnlRight.Controls.Add(new Label { Text = "异常值（偏离均值 > 3σ）：", Location = new Point(10, 228), AutoSize = true, Parent = pnlRight });
        lbOutliers = new ListBox { Location = new Point(10, 248), Size = new Size(200, 160) };
        pnlRight.Controls.Add(lbOutliers);

        pnlHist = new Panel { Location = new Point(220, 248), Size = new Size(330, 160), BorderStyle = BorderStyle.FixedSingle };
        pnlHist.Paint += (s, e) => DrawHist(e.Graphics, pnlHist.ClientSize.Width, pnlHist.ClientSize.Height);
        pnlRight.Controls.Add(pnlHist);

        pnlRight.Controls.Add(new Label { Text = "提示：直方图自动分 8-15 档；方差为总体方差（除以 N）。", Location = new Point(10, 416), AutoSize = true, Parent = pnlRight });
        Controls.Add(pnlRight);
        pnlRight.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }

    Button csvColCache;
    List<string[]> csvRows;

    // ---------- 统计 ----------
    void Calc()
    {
        try
        {
            data.Clear();
            int skip = 0;
            var tokens = ReSplit.Split(txtInput.Text);
            foreach (var t in tokens)
            {
                if (t.Trim().Length == 0) continue;
                double v;
                if (Util.TryD(t, out v)) data.Add(v);
                else skip++;
            }
            if (data.Count == 0)
            {
                txtStats.Text = "没有可解析的数字。";
                lblStatus.Text = "共跳过无法解析的片段 " + skip + " 个。";
                lbOutliers.Items.Clear();
                histCounts = null;
                pnlHist.Invalidate();
                return;
            }
            ShowStats(skip);
        }
        catch (Exception ex) { MessageBox.Show("统计失败：" + ex.Message, "错误"); }
    }

    void ShowStats(int skip)
    {
        var sorted = data.OrderBy(x => x).ToArray();
        int n = data.Count;
        double sum = data.Sum();
        double mean = sum / n;
        double varp = data.Sum(x => (x - mean) * (x - mean)) / n; // 总体方差
        double std = Math.Sqrt(varp);

        // 众数
        var groups = data.GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
        string mode = "无（各值出现次数相同）";
        if (groups[0].Count() > 1)
        {
            int maxc = groups[0].Count();
            mode = string.Join(", ", groups.TakeWhile(g => g.Count() == maxc).Take(5).Select(g => Util.Fmt(g.Key)));
        }

        double q1, q3;
        Util.Quartiles(sorted, out q1, out q3);

        txtStats.Text =
            "计数 N：" + n + "\r\n" +
            "总和：" + Util.Fmt(sum) + "\r\n" +
            "均值：" + Util.Fmt(mean) + "\r\n" +
            "中位数：" + Util.Fmt(Util.Median(sorted)) + "\r\n" +
            "众数：" + mode + "\r\n" +
            "总体方差：" + Util.Fmt(varp) + "\r\n" +
            "标准差 σ：" + Util.Fmt(std) + "\r\n" +
            "最大值：" + Util.Fmt(sorted[n - 1]) + "\r\n" +
            "最小值：" + Util.Fmt(sorted[0]) + "\r\n" +
            "极差：" + Util.Fmt(sorted[n - 1] - sorted[0]) + "\r\n" +
            "Q1（下四分位）：" + Util.Fmt(q1) + "\r\n" +
            "Q3（上四分位）：" + Util.Fmt(q3);

        // 异常值 >3σ
        lbOutliers.Items.Clear();
        if (std > 0)
        {
            foreach (var v in sorted)
                if (Math.Abs(v - mean) > 3 * std)
                    lbOutliers.Items.Add(Util.Fmt(v));
            if (lbOutliers.Items.Count == 0) lbOutliers.Items.Add("（无异常值）");
        }
        else lbOutliers.Items.Add("（σ=0，全部相同）");

        // 直方图分箱：Sturges 经验公式并收敛到 8-15
        int bins = (int)Math.Ceiling(Math.Log(n, 2)) + 1;
        if (bins < 8) bins = 8;
        if (bins > 15) bins = 15;
        double lo = sorted[0], hi = sorted[n - 1];
        if (Math.Abs(hi - lo) < 1e-12) { lo -= 0.5; hi += 0.5; }
        histBins = bins; histMin = lo; histMax = hi;
        histCounts = new int[bins];
        double width = (hi - lo) / bins;
        foreach (var v in sorted)
        {
            int b = (int)((v - lo) / width);
            if (b >= bins) b = bins - 1;
            if (b < 0) b = 0;
            histCounts[b]++;
        }
        pnlHist.Invalidate();

        lblStatus.Text = "解析 " + n + " 个数，跳过 " + skip + " 个无法解析的片段。";
    }

    void DrawHist(Graphics g, int w, int h)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        if (histCounts == null)
        {
            g.DrawString("统计后在此显示频数直方图", Font, Brushes.Gray, 40, h / 2 - 10);
            return;
        }
        int mLeft = 30, mBottom = 18, mTop = 6, mRight = 6;
        float areaW = w - mLeft - mRight, areaH = h - mTop - mBottom;
        int maxC = histCounts.Max();
        if (maxC <= 0) maxC = 1;
        int bins = histCounts.Length;
        double range = histMax - histMin;
        float bw = areaW / bins;

        using (var f = new Font("Microsoft YaHei UI", 7F))
        using (var br = new SolidBrush(Color.FromArgb(99, 142, 86)))
        {
            for (int i = 0; i < bins; i++)
            {
                float bh = (float)areaH * histCounts[i] / maxC;
                var rect = new RectangleF(mLeft + bw * i, mTop + areaH - bh, bw - 1.5f, bh);
                g.FillRectangle(br, rect);
                if (bw > 24 && histCounts[i] > 0)
                    g.DrawString(histCounts[i].ToString(), f, Brushes.Black, mLeft + bw * i + 1, mTop + areaH - bh - 12);
                // 每隔几档标一个区间左端点
                if (i % Math.Max(1, bins / 8) == 0)
                    g.DrawString(Util.Fmt(histMin + range * i / bins), f, Brushes.Gray, mLeft + bw * i, mTop + areaH + 1);
            }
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
                csvRows = Util.ParseCsv(Util.ReadTextSmart(dlg.FileName));
                if (csvRows.Count == 0) { MessageBox.Show("文件为空。", "提示"); return; }
                cboCsvCol.Items.Clear();
                if (chkHeader.Checked && csvRows.Count > 1)
                {
                    for (int i = 0; i < csvRows[0].Length; i++)
                    {
                        string h = csvRows[0][i].Trim();
                        if (h.Length == 0) h = "列" + (i + 1);
                        cboCsvCol.Items.Add(h);
                    }
                }
                else
                {
                    int cols = csvRows[0].Length;
                    for (int i = 0; i < cols; i++) cboCsvCol.Items.Add("列" + (i + 1));
                }
                if (cboCsvCol.Items.Count > 0) cboCsvCol.SelectedIndex = 0;
                cboCsvCol.Enabled = true;
                csvColCache.Enabled = true;
                lblStatus.Text = "已加载 " + dlg.FileName + "，共 " + (csvRows.Count - (chkHeader.Checked ? 1 : 0)) + " 行，选择列后点「取该列」。";
            }
            catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
        }
    }

    void TakeCsvCol()
    {
        if (csvRows == null || cboCsvCol.SelectedIndex < 0) return;
        try
        {
            int col = cboCsvCol.SelectedIndex;
            int start = chkHeader.Checked ? 1 : 0;
            var sb = new StringBuilder();
            int skip = 0;
            for (int r = start; r < csvRows.Count; r++)
            {
                var row = csvRows[r];
                if (col >= row.Length) { skip++; continue; }
                double v;
                if (Util.TryD(row[col], out v)) sb.AppendLine(row[col].Trim());
                else skip++;
            }
            txtInput.Text = sb.ToString();
            lblStatus.Text = "已取列「" + cboCsvCol.SelectedItem + "」，其中 " + skip + " 行无法解析为数字（可点「统 计」查看）。";
        }
        catch (Exception ex) { MessageBox.Show("取列失败：" + ex.Message, "错误"); }
    }
}
