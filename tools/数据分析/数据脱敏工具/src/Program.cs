using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DataMask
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
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "数据脱敏工具", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class ColumnRule
    {
        public  string Column { get; set; }
        public  string Detected { get; set; }
        public  string Rule { get; set; }
        public  string Sample { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox input = new TextBox();
        private readonly DataGridView rules = new DataGridView();
        private readonly DataGridView preview = new DataGridView();
        private readonly NumericUpDown keepFirst = new NumericUpDown();
        private readonly NumericUpDown keepLast = new NumericUpDown();
        private readonly Label error = new Label();
        private readonly Label status = new Label();
        private List<string[]> source;
        private string[] headers;
        private char delimiter = ',';
        private bool updating;

        private static readonly string[] RuleNames = { "保留", "手机号", "身份证", "银行卡", "邮箱", "姓名", "地址", "自定义" };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "数据脱敏工具"; ClientSize = new Size(1080, 740);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(900, 620);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "数据脱敏工具", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "粘贴 CSV 或制表符表格，自动识别敏感列并打码；数据不保存、不上传。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            var inputLabel = new Label { Text = "原始数据（首行作为表头）", AutoSize = true, Location = new Point(25, 84) }; Controls.Add(inputLabel);
            input.Multiline = true; input.ScrollBars = ScrollBars.Both; input.Location = new Point(25, 108); input.Size = new Size(500, 185); input.Font = new Font("Consolas", 9F); input.AcceptsReturn = true; input.AcceptsTab = true; Controls.Add(input);
            var sample = MakeButton("填入示例", 25, 305, 100, 32); sample.Click += FillSample;
            var identify = MakeButton("识别列", 138, 305, 100, 32); identify.Click += Identify;
            var apply = MakeButton("执行脱敏", 251, 305, 110, 32); apply.Click += ApplyMask;
            var clear = MakeButton("清空", 374, 305, 80, 32); clear.Click += ClearAll;

            rules.Location = new Point(545, 108); rules.Size = new Size(510, 230); rules.Font = uiFont;
            rules.AutoGenerateColumns = false; rules.AllowUserToAddRows = false; rules.RowHeadersVisible = false;
            rules.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "列名", DataPropertyName = "Column", Width = 110 });
            rules.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "自动识别", DataPropertyName = "Detected", Width = 95 });
            rules.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = "处理规则（可修改）", DataPropertyName = "Rule", Width = 135, DataSource = RuleNames });
            rules.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "数据示例", DataPropertyName = "Sample", Width = 150 });
            Controls.Add(rules);
            var ruleLabel = new Label { Text = "自定义规则保留字符数", Location = new Point(545, 87), AutoSize = true }; Controls.Add(ruleLabel);
            var firstLabel = new Label { Text = "前", Location = new Point(733, 90), AutoSize = true }; Controls.Add(firstLabel);
            keepFirst.Location = new Point(755, 85); keepFirst.Width = 55; keepFirst.Maximum = 20; keepFirst.Value = 2; Controls.Add(keepFirst);
            var lastLabel = new Label { Text = "后", Location = new Point(824, 90), AutoSize = true }; Controls.Add(lastLabel);
            keepLast.Location = new Point(846, 85); keepLast.Width = 55; keepLast.Maximum = 20; keepLast.Value = 2; Controls.Add(keepLast);
            rules.CellValueChanged += (s, e) => { if (!updating && e.RowIndex >= 0 && e.ColumnIndex == 2) status.Text = "规则已修改，请点击“执行脱敏”更新预览。"; };

            var previewLabel = new Label { Text = "脱敏预览", AutoSize = true, Location = new Point(25, 352) }; Controls.Add(previewLabel);
            preview.Location = new Point(25, 378); preview.Size = new Size(1030, 265); preview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            preview.ReadOnly = true; preview.AllowUserToAddRows = false; preview.RowHeadersVisible = false; preview.Font = new Font("Microsoft YaHei UI", 9F);
            preview.ScrollBars = ScrollBars.Both; Controls.Add(preview);
            var export = MakeButton("导出 CSV", 25, 662, 120, 34); export.Click += Export;
            var copy = MakeButton("复制结果", 158, 662, 120, 34); copy.Click += CopyResult;
            status.Location = new Point(305, 672); status.AutoSize = true; status.ForeColor = Color.FromArgb(30, 58, 95); Controls.Add(status);
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(25, 710); Controls.Add(error);
            rules.DataSource = new List<ColumnRule>();
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private void FillSample(object sender, EventArgs e)
        {
            input.Text = "姓名,手机号,身份证号,银行卡号,邮箱,地址\r\n张三,13812345678,110101199001011234,6222020200123456789,zhangsan@example.com,北京市朝阳区建国路88号\r\n李四,13987654321,310101198505052345,6217000010123456789,lisi@example.com,上海市浦东新区世纪大道100号";
            error.Text = "";
        }

        private void ClearAll(object sender, EventArgs e)
        {
            input.Clear(); source = null; headers = null; rules.DataSource = new List<ColumnRule>(); preview.Columns.Clear(); preview.Rows.Clear();
            status.Text = ""; error.Text = "";
        }

        private void Identify(object sender, EventArgs e)
        {
            if (!ParseInput()) return;
            var list = new List<ColumnRule>();
            for (int c = 0; c < headers.Length; c++)
            {
                string sample = source.Where(r => c < r.Length && r[c].Trim().Length > 0).Select(r => r[c]).FirstOrDefault();
                if (sample == null) sample = "";
                string detected = Detect(headers[c], source.Skip(0).Select(r => c < r.Length ? r[c] : "").ToArray());
                string rule = detected == "普通文本" ? "保留" : detected;
                list.Add(new ColumnRule { Column = headers[c], Detected = detected, Rule = rule, Sample = Shorten(sample, 22) });
            }
            updating = true; rules.DataSource = list; updating = false;
            status.Text = string.Format("已识别 {0} 列、{1} 行数据；可在右侧修改每列规则。", headers.Length, source.Count);
        }

        private bool ParseInput()
        {
            error.Text = "";
            string text = input.Text.TrimStart('\uFEFF');
            if (text.Trim().Length == 0) { error.Text = "请先粘贴包含表头的数据。"; return false; }
            try
            {
                delimiter = DetectDelimiter(text);
                var rows = ParseTable(text, delimiter).Where(r => r.Any(v => v.Trim().Length > 0)).ToList();
                if (rows.Count < 2) { error.Text = "至少需要一行表头和一行数据。"; return false; }
                headers = rows[0].Select((h, i) => h.Trim().Length == 0 ? "列" + (i + 1) : h.Trim()).ToArray();
                source = rows.Skip(1).Select(r => EnforceLength(r, headers.Length)).ToList();
                return true;
            }
            catch (Exception ex) { error.Text = "表格解析失败：" + ex.Message; return false; }
        }

        private static string[] EnforceLength(string[] row, int length)
        {
            var result = new string[length]; Array.Copy(row, result, Math.Min(row.Length, length)); return result;
        }

        private void ApplyMask(object sender, EventArgs e)
        {
            if (!ParseInput()) return;
            var list = rules.DataSource as List<ColumnRule>;
            if (list == null || list.Count != headers.Length) { error.Text = "请先点击“识别列”，再执行脱敏。"; return; }
            try
            {
                var masked = new List<string[]>();
                long changed = 0;
                foreach (var row in source)
                {
                    var next = (string[])row.Clone();
                    for (int c = 0; c < headers.Length; c++)
                    {
                        string rule = list[c].Rule ?? "保留";
                        string value = MaskValue(row[c], rule, (int)keepFirst.Value, (int)keepLast.Value);
                        if (value != row[c]) changed++;
                        next[c] = value;
                    }
                    masked.Add(next);
                }
                preview.Columns.Clear(); preview.Rows.Clear();
                for (int c = 0; c < headers.Length; c++) preview.Columns.Add(headers[c], headers[c]);
            LayoutSafety.FillLastColumn(rules);
                foreach (var row in masked) preview.Rows.Add(row);
                preview.Tag = masked;
                status.Text = string.Format("脱敏完成：{0} 行 × {1} 列，共处理 {2} 个单元格。", masked.Count, headers.Length, changed);
            }
            catch (Exception ex) { error.Text = "脱敏失败：" + ex.Message; }
        }

        private static string Detect(string header, string[] values)
        {
            string h = header.ToLowerInvariant();
            if (h.Contains("手机") || h.Contains("电话") || h.Contains("mobile") || h.Contains("phone")) return "手机号";
            if (h.Contains("身份证") || h.Contains("证件") || h.Contains("idcard")) return "身份证";
            if (h.Contains("银行卡") || h.Contains("银行") || h.Contains("账号") || h.Contains("card")) return "银行卡";
            if (h.Contains("邮箱") || h.Contains("email") || h.Contains("mail")) return "邮箱";
            if (h.Contains("姓名") || h == "name" || h.Contains("客户名") || h.Contains("联系人")) return "姓名";
            if (h.Contains("地址") || h.Contains("住址") || h.Contains("address")) return "地址";
            var nonempty = values.Where(v => v.Trim().Length > 0).Take(30).ToArray();
            if (nonempty.Length == 0) return "普通文本";
            double phone = nonempty.Count(v => Regex.IsMatch(v.Trim(), @"^1[3-9]\d{9}$"));
            double id = nonempty.Count(v => Regex.IsMatch(v.Trim(), @"^\d{17}[\dXx]$"));
            double bank = nonempty.Count(v => Regex.IsMatch(v.Trim(), @"^\d{12,19}$"));
            double email = nonempty.Count(v => Regex.IsMatch(v.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
            if (email / nonempty.Length >= 0.7) return "邮箱";
            if (id / nonempty.Length >= 0.7) return "身份证";
            if (phone / nonempty.Length >= 0.7) return "手机号";
            if (bank / nonempty.Length >= 0.7) return "银行卡";
            return "普通文本";
        }

        private static string MaskValue(string value, string rule, int first, int last)
        {
            if (rule == "保留" || string.IsNullOrEmpty(value)) return value;
            value = value.Trim();
            if (rule == "手机号")
            {
                var m = Regex.Match(value, @"1[3-9]\d{9}"); return m.Success ? value.Substring(0, m.Index) + m.Value.Substring(0, 3) + "****" + m.Value.Substring(7) + value.Substring(m.Index + m.Length) : Generic(value, 3, 4);
            }
            if (rule == "身份证")
            {
                var m = Regex.Match(value, @"\d{17}[\dXx]"); return m.Success ? value.Substring(0, m.Index) + m.Value.Substring(0, 6) + "********" + m.Value.Substring(14) + value.Substring(m.Index + m.Length) : Generic(value, 1, 1);
            }
            if (rule == "银行卡")
            {
                string digits = Regex.Replace(value, @"\s", ""); int maskCount = Math.Max(4, digits.Length - first - last);
                return digits.Length > first + last ? digits.Substring(0, first) + new string('*', maskCount) + digits.Substring(digits.Length - last) : Generic(value, 1, 1);
            }
            if (rule == "邮箱")
            {
                var m = Regex.Match(value, @"([^@\s]{1})([^@\s]*)(@[^@\s]+\.[^@\s]+)");
                return m.Success ? value.Substring(0, m.Index) + m.Groups[1].Value + "***" + m.Groups[3].Value + value.Substring(m.Index + m.Length) : Generic(value, 1, 1);
            }
            if (rule == "姓名")
            {
                if (Regex.IsMatch(value, @"^[\u4e00-\u9fa5·]{2,4}$")) return value.Length == 2 ? value[0] + "*" : value[0] + new string('*', value.Length - 2) + value[value.Length - 1];
                return Generic(value, first, last);
            }
            if (rule == "地址") return Generic(value, Math.Min(6, value.Length), Math.Min(2, last));
            return Generic(value, first, last);
        }

        private static string Generic(string value, int first, int last)
        {
            if (value.Length <= first + last) return new string('*', value.Length);
            int middle = value.Length - first - last;
            return value.Substring(0, first) + new string('*', middle) + (last > 0 ? value.Substring(value.Length - last) : "");
        }

        private static string Shorten(string value, int max)
        {
            value = value.Replace("\r", " ").Replace("\n", " ").Trim(); return value.Length <= max ? value : value.Substring(0, max) + "…";
        }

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
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
            return rows;
        }

        private void Export(object sender, EventArgs e)
        {
            var masked = preview.Tag as List<string[]>;
            if (masked == null) { error.Text = "请先执行脱敏，再导出结果。"; return; }
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "脱敏结果.csv" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder(); sb.AppendLine(string.Join(",", headers.Select(Escape)));
                    foreach (var row in masked) sb.AppendLine(string.Join(",", row.Select(Escape)));
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true)); error.ForeColor = Color.DarkGreen; error.Text = "脱敏结果已导出。";
                }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导出失败：" + ex.Message; }
            }
        }

        private static string Escape(string value) { return "\"" + (value ?? "").Replace("\"", "\"\"") + "\""; }

        private void CopyResult(object sender, EventArgs e)
        {
            var masked = preview.Tag as List<string[]>;
            if (masked == null) { error.Text = "没有可复制的脱敏结果。"; return; }
            try
            {
                var sb = new StringBuilder(); sb.AppendLine(string.Join("\t", headers));
                foreach (var row in masked) sb.AppendLine(string.Join("\t", row.Select(v => (v ?? "").Replace("\t", " "))));
                Clipboard.SetText(sb.ToString()); error.ForeColor = Color.DarkGreen; error.Text = "脱敏结果已复制。";
            }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
