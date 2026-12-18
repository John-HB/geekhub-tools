using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EbbinghausReview
{
    internal sealed class StudyItem
    {
        public string Name { get; set; }
        public DateTime FirstDate { get; set; }
        public override string ToString() { return Name; }
    }

    internal static class Program
    {
        public const string ToolName = "艾宾浩斯复习计划";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Color Accent = Color.FromArgb(76, 116, 217);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { }
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            if (ex == null) return;
            try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            catch { }
        }

        public static void Style(Control c)
        {
            c.Font = UiFont;
            c.ForeColor = Color.FromArgb(38, 46, 60);
        }

        public static Button MakeButton(string text, EventHandler action)
        {
            var b = new Button { Text = text, AutoSize = false, Height = 32, Padding = new Padding(8, 0, 8, 0), BackColor = Color.FromArgb(235, 241, 255), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(198, 211, 247);
            Style(b);
            if (action != null) b.Click += action;
            return b;
        }

        public static TextBox MakeText(string text, int width)
        {
            var t = new TextBox { Text = text, Width = width, Height = 27 };
            Style(t);
            return t;
        }

        public static string Escape(string s)
        {
            return (s ?? "").Replace("\"", "\"\"").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        public static string CsvCell(string s)
        {
            s = s ?? "";
            if (s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        public static string[] ParseCsv(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (c == ',' && !quoted) { result.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            result.Add(sb.ToString());
            return result.ToArray();
        }

        public static string DateText(DateTime d) { return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<StudyItem> items = new List<StudyItem>();
        private readonly TextBox txtName = new TextBox();
        private readonly DateTimePicker firstDate = new DateTimePicker();
        private readonly TextBox txtIntervals = new TextBox { Text = "1,2,4,7,15,30" };
        private readonly DateTimePicker planStart = new DateTimePicker();
        private readonly ListBox listItems = new ListBox();
        private readonly DataGridView gridTasks = new DataGridView();
        private readonly Label status = new Label();
        private List<TaskRow> generated = new List<TaskRow>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName;
            Width = 1080; Height = 720; MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(247, 249, 253);
            Program.Style(this);
            BuildUi();
            LoadData();
            try { Generate(); } catch { } // 启动阶段输入为默认值，失败时不打扰用户
            RefreshList();
        }

        private void BuildUi()
        {
            var title = new Label { Text = "艾宾浩斯复习计划", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent };
            var subtitle = new Label { Text = "在记忆衰减前复习，让每一次学习都留下更长久的印象", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(100, 111, 133) };
            Controls.Add(title); Controls.Add(subtitle);

            var top = new TableLayoutPanel { Location = new Point(24, 88), Width = 1032, Height = 92, ColumnCount = 1, RowCount = 3, AutoSize = false };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            var row1 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            row1.Controls.Add(new Label { Text = "内容名称", AutoSize = true, Margin = new Padding(3, 8, 8, 0), Width = 64 });
            txtName.Width = 280; row1.Controls.Add(txtName);
            row1.Controls.Add(new Label { Text = "首次学习日", AutoSize = true, Margin = new Padding(16, 8, 8, 0), Width = 75 });
            firstDate.Width = 128; firstDate.Format = DateTimePickerFormat.Custom; firstDate.CustomFormat = "yyyy-MM-dd"; firstDate.Value = DateTime.Today; Program.Style(firstDate); row1.Controls.Add(firstDate);
            row1.Controls.Add(Program.MakeButton("＋ 添加内容", AddItem));
            var row2 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            row2.Controls.Add(new Label { Text = "计划开始日", AutoSize = true, Margin = new Padding(3, 8, 8, 0), Width = 75 });
            planStart.Width = 128; planStart.Format = DateTimePickerFormat.Custom; planStart.CustomFormat = "yyyy-MM-dd"; planStart.Value = DateTime.Today; Program.Style(planStart); row2.Controls.Add(planStart);
            row2.Controls.Add(new Label { Text = "复习间隔（天）", AutoSize = true, Margin = new Padding(16, 8, 8, 0), Width = 100 });
            txtIntervals.Width = 240; Program.Style(txtIntervals); row2.Controls.Add(txtIntervals);
            row2.Controls.Add(Program.MakeButton("生成计划", (s, e) => Generate()));
            row2.Controls.Add(Program.MakeButton("导出文本", (s, e) => Export(false)));
            row2.Controls.Add(Program.MakeButton("导出 CSV", (s, e) => Export(true)));
            var row3 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            row3.Controls.Add(new Label { Text = "默认 1 / 2 / 4 / 7 / 15 / 30 天；可输入如 1,3,7,14,30", AutoSize = true, Margin = new Padding(3, 7, 12, 0), ForeColor = Color.FromArgb(110, 120, 140) });
            row3.Controls.Add(Program.MakeButton("删除选中", DeleteSelected));
            row3.Controls.Add(Program.MakeButton("清空全部", ClearAll));
            top.Controls.Add(row1, 0, 0); top.Controls.Add(row2, 0, 1); top.Controls.Add(row3, 0, 2);
            Controls.Add(top);

            listItems.Location = new Point(24, 200); listItems.Size = new Size(290, 430); listItems.IntegralHeight = false;
            listItems.BorderStyle = BorderStyle.FixedSingle; Program.Style(listItems);
            listItems.SelectedIndexChanged += (s, e) => status.Text = listItems.SelectedItem == null ? "共 " + items.Count + " 项内容" : "已选择：" + listItems.SelectedItem;
            Controls.Add(listItems);

            gridTasks.Location = new Point(330, 200); gridTasks.Size = new Size(726, 430);
            gridTasks.BackgroundColor = Color.White; gridTasks.BorderStyle = BorderStyle.FixedSingle; gridTasks.AllowUserToAddRows = false;
            gridTasks.AllowUserToDeleteRows = false; gridTasks.ReadOnly = true; gridTasks.RowHeadersVisible = false; gridTasks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridTasks.Columns.Add("Name", "学习内容"); gridTasks.Columns.Add("Round", "轮次"); gridTasks.Columns.Add("First", "首次学习"); gridTasks.Columns.Add("Due", "复习日期"); gridTasks.Columns.Add("State", "状态");
            LayoutSafety.FillLastColumn(gridTasks);
            gridTasks.Columns["Name"].FillWeight = 34; gridTasks.Columns["Round"].FillWeight = 10; gridTasks.Columns["First"].FillWeight = 18; gridTasks.Columns["Due"].FillWeight = 18; gridTasks.Columns["State"].FillWeight = 20;
            Program.Style(gridTasks);
            gridTasks.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                var row = generated[e.RowIndex];
                if (row.State == "已逾期") { e.CellStyle.BackColor = Color.FromArgb(255, 238, 238); e.CellStyle.ForeColor = Color.FromArgb(187, 54, 54); }
                else if (row.State == "今天复习") { e.CellStyle.BackColor = Color.FromArgb(231, 245, 235); e.CellStyle.ForeColor = Color.FromArgb(35, 125, 75); }
                else if (row.State == "已计划") { e.CellStyle.BackColor = Color.FromArgb(242, 246, 255); e.CellStyle.ForeColor = Color.FromArgb(74, 96, 151); }
            };
            Controls.Add(gridTasks);
            status.Location = new Point(24, 646); status.AutoSize = true; Program.Style(status); status.ForeColor = Color.FromArgb(100, 111, 133); Controls.Add(status);
            txtName.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { AddItem(s, e); e.Handled = true; e.SuppressKeyPress = true; } };
        }

        private void AddItem(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            if (name.Length == 0) { MessageBox.Show("请先输入学习内容名称。", Program.ToolName); txtName.Focus(); return; }
            items.Add(new StudyItem { Name = name, FirstDate = firstDate.Value.Date });
            txtName.Clear(); txtName.Focus(); SaveData(); RefreshList(); Generate();
        }

        private void DeleteSelected(object sender, EventArgs e)
        {
            int i = listItems.SelectedIndex;
            if (i < 0) { MessageBox.Show("请先选择要删除的内容。", Program.ToolName); return; }
            if (MessageBox.Show("确定删除“" + items[i].Name + "”及其复习计划吗？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            items.RemoveAt(i); SaveData(); RefreshList(); Generate();
        }

        private void ClearAll(object sender, EventArgs e)
        {
            if (items.Count == 0) return;
            if (MessageBox.Show("确定清空全部学习内容吗？此操作不可撤销。", "确认清空", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            items.Clear(); SaveData(); RefreshList(); Generate();
        }

        private void RefreshList()
        {
            listItems.Items.Clear();
            foreach (var item in items) listItems.Items.Add(item);
            status.Text = "共 " + items.Count + " 项内容";
        }

        private int[] GetIntervals()
        {
            string[] parts = txtIntervals.Text.Split(new[] { ',', '，', '/', ' ', ';', '；' }, StringSplitOptions.RemoveEmptyEntries);
            var values = new List<int>();
            foreach (string p in parts)
            {
                int n;
                if (!int.TryParse(p.Trim(), out n) || n <= 0 || n > 3650) throw new ArgumentException("复习间隔必须是 1～3650 之间的整数，并用逗号分隔。");
                values.Add(n);
            }
            if (values.Count == 0) throw new ArgumentException("请至少填写一个复习间隔。");
            return values.Distinct().OrderBy(x => x).ToArray();
        }

        private void Generate()
        {
            try
            {
                int[] intervals = GetIntervals();
                generated.Clear();
                foreach (var item in items)
                {
                    for (int i = 0; i < intervals.Length; i++)
                    {
                        DateTime due = item.FirstDate.AddDays(intervals[i]);
                        string state = due < planStart.Value.Date ? "已逾期" : due == planStart.Value.Date ? "今天复习" : "已计划";
                        generated.Add(new TaskRow { Name = item.Name, Round = i + 1, First = item.FirstDate, Due = due, State = state });
                    }
                }
                generated = generated.OrderBy(x => x.Due).ThenBy(x => x.Name).ToList();
                gridTasks.Rows.Clear();
                foreach (var row in generated)
                    gridTasks.Rows.Add(row.Name, row.Round, Program.DateText(row.First), Program.DateText(row.Due), row.State);
                status.Text = "共 " + generated.Count + " 个复习任务；状态以计划开始日为基准";
                SaveSettings();
            }
            catch (Exception ex) { status.Text = "复习间隔设置无效：" + ex.Message; } // 输入无效时行内提示，不弹窗打断
        }

        private void Export(bool csv)
        {
            if (generated.Count == 0) { MessageBox.Show("当前没有可导出的复习任务。", Program.ToolName); return; }
            using (var dialog = new SaveFileDialog { Filter = csv ? "CSV 文件|*.csv" : "文本文件|*.txt", FileName = "艾宾浩斯复习计划_" + DateTime.Today.ToString("yyyyMMdd") + (csv ? ".csv" : ".txt") })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    if (csv)
                    {
                        sb.AppendLine("学习内容,轮次,首次学习日,复习日期,状态");
                        foreach (var r in generated) sb.AppendLine(string.Join(",", Program.CsvCell(r.Name), r.Round, Program.DateText(r.First), Program.DateText(r.Due), Program.CsvCell(r.State)));
                    }
                    else
                    {
                        sb.AppendLine("艾宾浩斯复习计划");
                        sb.AppendLine("导出日期：" + DateTime.Now + "　计划开始日：" + Program.DateText(planStart.Value));
                        sb.AppendLine();
                        foreach (var r in generated) sb.AppendLine("□ " + Program.DateText(r.Due) + "　" + r.Name + "　第 " + r.Round + " 轮复习（" + r.State + "）");
                    }
                    File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
                    status.Text = "已导出：" + dialog.FileName;
                }
                catch (Exception ex) { Program.ShowError(ex); }
            }
        }

        private string ItemFile { get { return Path.Combine(Program.DataDir, "study_items.csv"); } }
        private string SettingsFile { get { return Path.Combine(Program.DataDir, "settings.txt"); } }

        private void SaveData()
        {
            var sb = new StringBuilder();
            foreach (var item in items) sb.AppendLine(Program.Escape(item.Name) + "\t" + Program.DateText(item.FirstDate));
            File.WriteAllText(ItemFile, sb.ToString(), new UTF8Encoding(true));
        }

        private void LoadData()
        {
            if (File.Exists(ItemFile))
            {
                foreach (string line in File.ReadAllLines(ItemFile, Encoding.UTF8))
                {
                    string[] p = line.Split('\t'); DateTime d;
                    if (p.Length >= 2 && DateTime.TryParseExact(p[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) items.Add(new StudyItem { Name = p[0], FirstDate = d });
                }
            }
            if (File.Exists(SettingsFile))
            {
                foreach (string line in File.ReadAllLines(SettingsFile, Encoding.UTF8))
                {
                    if (line.StartsWith("intervals=")) txtIntervals.Text = line.Substring(9);
                    if (line.StartsWith("start=")) { DateTime d; if (DateTime.TryParseExact(line.Substring(6), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) planStart.Value = d; }
                }
            }
        }

        private void SaveSettings()
        {
            File.WriteAllText(SettingsFile, "intervals=" + txtIntervals.Text.Trim() + Environment.NewLine + "start=" + Program.DateText(planStart.Value), new UTF8Encoding(true));
        }
    }

    internal sealed class TaskRow
    {
        public string Name { get; set; }
        public int Round { get; set; }
        public DateTime First { get; set; }
        public DateTime Due { get; set; }
        public string State { get; set; }
    }
}
