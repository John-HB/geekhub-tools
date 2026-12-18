using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CsvTool
{
    internal class MainForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly ComboBox cboDelimiter = new ComboBox();
        private readonly CheckBox chkAutoDetect = new CheckBox();
        private readonly ComboBox cboOpenEncoding = new ComboBox();
        private readonly ComboBox cboSaveEncoding = new ComboBox();
        private readonly CheckBox chkLimitRows = new CheckBox();
        private readonly NumericUpDown numLimitRows = new NumericUpDown();
        private readonly Button btnOpen = new Button();
        private readonly Button btnSave = new Button();
        private readonly Button btnAddRow = new Button();
        private readonly Button btnDelRow = new Button();
        private readonly StatusStrip status = new StatusStrip();
        private readonly ToolStripStatusLabel lblStatus = new ToolStripStatusLabel("就绪");
        private string currentEncodingName = "-";

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "CSV 表格工具";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 520);
            Size = new Size(980, 640);

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8, 6, 8, 6),
                AutoSize = true,
                WrapContents = false
            };

            btnOpen.Text = "打开 CSV";
            btnOpen.AutoSize = true;
            btnOpen.Click += OnOpen;
            btnSave.Text = "另存 CSV";
            btnSave.AutoSize = true;
            btnSave.Click += OnSave;
            btnAddRow.Text = "添加行";
            btnAddRow.AutoSize = true;
            btnAddRow.Click += OnAddRow;
            btnDelRow.Text = "删除选中行";
            btnDelRow.AutoSize = true;
            btnDelRow.Click += OnDelRow;

            cboDelimiter.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDelimiter.Items.AddRange(new object[] { "逗号 (,)", "分号 (;)", "Tab" });
            cboDelimiter.SelectedIndex = 0;
            cboDelimiter.Width = 90;
            chkAutoDetect.Text = "自动探测分隔符";
            chkAutoDetect.AutoSize = true;
            cboOpenEncoding.DropDownStyle = ComboBoxStyle.DropDownList;
            cboOpenEncoding.Items.AddRange(new object[] { "打开编码:自动", "打开编码:UTF-8", "打开编码:GBK" });
            cboOpenEncoding.SelectedIndex = 0;
            cboOpenEncoding.Width = 130;
            cboSaveEncoding.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSaveEncoding.Items.AddRange(new object[] { "保存编码:UTF-8", "保存编码:UTF-8 BOM", "保存编码:GBK" });
            cboSaveEncoding.SelectedIndex = 0;
            cboSaveEncoding.Width = 140;
            chkLimitRows.Text = "只加载前";
            chkLimitRows.AutoSize = true;
            numLimitRows.Minimum = 1;
            numLimitRows.Maximum = 1000000;
            numLimitRows.Value = 1000;
            numLimitRows.Width = 70;

            top.Controls.Add(btnOpen);
            top.Controls.Add(new Label { Text = "分隔符:", AutoSize = true, Padding = new Padding(8, 6, 2, 0) });
            top.Controls.Add(cboDelimiter);
            top.Controls.Add(chkAutoDetect);
            top.Controls.Add(cboOpenEncoding);
            top.Controls.Add(cboSaveEncoding);
            top.Controls.Add(chkLimitRows);
            top.Controls.Add(numLimitRows);
            top.Controls.Add(new Label { Text = "行", AutoSize = true, Padding = new Padding(0, 6, 8, 0) });
            top.Controls.Add(btnSave);
            top.Controls.Add(btnAddRow);
            top.Controls.Add(btnDelRow);

            grid.Dock = DockStyle.Fill;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;

            status.Items.Add(lblStatus);

            Controls.Add(grid);
            Controls.Add(top);
            Controls.Add(status);
        }

        // ---------- 打开 ----------
        private void OnOpen(object sender, EventArgs e)
        {
            string path;
            using (var dlg = new OpenFileDialog
            {
                Title = "打开 CSV 文件",
                Filter = "CSV 文件|*.csv;*.tsv|所有文件|*.*"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }

            try
            {
                var fi = new FileInfo(path);
                int limit = 0; // 0 = 不限制
                if (fi.Length > 20L * 1024 * 1024)
                {
                    var r = MessageBox.Show(
                        string.Format("文件约 {0:F1} MB，全部加载可能缓慢并占用大量内存。\n\n是 = 只读加载前 1000 行\n否 = 加载全部\n取消 = 放弃",
                            fi.Length / 1024.0 / 1024.0),
                        "大文件警告", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                    if (r == DialogResult.Cancel) return;
                    if (r == DialogResult.Yes) limit = 1000;
                }
                else if (chkLimitRows.Checked)
                {
                    limit = (int)numLimitRows.Value;
                }

                string text = ReadTextFile(path);
                char delim;
                if (chkAutoDetect.Checked)
                    delim = DetectDelimiter(text);
                else
                    delim = CurrentDelimiter();
                currentEncodingName = lastEncodingName;

                var rows = ParseCsv(text, delim);
                if (limit > 0 && rows.Count > limit)
                {
                    rows = rows.GetRange(0, limit);
                }
                BindGrid(rows, delim, limit > 0);
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开文件失败：\n" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string lastEncodingName = "自动";

        private string ReadTextFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int encIdx = cboOpenEncoding.SelectedIndex;

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                lastEncodingName = "UTF-8 (BOM)";
            else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                lastEncodingName = "Unicode LE";
            else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                lastEncodingName = "Unicode BE";
            else if (encIdx == 1) { lastEncodingName = "UTF-8"; }
            else if (encIdx == 2) { lastEncodingName = "GBK"; }
            else
            {
                lastEncodingName = "自动→?"; // 先占位，按试解码结果回填
            }

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

            if (encIdx == 2) return Encoding.GetEncoding(936).GetString(bytes);
            if (encIdx == 1) return new UTF8Encoding(false).GetString(bytes);

            try
            {
                string t = new UTF8Encoding(false, true).GetString(bytes);
                lastEncodingName = "自动→UTF-8";
                return t;
            }
            catch (DecoderFallbackException)
            {
                lastEncodingName = "自动→GBK";
                return Encoding.GetEncoding(936).GetString(bytes);
            }
        }

        private char CurrentDelimiter()
        {
            switch (cboDelimiter.SelectedIndex)
            {
                case 1: return ';';
                case 2: return '\t';
                default: return ',';
            }
        }

        // 在前 64K 字符里统计三种分隔符出现次数，取最多者
        private static char DetectDelimiter(string text)
        {
            if (text.Length > 65536) text = text.Substring(0, 65536);
            int comma = 0, semi = 0, tab = 0;
            foreach (char c in text)
            {
                if (c == ',') comma++;
                else if (c == ';') semi++;
                else if (c == '\t') tab++;
            }
            if (tab >= comma && tab >= semi && tab > 0) return '\t';
            if (semi >= comma && semi > 0) return ';';
            return ',';
        }

        // ---------- RFC4180 解析 ----------
        private static List<List<string>> ParseCsv(string text, char delim)
        {
            var rows = new List<List<string>>();
            var cur = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            bool rowHasField = false;
            int n = text.Length;

            void EndField() { cur.Add(sb.ToString()); sb.Clear(); }
            void EndRow()
            {
                EndField();
                rows.Add(cur);
                cur = new List<string>();
                rowHasField = false;
            }

            for (int i = 0; i < n; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < n && text[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(c);
                }
                else if (c == '"' && sb.Length == 0)
                {
                    inQuotes = true;
                    rowHasField = true;
                }
                else if (c == delim)
                {
                    EndField();
                    rowHasField = true;
                }
                else if (c == '\r')
                {
                    if (i + 1 < n && text[i + 1] == '\n') i++;
                    EndRow();
                }
                else if (c == '\n')
                {
                    EndRow();
                }
                else
                {
                    sb.Append(c);
                    rowHasField = true;
                }
            }
            if (rowHasField || sb.Length > 0 || cur.Count > 0) EndRow(); // 末行无换行符
            return rows;
        }

        // ---------- RFC4180 序列化 ----------
        private static string EscapeField(string field, char delim)
        {
            bool needQuote = field != null &&
                (field.IndexOf(delim) >= 0 || field.IndexOf('"') >= 0 ||
                 field.IndexOf('\n') >= 0 || field.IndexOf('\r') >= 0);
            if (!needQuote) return field ?? "";
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }

        private List<List<string>> CollectGrid()
        {
            var rows = new List<List<string>>();
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.IsNewRow) continue;
                var row = new List<string>();
                foreach (DataGridViewCell c in r.Cells)
                    row.Add(c.Value == null ? "" : c.Value.ToString());
                rows.Add(row);
            }
            return rows;
        }

        private void BindGrid(List<List<string>> rows, char delim, bool readOnly)
        {
            grid.SuspendLayout();
            grid.Columns.Clear();
            grid.Rows.Clear();

            int maxCols = 0;
            foreach (var r in rows) if (r.Count > maxCols) maxCols = r.Count;
            if (maxCols == 0) maxCols = 1;

            // 用第一行做表头，列数不足时补“列N”
            int headerCount = rows.Count > 0 ? rows[0].Count : 0;
            for (int c = 0; c < maxCols; c++)
            {
                string name = c < headerCount && !string.IsNullOrWhiteSpace(rows[0][c])
                    ? rows[0][c] : "列" + (c + 1);
                grid.Columns.Add("c" + c, name);
            }

            int startRow = rows.Count > 0 ? 1 : 0; // 第一行已作表头
            for (int r = startRow; r < rows.Count; r++)
            {
                var src = rows[r];
                var cells = new string[maxCols];
                for (int c = 0; c < maxCols; c++)
                    cells[c] = c < src.Count ? src[c] : "";
                grid.Rows.Add(cells);
            }
            grid.ReadOnly = readOnly;
            grid.ResumeLayout();

            lblStatus.Text = string.Format("行数: {0}   列数: {1}   编码: {2}   分隔符: {3}{4}",
                grid.Rows.Count, grid.Columns.Count, currentEncodingName, DescribeDelimiter(delim),
                readOnly ? "   （只读模式）" : "   （可编辑）");
        }

        private static string DescribeDelimiter(char d)
        {
            return d == ';' ? ";" : d == '\t' ? "Tab" : ",";
        }

        // ---------- 编辑操作 ----------
        private void OnAddRow(object sender, EventArgs e)
        {
            try
            {
                var cells = new object[grid.Columns.Count];
                for (int i = 0; i < cells.Length; i++) cells[i] = "";
                grid.Rows.Add(cells);
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("添加行失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnDelRow(object sender, EventArgs e)
        {
            try
            {
                if (grid.SelectedRows.Count == 0)
                {
                    MessageBox.Show("请先点击行首选中要删除的行。", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                foreach (DataGridViewRow r in grid.SelectedRows)
                    if (!r.IsNewRow) grid.Rows.Remove(r);
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("删除行失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateStatus()
        {
            lblStatus.Text = string.Format("行数: {0}   列数: {1}   编码: {2}   （网格可编辑，改动需另存）",
                grid.Rows.Count, grid.Columns.Count, currentEncodingName);
        }

        // ---------- 保存 ----------
        private void OnSave(object sender, EventArgs e)
        {
            try
            {
                var rows = CollectGrid();
                if (rows.Count == 0)
                {
                    MessageBox.Show("表格为空，无需保存。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var r = MessageBox.Show("确定将当前表格内容保存为 CSV 吗？", "保存确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                char delim = CurrentDelimiter();
                Encoding enc;
                string encName;
                switch (cboSaveEncoding.SelectedIndex)
                {
                    case 1: enc = new UTF8Encoding(true); encName = "UTF-8 (BOM)"; break;
                    case 2: enc = Encoding.GetEncoding(936); encName = "GBK"; break;
                    default: enc = new UTF8Encoding(false); encName = "UTF-8"; break;
                }

                string path;
                using (var dlg = new SaveFileDialog
                {
                    Title = "另存为 CSV",
                    Filter = "CSV 文件|*.csv|所有文件|*.*",
                    FileName = "未命名.csv"
                })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    path = dlg.FileName;
                }

                var sb = new StringBuilder();
                foreach (var row in rows)
                {
                    for (int i = 0; i < row.Count; i++)
                    {
                        if (i > 0) sb.Append(delim);
                        sb.Append(EscapeField(row[i], delim));
                    }
                    sb.Append("\r\n");
                }
                File.WriteAllText(path, sb.ToString(), enc);
                currentEncodingName = encName;
                UpdateStatus();
                lblStatus.Text = "已保存: " + path + "   " + lblStatus.Text;
            }
            catch (IOException ex)
            {
                MessageBox.Show("保存失败（文件可能被其他程序占用）：\n" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：\n" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
