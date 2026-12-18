using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DataQuality
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "数据质量检查", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class QualityIssue
    {
        public  string Level { get; set; }
        public  string Category { get; set; }
        public  string Location { get; set; }
        public  string Detail { get; set; }
        public  string Suggestion { get; set; }
    }

    internal sealed class ColumnStat
    {
        public  string Column { get; set; }
        public  string Type { get; set; }
        public  int Empty { get; set; }
        public  string EmptyRate { get; set; }
        public  int Invalid { get; set; }
        public  string ValidRate { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox input = new TextBox();
        private readonly DataGridView columns = new DataGridView();
        private readonly DataGridView issues = new DataGridView();
        private readonly Label rowsLabel = new Label();
        private readonly Label colsLabel = new Label();
        private readonly Label blankLabel = new Label();
        private readonly Label duplicateLabel = new Label();
        private readonly Label invalidLabel = new Label();
        private readonly Label error = new Label();
        private List<QualityIssue> issueList;
        private List<ColumnStat> columnStats;
        private string reportText;
        private string sourceName = "粘贴数据";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "数据质量检查"; ClientSize = new Size(1080, 790);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(920, 660);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "数据质量检查", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "检查 CSV 的空值、重复行和邮箱/手机号/日期/数值格式，并导出问题报告。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            var inputTitle = new Label { Text = "CSV 数据（首行作为表头）", AutoSize = true, Location = new Point(25, 84) }; Controls.Add(inputTitle);
            input.Multiline = true; input.ScrollBars = ScrollBars.Both; input.Location = new Point(25, 108); input.Size = new Size(490, 205); input.Font = new Font("Consolas", 9F); input.AcceptsReturn = true; input.AcceptsTab = true; Controls.Add(input);

            var summary = new GroupBox { Text = "质量概览", Location = new Point(535, 90), Size = new Size(520, 225), Font = uiFont };
            rowsLabel.Location = new Point(20, 32); rowsLabel.AutoSize = true; rowsLabel.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            colsLabel.Location = new Point(260, 32); colsLabel.AutoSize = true; colsLabel.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            blankLabel.Location = new Point(20, 72); blankLabel.AutoSize = true; blankLabel.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            duplicateLabel.Location = new Point(260, 72); duplicateLabel.AutoSize = true; duplicateLabel.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            invalidLabel.Location = new Point(20, 112); invalidLabel.AutoSize = true; invalidLabel.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            var note = new Label { Text = "空值率 = 空白单元格 ÷ 全部数据单元格\n重复行 = 与前文完全相同的多余行数\n异常格式按列推断规则后逐格检查", Location = new Point(20, 151), Size = new Size(475, 55), ForeColor = Color.FromArgb(85, 95, 110) };
            summary.Controls.AddRange(new Control[] { rowsLabel, colsLabel, blankLabel, duplicateLabel, invalidLabel, note }); Controls.Add(summary);

            var sample = MakeButton("填入示例", 25, 325, 105, 34); sample.Click += FillSample;
            var check = MakeButton("开始检查", 143, 325, 115, 34); check.Click += Check;
            var import = MakeButton("导入 CSV", 271, 325, 115, 34); import.Click += Import;
            var clear = MakeButton("清空", 399, 325, 80, 34); clear.Click += ClearAll;

            var colTitle = new Label { Text = "列质量统计", AutoSize = true, Location = new Point(25, 374) }; Controls.Add(colTitle);
            columns.Location = new Point(25, 399); columns.Size = new Size(1030, 140); columns.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            columns.AutoGenerateColumns = false; columns.ReadOnly = true; columns.AllowUserToAddRows = false; columns.RowHeadersVisible = false; columns.Font = uiFont;
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "列名", DataPropertyName = "Column", Width = 210 });
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "推断类型", DataPropertyName = "Type", Width = 130 });
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "空值数", DataPropertyName = "Empty", Width = 100 });
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "空值率", DataPropertyName = "EmptyRate", Width = 100 });
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "异常数", DataPropertyName = "Invalid", Width = 100 });
            columns.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "有效率", DataPropertyName = "ValidRate", Width = 100 });
            Controls.Add(columns);

            var issueTitle = new Label { Text = "质量问题清单", AutoSize = true, Location = new Point(25, 553) }; Controls.Add(issueTitle);
            issues.Location = new Point(25, 578); issues.Size = new Size(1030, 150); issues.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            issues.AutoGenerateColumns = false; issues.ReadOnly = true; issues.AllowUserToAddRows = false; issues.RowHeadersVisible = false; issues.Font = uiFont;
            issues.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "级别", DataPropertyName = "Level", Width = 70 });
            issues.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "类别", DataPropertyName = "Category", Width = 100 });
            issues.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "位置", DataPropertyName = "Location", Width = 150 });
            issues.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "问题", DataPropertyName = "Detail", Width = 330 });
            issues.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "建议", DataPropertyName = "Suggestion", Width = 270 });
            LayoutSafety.FillLastColumn(issues);
            LayoutSafety.FillLastColumn(columns);
            Controls.Add(issues);

            var export = MakeButton("导出 TXT 报告", 25, 743, 150, 34); export.Click += Export;
            var copy = MakeButton("复制报告", 190, 743, 120, 34); copy.Click += CopyReport;
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(340, 752); Controls.Add(error);
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private void FillSample(object sender, EventArgs e)
        {
            input.Text = "姓名,手机号,邮箱,日期,金额\r\n张三,13812345678,zhang@example.com,2026-01-05,120.50\r\n李四,13987654321,lisi@example.com,2026-02-30,200\r\n张三,13812345678,zhang@example.com,2026-01-05,120.50\r\n王五,12345,bad-email,2026/03/12,\r\n赵六,13611112222,zhao@example.com,2026-04-01,abc";
            error.Text = "";
        }

        private void ClearAll(object sender, EventArgs e)
        {
            input.Clear(); columns.DataSource = null; issues.DataSource = null; reportText = "";
            rowsLabel.Text = colsLabel.Text = blankLabel.Text = duplicateLabel.Text = invalidLabel.Text = ""; error.Text = "";
        }

        private void Import(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|文本文件|*.txt|所有文件|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { input.Text = File.ReadAllText(dlg.FileName, Encoding.UTF8); sourceName = Path.GetFileName(dlg.FileName); error.Text = ""; }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "读取文件失败：" + ex.Message; }
            }
        }

        private void Check(object sender, EventArgs e)
        {
            error.Text = "";
            string text = input.Text.TrimStart('\uFEFF');
            if (text.Trim().Length == 0) { error.Text = "请先粘贴 CSV 数据或导入文件。"; return; }
            try
            {
                char delimiter = DetectDelimiter(text);
                var raw = ParseTable(text, delimiter).Where(r => r.Any(v => v.Trim().Length > 0)).ToList();
                if (raw.Count < 2) { error.Text = "至少需要表头和一行数据。"; return; }
                var headers = raw[0].Select((h, i) => h.Trim().Length == 0 ? "列" + (i + 1) : h.Trim()).ToArray();
                var issuesFound = new List<QualityIssue>();
                for (int i = 0; i < headers.Length; i++)
                    if (headers.Take(i).Contains(headers[i])) issuesFound.Add(new QualityIssue { Level = "警告", Category = "表头", Location = "第" + (i + 1) + "列", Detail = "表头重复：" + headers[i], Suggestion = "重命名重复表头，避免统计时混淆。" });
                var rows = new List<string[]>();
                for (int i = 1; i < raw.Count; i++)
                {
                    if (raw[i].Length != headers.Length) issuesFound.Add(new QualityIssue { Level = "警告", Category = "列数", Location = "数据行" + i, Detail = "该行有 " + raw[i].Length + " 列，表头有 " + headers.Length + " 列。", Suggestion = "补齐缺失列或删除多余分隔符。" });
                    rows.Add(EnforceLength(raw[i], headers.Length));
                }
                issueList = issuesFound;
                columnStats = new List<ColumnStat>();
                long totalBlank = 0; int totalInvalid = 0;
                for (int c = 0; c < headers.Length; c++)
                {
                    var values = rows.Select(r => r[c] ?? "").ToArray();
                    string type = InferType(headers[c], values);
                    int blank = values.Count(v => v.Trim().Length == 0); totalBlank += blank;
                    int invalid = 0;
                    for (int r = 0; r < values.Length; r++)
                    {
                        string value = values[r].Trim(); if (value.Length == 0) continue;
                        if (!IsValid(value, type))
                        {
                            invalid++;
                            AddIssue("错误", "异常格式", headers[c] + " / 数据行" + (r + 1), "值“" + Shorten(value, 50) + "”不符合" + type + "格式。", FormatSuggestion(type));
                        }
                    }
                    totalInvalid += invalid;
                    double blankRate = rows.Count == 0 ? 0 : blank * 100.0 / rows.Count;
                    double validRate = rows.Count == 0 ? 0 : (rows.Count - blank - invalid) * 100.0 / rows.Count;
                    columnStats.Add(new ColumnStat { Column = headers[c], Type = type, Empty = blank, EmptyRate = blankRate.ToString("0.0") + "%", Invalid = invalid, ValidRate = validRate.ToString("0.0") + "%" });
                    if (blank > 0) AddIssue(blankRate >= 20 ? "警告" : "提示", "空值", headers[c], "该列有 " + blank + " 个空值，空值率 " + blankRate.ToString("0.0") + "%。", blankRate >= 20 ? "优先补充或评估缺失原因。" : "确认空值是否符合业务含义。");
                }

                var seen = new Dictionary<string, int>(StringComparer.Ordinal); int duplicates = 0;
                for (int r = 0; r < rows.Count; r++)
                {
                    string key = string.Join("\u001F", rows[r]);
                    int first; if (seen.TryGetValue(key, out first)) { duplicates++; AddIssue("警告", "重复行", "数据行" + (r + 1), "与数据行" + (first + 1) + "完全相同。", "确认是否误重复录入，必要时去重。"); }
                    else seen[key] = r;
                }
                double overallBlank = rows.Count * headers.Length == 0 ? 0 : totalBlank * 100.0 / (rows.Count * headers.Length);
                rowsLabel.Text = "数据行数：" + rows.Count;
                colsLabel.Text = "列数：" + headers.Length;
                blankLabel.Text = string.Format("总空值率：{0:0.0}%", overallBlank);
                duplicateLabel.Text = "重复行：" + duplicates;
                invalidLabel.Text = "异常格式：" + totalInvalid;
                columns.DataSource = columnStats; issues.DataSource = issueList;
                reportText = BuildReport(headers, rows, delimiter, overallBlank, duplicates, totalInvalid);
                error.ForeColor = issueList.Count == 0 ? Color.DarkGreen : Color.FromArgb(150, 95, 0);
                error.Text = issueList.Count == 0 ? "检查完成，未发现明显质量问题。" : "检查完成，共发现 " + issueList.Count + " 个问题项（已按问题逐条列出）。";
            }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "检查失败：" + ex.Message; }
        }

        private void AddIssue(string level, string category, string location, string detail, string suggestion)
        {
            if (issueList.Count >= 5000) return;
            issueList.Add(new QualityIssue { Level = level, Category = category, Location = location, Detail = detail, Suggestion = suggestion });
        }

        private static string InferType(string header, string[] values)
        {
            string h = header.ToLowerInvariant();
            if (h.Contains("邮箱") || h.Contains("email") || h.Contains("mail")) return "邮箱";
            if (h.Contains("手机") || h.Contains("电话") || h.Contains("mobile") || h.Contains("phone")) return "手机号";
            if (h.Contains("日期") || h.Contains("时间") || h.Contains("date") || h.Contains("time")) return "日期";
            if (h.Contains("金额") || h.Contains("价格") || h.Contains("数量") || h.Contains("年龄") || h.Contains("数值") || h.Contains("amount") || h.Contains("number")) return "数值";
            var sample = values.Where(v => v.Trim().Length > 0).Take(40).ToArray(); if (sample.Length == 0) return "文本";
            if (sample.Count(v => IsValid(v, "邮箱")) >= sample.Length * 0.7) return "邮箱";
            if (sample.Count(v => IsValid(v, "手机号")) >= sample.Length * 0.7) return "手机号";
            if (sample.Count(v => IsValid(v, "日期")) >= sample.Length * 0.7) return "日期";
            if (sample.Count(v => IsValid(v, "数值")) >= sample.Length * 0.7) return "数值";
            return "文本";
        }

        private static bool IsValid(string value, string type)
        {
            if (type == "邮箱") return Regex.IsMatch(value, @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$");
            if (type == "手机号") return Regex.IsMatch(value, @"^(?:\+?86)?1[3-9]\d{9}$");
            if (type == "日期")
            {
                string[] formats = { "yyyy-MM-dd", "yyyy/M/d", "yyyy.MM.dd", "yyyy年M月d日", "MM/dd/yyyy", "dd/MM/yyyy" };
                DateTime date; return DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
            }
            if (type == "数值")
            {
                decimal number; return decimal.TryParse(value.Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out number);
            }
            return true;
        }

        private static string FormatSuggestion(string type)
        {
            if (type == "邮箱") return "检查 @、域名和拼写，例如 name@example.com。";
            if (type == "手机号") return "检查位数及号段，例如 13812345678。";
            if (type == "日期") return "建议统一为 yyyy-MM-dd，并检查真实日期。";
            if (type == "数值") return "移除货币符号或非数字字符，并统一小数点。";
            return "检查该字段的业务格式。";
        }

        private static string[] EnforceLength(string[] row, int length)
        {
            var result = new string[length]; Array.Copy(row, result, Math.Min(row.Length, length)); return result;
        }

        private static string Shorten(string value, int max) { value = value.Replace("\r", " ").Replace("\n", " ").Trim(); return value.Length <= max ? value : value.Substring(0, max) + "…"; }

        private char DetectDelimiter(string text)
        {
            int comma = 0, tab = 0; bool quote = false;
            foreach (char c in text)
            {
                if (c == '"') quote = !quote;
                else if (!quote && c == ',') comma++;
                else if (!quote && c == '\t') tab++;
                else if (!quote && c == '\n') break;
            }
            return tab > comma ? '\t' : ',';
        }

        private static List<string[]> ParseTable(string text, char delimiter)
        {
            var rows = new List<string[]>(); var row = new List<string>(); var field = new StringBuilder(); bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; } else quoted = false; }
                    else field.Append(c);
                }
                else if (c == '"' && field.Length == 0) quoted = true;
                else if (c == delimiter) { row.Add(field.ToString()); field.Clear(); }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); rows.Add(row.ToArray()); row = new List<string>(); field.Clear(); }
                else field.Append(c);
            }
            if (quoted) throw new InvalidDataException("发现未闭合的引号，请检查 CSV 字段。 ");
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
            return rows;
        }

        private string BuildReport(string[] headers, List<string[]> rows, char delimiter, double blankRate, int duplicates, int invalid)
        {
            var sb = new StringBuilder(); sb.AppendLine("数据质量检查报告").AppendLine("数据来源：" + sourceName).AppendLine("检查时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).AppendLine("分隔符：" + (delimiter == '\t' ? "制表符" : "逗号")).AppendLine();
            sb.AppendLine("一、总体统计"); sb.AppendLine("数据行数：" + rows.Count); sb.AppendLine("列数：" + headers.Length);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "总空值率：{0:0.0}%", blankRate)); sb.AppendLine("重复行数：" + duplicates); sb.AppendLine("异常格式数：" + invalid); sb.AppendLine("问题项数：" + issueList.Count); sb.AppendLine();
            sb.AppendLine("二、列质量统计"); sb.AppendLine("列名\t推断类型\t空值数\t空值率\t异常数\t有效率");
            foreach (var c in columnStats) sb.AppendLine(c.Column + "\t" + c.Type + "\t" + c.Empty + "\t" + c.EmptyRate + "\t" + c.Invalid + "\t" + c.ValidRate);
            sb.AppendLine(); sb.AppendLine("三、质量问题清单"); sb.AppendLine("级别\t类别\t位置\t问题\t建议");
            foreach (var x in issueList) sb.AppendLine(x.Level + "\t" + x.Category + "\t" + x.Location + "\t" + x.Detail.Replace("\t", " ") + "\t" + x.Suggestion);
            if (issueList.Count >= 5000) sb.AppendLine("提示：问题清单达到 5000 条显示上限，导出报告中的明细可能被截断。");
            return sb.ToString();
        }

        private void Export(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(reportText)) { error.Text = "请先开始检查，再导出报告。"; return; }
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "数据质量报告.txt" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, reportText, new UTF8Encoding(true)); error.ForeColor = Color.DarkGreen; error.Text = "质量报告已导出：" + dlg.FileName; }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导出失败：" + ex.Message; }
            }
        }

        private void CopyReport(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(reportText)) { error.Text = "请先开始检查。"; return; }
            try { Clipboard.SetText(reportText); error.ForeColor = Color.DarkGreen; error.Text = "质量报告已复制。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
