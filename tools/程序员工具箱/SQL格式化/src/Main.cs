using System;
using System.Collections.Generic;
using System.Drawing;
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
    TextBox txtIn, txtOut;
    Button btnFmt, btnCopy;

    // 需要大写的主关键字
    static readonly HashSet<string> Upper = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "select", "from", "where", "group", "by", "having", "order", "limit", "offset", "union", "all",
        "join", "inner", "left", "right", "full", "outer", "cross", "on", "and", "or", "not", "in", "as",
        "distinct", "insert", "into", "values", "update", "set", "delete", "case", "when", "then", "else", "end",
        "asc", "desc", "between", "like", "is", "null", "exists"
    };
    // 子句起始关键字（换行）
    static readonly string[] ClauseStarts = { "FROM", "WHERE", "GROUP BY", "HAVING", "ORDER BY", "LIMIT", "OFFSET", "UNION", "UNION ALL", "INNER JOIN", "LEFT JOIN", "LEFT OUTER JOIN", "RIGHT JOIN", "RIGHT OUTER JOIN", "FULL JOIN", "FULL OUTER JOIN", "CROSS JOIN", "JOIN" };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "SQL格式化";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(780, 620);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "输入 SQL：", Left = 12, Top = 12, Width = 80, AutoSize = true };
        txtIn = new TextBox { Left = 12, Top = 34, Width = 744, Height = 200, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 10F), AcceptsReturn = true };
        btnFmt = new Button { Text = "格式化", Left = 12, Top = 242, Width = 100, Height = 30 };
        btnCopy = new Button { Text = "复制结果", Left = 120, Top = 242, Width = 100, Height = 30 };
        var l2 = new Label { Text = "格式化结果（不处理复杂子查询，括号内不做换行）：", Left = 232, Top = 249, Width = 420, AutoSize = true, ForeColor = Color.Gray };

        txtOut = new TextBox { Left = 12, Top = 280, Width = 744, Height = 320, Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, ReadOnly = true, BackColor = Color.White, Font = new Font("Consolas", 10F) };

        btnFmt.Click += (s, e) => Format();
        btnCopy.Click += (s, e) => { if (txtOut.Text.Length > 0) try { Clipboard.SetText(txtOut.Text); } catch { } };

        Controls.AddRange(new Control[] { l1, txtIn, btnFmt, btnCopy, l2, txtOut });
        txtIn.Text = "select id, name, sum(amount) from orders o inner join users u on o.uid=u.id where o.status = 1 and o.created_at > '2024-01-01' group by id, name order by sum(amount) desc limit 10";
    }

    void Format()
    {
        try
        {
            txtOut.Text = FormatSql(txtIn.Text);
        }
        catch (Exception ex)
        {
            txtOut.Text = "格式化失败：" + ex.Message;
        }
    }

    // 词法切分：字符串字面量作为整体保留
    List<string> Tokenize(string sql)
    {
        var tokens = new List<string>();
        var sb = new StringBuilder();
        bool inStr = false;
        for (int i = 0; i < sql.Length; i++)
        {
            char c = sql[i];
            if (inStr)
            {
                sb.Append(c);
                if (c == '\'')
                {
                    // '' 转义仍在字符串内
                    if (i + 1 < sql.Length && sql[i + 1] == '\'') { sb.Append('\''); i++; }
                    else { tokens.Add(sb.ToString()); sb.Clear(); inStr = false; }
                }
                continue;
            }
            if (c == '\'')
            {
                if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Clear(); }
                sb.Append(c); inStr = true;
                continue;
            }
            if (char.IsWhiteSpace(c) || c == ',' || c == '(' || c == ')' || c == ';')
            {
                if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Clear(); }
                if (!char.IsWhiteSpace(c)) tokens.Add(c.ToString());
                continue;
            }
            sb.Append(c);
        }
        if (sb.Length > 0) tokens.Add(sb.ToString());
        return tokens;
    }

    string FormatSql(string sql)
    {
        var tokens = Tokenize(sql);
        var outSb = new StringBuilder();
        int depth = 0;
        int curIndent = 0;      // 当前子句体内换行后的缩进
        bool inSelect = false;  // 是否处于 SELECT 列表（用于逗号换行）
        string prev = "";
        string line = "";

        void Append(string s) { line += s; }
        void NewLine(int indent)
        {
            if (line.Trim().Length > 0) outSb.AppendLine(line.TrimEnd());
            line = new string(' ', indent);
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            string t = tokens[i];
            if (t == "(") { depth++; Append(" ("); continue; }
            if (t == ")") { depth--; Append(" )"); continue; }
            if (t == ",")
            {
                // SELECT 列表深度0的逗号换行对齐
                if (inSelect && depth == 0) NewLine(curIndent);
                else Append(",");
                continue;
            }
            if (t == ";") { Append(";"); continue; }

            // 尝试按最长匹配识别子句关键字组（GROUP BY / LEFT OUTER JOIN / UNION ALL 等）
            string matchedClause = null; int matchedLen = 0;
            var probe = new StringBuilder();
            for (int j = 0; j < 4 && i + j < tokens.Count; j++)
            {
                string w = tokens[i + j];
                if (w.Length == 0 || !char.IsLetter(w[0])) break;
                if (j > 0) probe.Append(' ');
                probe.Append(w.ToUpperInvariant());
                string p = probe.ToString();
                foreach (var cs in ClauseStarts)
                    if (cs == p && (j + 1) > matchedLen) { matchedClause = p; matchedLen = j + 1; }
            }
            if (matchedClause != null)
            {
                NewLine(0);
                Append(matchedClause);
                i += matchedLen - 1;
                inSelect = false;
                continue;
            }

            string tu = t.ToUpperInvariant();
            if (tu == "SELECT")
            {
                NewLine(0);
                Append(tu);
                inSelect = true;
                curIndent = 2;
                continue;
            }
            if (tu == "SET" || tu == "VALUES" || tu == "INTO")
            {
                NewLine(0);
                Append(tu);
                inSelect = false;
                continue;
            }
            // 普通关键字大写
            Append(" " + (Upper.Contains(t) ? tu : t));
        }
        if (line.Trim().Length > 0) outSb.AppendLine(line.TrimEnd());
        return outSb.ToString().TrimEnd();
    }
}
