using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

// 粉丝数据记录：日期+粉丝+阅读+备注 → 列表 + 折线图 + 环比，CSV 持久化与导出
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class Entry
{
    public DateTime Date;
    public long Fans;
    public long Views;
    public string Note;
}

public class MainForm : Form
{
    private DateTimePicker dtp;
    private TextBox txtFans, txtViews, txtNote;
    private DataGridView grid;
    private ChartPanel chart;
    private Label lblHint;
    private readonly List<Entry> entries = new List<Entry>();

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "粉丝数据记录";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(860, 720);
        Size = new Size(900, 740);

        var l1 = new Label { Text = "日期：", AutoSize = true, Location = new Point(12, 18) };
        dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(55, 14), Width = 110 };
        var l2 = new Label { Text = "粉丝数：", AutoSize = true, Location = new Point(175, 18) };
        txtFans = new TextBox { Location = new Point(230, 14), Width = 90 };
        var l3 = new Label { Text = "阅读量：", AutoSize = true, Location = new Point(330, 18) };
        txtViews = new TextBox { Location = new Point(385, 14), Width = 90 };
        var l4 = new Label { Text = "备注：", AutoSize = true, Location = new Point(485, 18) };
        txtNote = new TextBox { Location = new Point(525, 14), Width = 180 };

        var btnAdd = new Button { Text = "添加记录", Location = new Point(715, 12), Width = 80 };
        btnAdd.Click += (s, e) => AddEntry();
        var btnDel = new Button { Text = "删除选中", Location = new Point(800, 12), Width = 80 };
        btnDel.Click += (s, e) => DeleteSelected();
        AcceptButton = btnAdd;

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(12, 42) };

        grid = new DataGridView
        {
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        grid.SetBounds(12, 62, ClientSize.Width - 24, 200);
        grid.Columns.Add("日期", "日期");
        grid.Columns.Add("粉丝", "粉丝数");
        grid.Columns.Add("阅读", "阅读量");
        grid.Columns.Add("环比", "环比增长");
        grid.Columns.Add("备注", "备注");
        grid.Columns[0].Width = 110;
        grid.Columns[1].Width = 110;
        grid.Columns[2].Width = 110;
        grid.Columns[3].Width = 100;
        grid.Columns[4].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        chart = new ChartPanel { Data = entries, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
        chart.SetBounds(12, 270, ClientSize.Width - 24, ClientSize.Height - 270 - 50);

        var btnExport = new Button { Text = "导出 CSV", Location = new Point(12, 0), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Width = 90 };
        btnExport.Click += (s, e) => Export();

        Controls.AddRange(new Control[] { l1, dtp, l2, txtFans, l3, txtViews, l4, txtNote, btnAdd, btnDel, lblHint, grid, chart, btnExport });

        LoadData();
        FillGrid();
    }

    private static string DataDir()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "粉丝数据记录");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    // 极简 CSV 字段转义：含逗号/引号时加引号
    private static string Esc(string s)
    {
        if (s == null) s = "";
        if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    // 解析单行 CSV（支持引号转义）
    private static List<string> ParseLine(string line)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool inQ = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQ)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQ = false;
                }
                else sb.Append(c);
            }
            else
            {
                if (c == '"') inQ = true;
                else if (c == ',') { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
        }
        res.Add(sb.ToString());
        return res;
    }

    private void LoadData()
    {
        string path = Path.Combine(DataDir(), "data.csv");
        if (!File.Exists(path)) return;
        try
        {
            foreach (var line in File.ReadAllLines(path))
            {
                if (line.Trim().Length == 0) continue;
                var f = ParseLine(line);
                if (f.Count < 3) continue;
                DateTime d;
                if (!DateTime.TryParse(f[0], out d)) continue;
                long fans, views;
                long.TryParse(f[1], out fans);
                long.TryParse(f[2], out views);
                var e = new Entry { Date = d, Fans = fans, Views = views, Note = f.Count > 3 ? f[3] : "" };
                entries.Add(e);
            }
            entries.Sort((a, b) => a.Date.CompareTo(b.Date));
        }
        catch (Exception ex)
        {
            MessageBox.Show("读取历史数据失败：" + ex.Message, "提示");
        }
    }

    private void SaveData()
    {
        try
        {
            var sb = new StringBuilder();
            foreach (var e in entries)
                sb.AppendLine(e.Date.ToString("yyyy-MM-dd") + "," + e.Fans + "," + e.Views + "," + Esc((e.Note ?? "").Replace("\r", " ").Replace("\n", " ")));
            File.WriteAllText(Path.Combine(DataDir(), "data.csv"), sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            MessageBox.Show("保存失败：" + ex.Message, "提示");
        }
    }

    private void AddEntry()
    {
        lblHint.ForeColor = Color.Firebrick;
        long fans, views = 0;
        if (!long.TryParse(txtFans.Text.Trim(), out fans) || fans < 0)
        {
            lblHint.Text = "粉丝数请填写非负整数";
            return;
        }
        if (txtViews.Text.Trim().Length > 0 && !long.TryParse(txtViews.Text.Trim(), out views))
        {
            lblHint.Text = "阅读量请填写非负整数（可留空）";
            return;
        }
        lblHint.Text = "";
        entries.Add(new Entry { Date = dtp.Value.Date, Fans = fans, Views = views, Note = txtNote.Text.Trim() });
        entries.Sort((a, b) => a.Date.CompareTo(b.Date));
        txtFans.Text = ""; txtViews.Text = ""; txtNote.Text = "";
        SaveData();
        FillGrid();
        lblHint.ForeColor = Color.Gray;
        lblHint.Text = "已添加 " + dtp.Value.ToString("yyyy-MM-dd") + " 的记录";
    }

    private void DeleteSelected()
    {
        if (grid.SelectedRows.Count == 0)
        {
            lblHint.ForeColor = Color.Firebrick;
            lblHint.Text = "请先选中要删除的记录行";
            return;
        }
        int idx = grid.SelectedRows[0].Index;
        var e = entries[idx];
        if (MessageBox.Show("确定删除 " + e.Date.ToString("yyyy-MM-dd") + "（粉丝 " + e.Fans + "）的记录？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            entries.RemoveAt(idx);
            SaveData();
            FillGrid();
        }
    }

    private void FillGrid()
    {
        grid.Rows.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            string growth = "—";
            if (i > 0 && entries[i - 1].Fans > 0)
            {
                double g = (entries[i].Fans - entries[i - 1].Fans) * 100.0 / entries[i - 1].Fans;
                growth = (g >= 0 ? "+" : "") + g.ToString("0.0") + "%";
            }
            grid.Rows.Add(entries[i].Date.ToString("yyyy-MM-dd"), entries[i].Fans, entries[i].Views, growth, entries[i].Note);
        }
        chart.Invalidate();
    }

    private void Export()
    {
        if (entries.Count == 0) { lblHint.Text = "暂无数据可导出"; return; }
        using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "粉丝数据.csv", AddExtension = true })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            var sb = new StringBuilder();
            sb.AppendLine("日期,粉丝数,阅读量,环比(%),备注");
            for (int i = 0; i < entries.Count; i++)
            {
                string growth = "";
                if (i > 0 && entries[i - 1].Fans > 0)
                    growth = ((entries[i].Fans - entries[i - 1].Fans) * 100.0 / entries[i - 1].Fans).ToString("0.0", CultureInfo.InvariantCulture);
                sb.AppendLine(entries[i].Date.ToString("yyyy-MM-dd") + "," + entries[i].Fans + "," + entries[i].Views + "," + growth + "," + Esc(entries[i].Note));
            }
            try
            {
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("已导出：" + dlg.FileName, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

// 粉丝折线图（双缓冲自绘）
public class ChartPanel : Panel
{
    public List<Entry> Data;

    public ChartPanel() { DoubleBuffered = true; }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(Color.White);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (Data == null || Data.Count == 0)
        {
            using (var f = new Font("Microsoft YaHei UI", 10F))
            using (var b = new SolidBrush(Color.Gray))
                g.DrawString("暂无数据，请先添加记录", f, b, 16, 16);
            return;
        }
        int L = 60, R = 20, T = 18, B = 30;
        int w = ClientSize.Width - L - R, h = ClientSize.Height - T - B;
        if (w <= 10 || h <= 10) return;

        double min = Data[0].Fans, max = Data[0].Fans;
        foreach (var d in Data)
        {
            if (d.Fans < min) min = d.Fans;
            if (d.Fans > max) max = d.Fans;
        }
        if (max - min < 1) { min -= 1; max += 1; }
        double pad = (max - min) * 0.1;
        min -= pad; max += pad;

        using (var penAxis = new Pen(Color.Gainsboro, 1))
        using (var f = new Font("Microsoft YaHei UI", 8F))
        using (var bGray = new SolidBrush(Color.Gray))
        {
            // 横向网格与纵轴刻度
            for (int i = 0; i <= 4; i++)
            {
                double v = min + (max - min) * i / 4.0;
                int y = T + (int)(h * (1 - (v - min) / (max - min)));
                g.DrawLine(penAxis, L, y, L + w, y);
                g.DrawString(((long)Math.Round(v)).ToString(), f, bGray, 4, y - 6);
            }
        }

        var pts = new List<PointF>();
        for (int i = 0; i < Data.Count; i++)
        {
            float x = Data.Count == 1 ? L + w / 2 : L + w * i / (Data.Count - 1);
            float y = T + (float)(h * (1 - (Data[i].Fans - min) / (max - min)));
            pts.Add(new PointF(x, y));
        }

        using (var penLine = new Pen(Color.SteelBlue, 2))
            if (pts.Count > 1) g.DrawLines(penLine, pts.ToArray());

        using (var bDot = new SolidBrush(Color.SteelBlue))
        using (var bVal = new SolidBrush(Color.RoyalBlue))
        using (var f = new Font("Microsoft YaHei UI", 8F))
        {
            foreach (var p in pts)
                g.FillEllipse(bDot, p.X - 3, p.Y - 3, 6, 6);
            if (Data.Count <= 12)
                for (int i = 0; i < pts.Count; i++)
                    g.DrawString(Data[i].Fans.ToString(), f, bVal, pts[i].X - 14, pts[i].Y - 16);
        }

        using (var f = new Font("Microsoft YaHei UI", 8F))
        using (var b = new SolidBrush(Color.Gray))
        {
            g.DrawString(Data[0].Date.ToString("MM-dd"), f, b, L, T + h + 6);
            string last = Data[Data.Count - 1].Date.ToString("MM-dd");
            g.DrawString(last, f, b, L + w - 34, T + h + 6);
        }
    }
}
