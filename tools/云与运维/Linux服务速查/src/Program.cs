using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GeekHubCheat
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("操作失败：" + e.Exception.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + ((Exception)e.ExceptionObject).Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal sealed class Entry
    {
        public  string Command { get; set; }
        public  string Description { get; set; }
        public string Example;
        public Entry(string command, string description, string example)
        {
            Command = command; Description = description; Example = example;
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly DataGridView grid = new DataGridView();
        private readonly TextBox search = new TextBox();
        private readonly TextBox detail = new TextBox();
        private readonly Label status = new Label();
        private readonly List<Entry> entries = CheatData.Entries;

        public MainForm()
        {
            // 从 exe 自身资源提取图标设为窗口图标（任务栏/标题栏）
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = CheatData.ToolName;
            Width = 1080; Height = 720; MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.WhiteSmoke;
            var title = new Label { Text = CheatData.ToolName, Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 17) };
            var hint = new Label { Text = "搜索命令、说明或示例；双击或选择记录后复制。", AutoSize = true, Location = new Point(20, 51), ForeColor = Color.FromArgb(80, 80, 80) };
            search.SetBounds(20, 82, 760, 29);
            var copy = new Button { Text = "复制选中", Location = new Point(792, 80), Size = new Size(105, 32) };
            var export = new Button { Text = "导出报告", Location = new Point(907, 80), Size = new Size(105, 32) };
            grid.SetBounds(20, 126, 1040, 310);
            grid.AutoGenerateColumns = false;
            grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true; grid.MultiSelect = false; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowHeadersVisible = false; grid.BackgroundColor = Color.White;
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "命令 / 配置", DataPropertyName = "Command", FillWeight = 34 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "说明", DataPropertyName = "Description", FillWeight = 66 });
            LayoutSafety.FillLastColumn(grid);
            detail.SetBounds(20, 452, 1040, 202); detail.Multiline = true; detail.ScrollBars = ScrollBars.Vertical;
            detail.ReadOnly = true; detail.BackColor = Color.FromArgb(248, 250, 252);
            status.SetBounds(20, 663, 1040, 22); status.ForeColor = Color.FromArgb(80, 80, 80);
            Controls.AddRange(new Control[] { title, hint, search, copy, export, grid, detail, status });
            search.TextChanged += delegate { Bind(); };
            grid.SelectionChanged += delegate { ShowDetail(); };
            grid.CellDoubleClick += delegate { CopySelected(); };
            copy.Click += delegate { CopySelected(); };
            export.Click += Export;
            Load += delegate { ApplyFont(); Bind(); };
            ApplyFont(); Bind();
        }

        private void ApplyFont()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            foreach (Control c in Controls) c.Font = c == Controls[0] ? c.Font : Font;
            grid.Font = Font; detail.Font = new Font("Consolas", 10F);
        }

        private void Bind()
        {
            string key = search.Text.Trim();
            var list = entries.Where(e => (e.Command + " " + e.Description + " " + e.Example).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            grid.DataSource = list;
            status.Text = string.Format("共 {0} 条内嵌资料，当前显示 {1} 条。", entries.Count, list.Count);
            if (list.Count == 0) detail.Text = "没有匹配的记录，请尝试其他关键词。";
        }

        private void ShowDetail()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null) return;
            var e = (Entry)grid.CurrentRow.DataBoundItem;
            detail.Text = "命令 / 配置\r\n" + e.Command + "\r\n\r\n说明\r\n" + e.Description + "\r\n\r\n示例\r\n" + e.Example;
        }

        private void CopySelected()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("请先选择一条记录。", "提示"); return;
            }
            var e = (Entry)grid.CurrentRow.DataBoundItem;
            Clipboard.SetText(e.Command + "\r\n" + e.Example);
            status.Text = "已复制：" + e.Command;
        }

        private void Export(object sender, EventArgs e)
        {
            string key = search.Text.Trim();
            var list = entries.Where(x => (x.Command + " " + x.Description + " " + x.Example).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (list.Count == 0) { MessageBox.Show("当前没有可导出的记录。", "提示"); return; }
            using (var dialog = new SaveFileDialog { Filter = "文本报告 (*.txt)|*.txt", FileName = CheatData.ToolName + "速查报告.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine(CheatData.ToolName + "速查报告");
                    sb.AppendLine("导出时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("记录数：" + list.Count); sb.AppendLine();
                    for (int i = 0; i < list.Count; i++)
                    {
                        var x = list[i];
                        sb.AppendLine((i + 1) + ". " + x.Command);
                        sb.AppendLine("说明：" + x.Description);
                        sb.AppendLine("示例：" + x.Example); sb.AppendLine();
                    }
                    File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                    status.Text = "报告已导出：" + dialog.FileName;
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }
}
