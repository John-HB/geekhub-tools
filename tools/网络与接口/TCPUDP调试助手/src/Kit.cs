using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

public static class Kit
{
    public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);

    public static Form NewForm(string title, int width, int height)
    {
        Form f = new Form();
        f.Text = title;
        f.Font = UiFont;
        f.ClientSize = new Size(width, height);
        f.StartPosition = FormStartPosition.CenterScreen;
        f.FormBorderStyle = FormBorderStyle.Sizable;
        f.MinimumSize = new Size(Math.Min(width, 760), Math.Min(height, 520));
        f.AutoScaleMode = AutoScaleMode.Font;
        return f;
    }

    public static Label Label(string text, int x, int y, int w, int h)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(x, y);
        l.Size = new Size(w, h);
        l.Font = UiFont;
        l.TextAlign = ContentAlignment.MiddleLeft;
        return l;
    }

    public static Label ErrorLabel(int x, int y, int w)
    {
        Label l = Label("", x, y, w, 30);
        l.ForeColor = Color.Firebrick;
        l.TextAlign = ContentAlignment.TopLeft;
        return l;
    }

    public static Button Button(string text, int x, int y, int w, EventHandler click)
    {
        Button b = new Button();
        b.Text = text;
        b.Location = new Point(x, y);
        b.Size = new Size(w, 32);
        b.Font = UiFont;
        b.UseVisualStyleBackColor = true;
        if (click != null) b.Click += click;
        return b;
    }

    public static TextBox TextBox(string text, int x, int y, int w, bool multiline)
    {
        TextBox t = new TextBox();
        t.Text = text;
        t.Location = new Point(x, y);
        t.Size = new Size(w, multiline ? 90 : 27);
        t.Font = UiFont;
        t.Multiline = multiline;
        t.ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None;
        return t;
    }

    public static ComboBox ComboBox(string[] items, int x, int y, int w)
    {
        ComboBox c = new ComboBox();
        c.Location = new Point(x, y);
        c.Size = new Size(w, 27);
        c.Font = UiFont;
        c.DropDownStyle = ComboBoxStyle.DropDownList;
        if (items != null && items.Length > 0) c.Items.AddRange(items);
        if (c.Items.Count > 0) c.SelectedIndex = 0;
        return c;
    }

    public static DateTimePicker DatePicker(DateTime value, int x, int y, int w)
    {
        DateTimePicker d = new DateTimePicker();
        d.Value = value;
        d.Location = new Point(x, y);
        d.Size = new Size(w, 27);
        d.Font = UiFont;
        d.Format = DateTimePickerFormat.Custom;
        d.CustomFormat = "yyyy-MM-dd";
        return d;
    }

    public static NumericUpDown Number(decimal value, decimal min, decimal max, int decimals, int x, int y, int w)
    {
        NumericUpDown n = new NumericUpDown();
        n.Minimum = min;
        n.Maximum = max;
        n.Value = value < min ? min : (value > max ? max : value);
        n.DecimalPlaces = decimals;
        n.Increment = decimals == 0 ? 1 : 0.1m;
        n.Location = new Point(x, y);
        n.Size = new Size(w, 27);
        n.Font = UiFont;
        n.ThousandsSeparator = true;
        return n;
    }

    public static DataGridView Grid(int x, int y, int w, int h, params string[] headers)
    {
        DataGridView g = new DataGridView();
        g.Location = new Point(x, y);
        g.Size = new Size(w, h);
        g.Font = UiFont;
        g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.ReadOnly = true;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.RowHeadersVisible = false;
        g.BackgroundColor = Color.White;
        g.BorderStyle = BorderStyle.FixedSingle;
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(244, 247, 250);
        g.EnableHeadersVisualStyles = false;
        foreach (string header in headers)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.HeaderText = header;
            c.Name = header;
            g.Columns.Add(c);
            LayoutSafety.FillLastColumn(g);
        }
        return g;
    }

    public static void GridRow(DataGridView g, params object[] values)
    {
        int i = g.Rows.Add();
        for (int c = 0; c < values.Length && c < g.Columns.Count; c++) g.Rows[i].Cells[c].Value = values[c] ?? "";
    }

    public static void HideColumn(DataGridView g, string name)
    {
        if (g.Columns.Contains(name)) g.Columns[name].Visible = false;
    }

    public static void SetError(Label l, string message)
    {
        l.Text = message;
        l.ForeColor = string.IsNullOrEmpty(message) ? SystemColors.ControlText : Color.Firebrick;
    }

    public static bool DeleteConfirm(string item)
    {
        return MessageBox.Show("确定删除“" + item + "”吗？此操作不可撤销。", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
    }

    public static void Info(string message)
    {
        MessageBox.Show(message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static void Error(string message)
    {
        MessageBox.Show(message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static decimal ParseDecimal(string s)
    {
        decimal v;
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out v)) return v;
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.CurrentCulture, out v)) return v;
        return 0m;
    }

    public static string Money(decimal v)
    {
        return v.ToString("N2", CultureInfo.CurrentCulture) + " 元";
    }

    public static void ExportGrid(DataGridView g, string defaultName)
    {
        if (g.Rows.Count == 0) { Info("当前没有可导出的记录。"); return; }
        SaveFileDialog d = new SaveFileDialog();
        d.Filter = "CSV 文件 (*.csv)|*.csv";
        d.FileName = defaultName;
        d.AddExtension = true;
        if (d.ShowDialog() != DialogResult.OK) return;
        try
        {
            StringBuilder sb = new StringBuilder();
            List<int> cols = new List<int>();
            for (int c = 0; c < g.Columns.Count; c++) if (g.Columns[c].Visible) cols.Add(c);
            for (int j = 0; j < cols.Count; j++)
            {
                if (j > 0) sb.Append(',');
                sb.Append(EscapeCsv(g.Columns[cols[j]].HeaderText));
            }
            sb.AppendLine();
            foreach (DataGridViewRow row in g.Rows)
            {
                for (int j = 0; j < cols.Count; j++)
                {
                    if (j > 0) sb.Append(',');
                    object v = row.Cells[cols[j]].Value;
                    sb.Append(EscapeCsv(v == null ? "" : v.ToString()));
                }
                sb.AppendLine();
            }
            File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true));
            Info("已导出：" + d.FileName);
        }
        catch (Exception ex) { Error("导出失败：" + ex.Message); }
    }

    public static string EscapeCsv(string s)
    {
        if (s == null) return "";
        if (s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    public static string DataPath(string tool, string file)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", tool);
        return Path.Combine(dir, file);
    }

    public static string[] ReadLines(string tool, string file)
    {
        string p = DataPath(tool, file);
        if (!File.Exists(p)) return new string[0];
        return File.ReadAllLines(p, Encoding.UTF8);
    }

    public static void WriteText(string tool, string file, string text)
    {
        string p = DataPath(tool, file);
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllText(p, text, new UTF8Encoding(true));
    }

    public static List<string[]> LoadCsv(string tool, string file)
    {
        string p = DataPath(tool, file);
        List<string[]> result = new List<string[]>();
        if (!File.Exists(p)) return result;
        try
        {
            foreach (string[] row in ParseCsv(File.ReadAllText(p, Encoding.UTF8))) result.Add(row);
        }
        catch { }
        return result;
    }

    public static void SaveCsv(string tool, string file, IEnumerable<string[]> rows)
    {
        string p = DataPath(tool, file);
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        StringBuilder sb = new StringBuilder();
        foreach (string[] row in rows)
        {
            for (int i = 0; i < row.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(EscapeCsv(row[i]));
            }
            sb.AppendLine();
        }
        File.WriteAllText(p, sb.ToString(), new UTF8Encoding(true));
    }

    public static List<string[]> ParseCsv(string text)
    {
        List<string[]> rows = new List<string[]>();
        List<string> row = new List<string>();
        StringBuilder field = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == '"') quoted = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); rows.Add(row.ToArray()); row.Clear(); field.Length = 0; }
                else field.Append(c);
            }
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }

    public static string Get(string[] r, int i)
    {
        return r != null && i >= 0 && i < r.Length ? r[i] : "";
    }

    public static string Monday(DateTime d)
    {
        DateTime m = d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        return m.ToString("yyyy-MM-dd");
    }

    public static string MaskNumber(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (s.Length <= 4) return s.Substring(0, 1) + "***" + s.Substring(s.Length - 1);
        int keep = Math.Min(4, s.Length / 3);
        return s.Substring(0, keep) + "****" + s.Substring(s.Length - keep);
    }

    public static void GlobalException(object sender, System.Threading.ThreadExceptionEventArgs e)
    {
        try { MessageBox.Show("程序发生异常：" + e.Exception.Message, "GeekHub 工具", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        catch { }
    }

    public static void DomainException(object sender, UnhandledExceptionEventArgs e)
    {
        try
        {
            Exception ex = e.ExceptionObject as Exception;
            MessageBox.Show("程序发生严重异常：" + (ex == null ? "未知错误" : ex.Message), "GeekHub 工具", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch { }
    }
}

public sealed class ChartSeries
{
    public string Name;
    public Color Color;
    public List<double> Values;
    public ChartSeries(string name, Color color, List<double> values)
    {
        Name = name; Color = color; Values = values;
    }
}

public sealed class ChartPanel : Panel
{
    public List<ChartSeries> Series = new List<ChartSeries>();
    public List<string> Labels = new List<string>();
    public string Unit = "";
    private bool designed;

    public ChartPanel()
    {
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        this.BackColor = Color.White;
        this.BorderStyle = BorderStyle.FixedSingle;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        if (Series == null || Series.Count == 0)
        {
            TextRenderer.DrawText(g, "暂无趋势数据", Kit.UiFont, new Point(12, 12), Color.Gray);
            return;
        }
        double min = double.MaxValue, max = double.MinValue;
        int count = 0;
        foreach (ChartSeries s in Series)
        {
            if (s.Values == null) continue;
            count = Math.Max(count, s.Values.Count);
            foreach (double v in s.Values) { min = Math.Min(min, v); max = Math.Max(max, v); }
        }
        if (count == 0 || min == double.MaxValue) return;
        if (Math.Abs(max - min) < 0.0001) { min -= 1; max += 1; }
        double pad = (max - min) * 0.15;
        min -= pad; max += pad;
        Rectangle r = new Rectangle(48, 24, Math.Max(20, Width - 72), Math.Max(20, Height - 64));
        using (Pen axis = new Pen(Color.LightGray))
        {
            g.DrawLine(axis, r.Left, r.Top, r.Left, r.Bottom);
            g.DrawLine(axis, r.Left, r.Bottom, r.Right, r.Bottom);
        }
        using (Pen grid = new Pen(Color.FromArgb(235, 238, 242)))
        {
            for (int i = 0; i <= 4; i++)
            {
                int y = r.Top + r.Height * i / 4;
                g.DrawLine(grid, r.Left, y, r.Right, y);
                double val = max - (max - min) * i / 4;
                TextRenderer.DrawText(g, val.ToString("0.##") + Unit, Kit.UiFont, new Point(3, y - 9), Color.DimGray);
            }
        }
        int lx = 58;
        foreach (ChartSeries s in Series)
        {
            if (s.Values == null || s.Values.Count == 0) continue;
            using (Pen p = new Pen(s.Color, 2f))
            {
                PointF[] pts = new PointF[s.Values.Count];
                for (int i = 0; i < pts.Length; i++)
                {
                    double x = s.Values.Count == 1 ? r.Left + r.Width / 2.0 : r.Left + (double)r.Width * i / (s.Values.Count - 1);
                    double y = r.Bottom - (double)r.Height * (s.Values[i] - min) / (max - min);
                    pts[i] = new PointF((float)x, (float)y);
                }
                if (pts.Length > 1) g.DrawLines(p, pts);
                foreach (PointF pt in pts)
                {
                    g.FillEllipse(new SolidBrush(s.Color), pt.X - 3, pt.Y - 3, 6, 6);
                    g.DrawEllipse(p, pt.X - 3, pt.Y - 3, 6, 6);
                }
            }
            using (SolidBrush b = new SolidBrush(s.Color)) g.FillRectangle(b, lx, 5, 14, 4);
            TextRenderer.DrawText(g, s.Name, Kit.UiFont, new Point(lx + 19, 0), s.Color);
            lx += 25 + TextRenderer.MeasureText(s.Name, Kit.UiFont).Width;
        }
        if (!designed) designed = true;
    }
}

public sealed class BarPanel : Panel
{
    public List<string> Labels = new List<string>();
    public List<double> Values = new List<double>();
    public Color BarColor = Color.SteelBlue;
    public string Unit = "";

    public BarPanel()
    {
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        this.BackColor = Color.White;
        this.BorderStyle = BorderStyle.FixedSingle;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);
        if (Values == null || Values.Count == 0)
        {
            TextRenderer.DrawText(g, "暂无周睡眠数据", Kit.UiFont, new Point(12, 12), Color.Gray);
            return;
        }
        double max = 0.01;
        foreach (double v in Values) max = Math.Max(max, v);
        Rectangle r = new Rectangle(42, 22, Width - 64, Height - 58);
        using (Pen p = new Pen(Color.LightGray))
        {
            g.DrawLine(p, r.Left, r.Top, r.Left, r.Bottom);
            g.DrawLine(p, r.Left, r.Bottom, r.Right, r.Bottom);
            for (int i = 0; i <= 3; i++)
            {
                int y = r.Top + r.Height * i / 3;
                g.DrawLine(new Pen(Color.FromArgb(238, 241, 244)), r.Left, y, r.Right, y);
                TextRenderer.DrawText(g, (max * (3 - i) / 3).ToString("0.0") + Unit, Kit.UiFont, new Point(2, y - 8), Color.DimGray);
            }
        }
        float slot = (float)r.Width / Values.Count;
        float bw = Math.Max(6, slot * 0.58f);
        for (int i = 0; i < Values.Count; i++)
        {
            float h = (float)(Values[i] / max * r.Height);
            float x = r.Left + slot * i + (slot - bw) / 2;
            float y = r.Bottom - h;
            g.FillRectangle(new SolidBrush(BarColor), x, y, bw, h);
            TextRenderer.DrawText(g, Values[i].ToString("0.0"), Kit.UiFont, new Point((int)x - 4, (int)y - 18), Color.DarkSlateGray);
            string lab = i < Labels.Count ? Labels[i] : "";
            TextRenderer.DrawText(g, lab, Kit.UiFont, new Point((int)x - 8, r.Bottom + 7), Color.DimGray);
        }
    }
}
