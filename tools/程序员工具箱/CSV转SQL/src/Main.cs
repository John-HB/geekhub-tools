using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("发生错误：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("发生未处理异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    TextBox txtCsv, txtTable, txtCols, txtOut;
    CheckBox chkTrans;
    Label lblErr;
    Button btnGen, btnCopy, btnSave;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "CSV转SQL";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(820, 660);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "粘贴 CSV（首行为表头）：", Left = 12, Top = 10, Width = 200, AutoSize = true };
        txtCsv = new TextBox { Left = 12, Top = 32, Width = 560, Height = 180, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 10F), AcceptsReturn = true };

        var l2 = new Label { Text = "表名：", Left = 584, Top = 34, Width = 60, AutoSize = true };
        txtTable = new TextBox { Left = 640, Top = 30, Width = 150, Text = "my_table" };
        var l3 = new Label { Text = "列名（逗号分隔，留空用首行）：", Left = 584, Top = 66, Width = 220, AutoSize = true };
        txtCols = new TextBox { Left = 584, Top = 88, Width = 210, Height = 120, Multiline = true };
        chkTrans = new CheckBox { Left = 584, Top = 214, Width = 220, Text = "每500行包裹 BEGIN/COMMIT", Checked = true };

        lblErr = new Label { Left = 12, Top = 216, Width = 560, ForeColor = Color.Red };
        btnGen = new Button { Text = "生成 SQL", Left = 12, Top = 240, Width = 100, Height = 30 };
        btnCopy = new Button { Text = "复制结果", Left = 120, Top = 240, Width = 100, Height = 30 };
        btnSave = new Button { Text = "保存 .sql", Left = 228, Top = 240, Width = 100, Height = 30 };

        txtOut = new TextBox { Left = 12, Top = 280, Width = 784, Height = 350, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 10F) };

        btnGen.Click += (s, e) => Generate();
        btnCopy.Click += (s, e) => { if (txtOut.Text.Length > 0) try { Clipboard.SetText(txtOut.Text); } catch { } };
        btnSave.Click += (s, e) => Save();

        Controls.AddRange(new Control[] { l1, txtCsv, l2, txtTable, l3, txtCols, chkTrans, lblErr, btnGen, btnCopy, btnSave, txtOut });
        txtCsv.Text = "id,name,price,created\r\n1,苹果,5.5,2024-01-01\r\n2,香蕉,3.2,2024-01-02\r\n3,橙子,,2024-01-03";
    }

    // 手写CSV解析：支持双引号包裹与 "" 转义
    List<List<string>> ParseCsv(string csv)
    {
        var rows = new List<List<string>>();
        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuotes = false;
        csv = csv.Replace("\r\n", "\n");
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
            }
            else if (c == '"' && field.Length == 0) inQuotes = true;
            else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\n') { row.Add(field.ToString()); field.Clear(); rows.Add(row); row = new List<string>(); }
            else field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }

    string EscapeSql(string v)
    {
        return "'" + v.Replace("'", "''") + "'";
    }

    // 类型猜测：数字不加引号，其余加引号转义
    string ToSqlValue(string v)
    {
        if (v == null || v.Length == 0) return "NULL";
        double d;
        if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d)) return v;
        long l;
        if (long.TryParse(v, out l)) return v;
        return EscapeSql(v);
    }

    void Generate()
    {
        lblErr.Text = "";
        string table = txtTable.Text.Trim();
        if (table.Length == 0) { lblErr.Text = "请输入表名"; return; }
        if (table.Contains("'") || table.Contains(";") || table.Contains(" ") || table.Contains("--")) { lblErr.Text = "表名包含非法字符"; return; }
        var rows = ParseCsv(txtCsv.Text);
        if (rows.Count < 2) { lblErr.Text = "CSV 至少需要表头与一行数据"; return; }

        // 列名
        List<string> cols;
        string custom = txtCols.Text.Trim();
        if (custom.Length > 0)
        {
            cols = new List<string>(custom.Split(new char[] { ',', '，' }));
            for (int i = 0; i < cols.Count; i++) cols[i] = cols[i].Trim();
        }
        else cols = rows[0];

        if (cols.Count == 0) { lblErr.Text = "列名为空"; return; }
        // 列名合法性检查
        foreach (var c in cols)
            if (c.Length == 0 || c.Contains("'") || c.Contains(";")) { lblErr.Text = "列名「" + c + "」非法"; return; }

        var sb = new StringBuilder();
        int batchSize = 500, batchCount = 0, stmt = 0;
        foreach (var row in rows.GetRange(1, rows.Count - 1))
        {
            if (row.Count == 1 && row[0].Trim().Length == 0) continue; // 跳过空行
            if (batchCount == 0 && chkTrans.Checked) sb.AppendLine("BEGIN;");
            var vals = new List<string>();
            for (int i = 0; i < cols.Count; i++)
                vals.Add(i < row.Count ? ToSqlValue(row[i].Trim()) : "NULL");
            sb.Append("INSERT INTO ").Append(table).Append(" (").Append(string.Join(", ", cols)).Append(") VALUES (").Append(string.Join(", ", vals)).AppendLine(");");
            stmt++; batchCount++;
            if (batchCount >= batchSize && chkTrans.Checked) { sb.AppendLine("COMMIT;"); batchCount = 0; }
        }
        if (batchCount > 0 && chkTrans.Checked) sb.AppendLine("COMMIT;");
        txtOut.Text = sb.ToString();
        lblErr.Text = "";
        if (stmt == 0) lblErr.Text = "没有可生成的数据行";
        else Text = "CSV转SQL（生成 " + stmt + " 条 INSERT）";
    }

    void Save()
    {
        using (var dlg = new SaveFileDialog { Filter = "SQL 文件|*.sql|所有文件|*.*", FileName = txtTable.Text.Trim() + ".sql" })
        {
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try { File.WriteAllText(dlg.FileName, txtOut.Text, new UTF8Encoding(false)); Text = "CSV转SQL（已保存）"; }
                catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }
}
