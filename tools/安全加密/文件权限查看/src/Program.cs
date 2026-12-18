using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace FileAclViewer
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
            MessageBox.Show("读取失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "文件权限查看", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class AclRow
    {
        public  string Account { get; set; }
        public  string Rights { get; set; }
        public  string Allow { get; set; }
        public  string Inherited { get; set; }
        public  string Flags { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly TextBox path = new TextBox();
        private readonly DataGridView table = new DataGridView();
        private readonly Label info = new Label();
        private readonly Label error = new Label();
        private string currentPath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "文件权限查看"; ClientSize = new Size(980, 650);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(800, 520);
            BackColor = Color.FromArgb(247, 249, 252);
            var title = new Label { Text = "文件权限查看", AutoSize = true, Location = new Point(24, 18), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var hint = new Label { Text = "只读查看 NTFS ACL，不提供任何修改权限功能，避免误操作。", AutoSize = true, Location = new Point(25, 52), ForeColor = Color.FromArgb(85, 95, 110) };
            Controls.Add(title); Controls.Add(hint);
            var label = new Label { Text = "文件/文件夹", Location = new Point(25, 96), AutoSize = true };
            path.Location = new Point(112, 90); path.Width = 530; path.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; Controls.Add(label); Controls.Add(path);
            var file = MakeButton("选择文件", 665, 87, 95, 36); file.Click += ChooseFile;
            var folder = MakeButton("选择文件夹", 775, 87, 110, 36); folder.Click += ChooseFolder;
            var load = MakeButton("读取 ACL", 900, 87, 85, 36); load.Click += LoadAcl;
            path.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; LoadAcl(s, e); } };
            AllowDrop = true; DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && f.Length > 0) { path.Text = f[0]; LoadAcl(s, e); } };

            info.Location = new Point(25, 138); info.Size = new Size(960, 42); info.Text = "请选择文件或文件夹后读取权限。"; info.ForeColor = Color.FromArgb(30, 58, 95); Controls.Add(info);
            table.Location = new Point(25, 192); table.Size = new Size(960, 390); table.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            table.AutoGenerateColumns = false; table.ReadOnly = true; table.AllowUserToAddRows = false; table.Font = uiFont;
            table.SelectionMode = DataGridViewSelectionMode.FullRowSelect; table.RowHeadersVisible = false;
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "账户/安全主体", DataPropertyName = "Account", Width = 260 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "权限", DataPropertyName = "Rights", Width = 390 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "允许/拒绝", DataPropertyName = "Allow", Width = 100 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "是否继承", DataPropertyName = "Inherited", Width = 100 });
            table.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "传播标志", DataPropertyName = "Flags", Width = 100 });
            LayoutSafety.FillLastColumn(table);
            Controls.Add(table);
            var copy = MakeButton("复制权限报告", 25, 600, 150, 34); copy.Click += CopyReport;
            var export = MakeButton("导出 TXT", 190, 600, 120, 34); export.Click += ExportReport;
            error.AutoSize = true; error.ForeColor = Color.Red; error.Location = new Point(340, 608); Controls.Add(error);
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = uiFont, FlatStyle = FlatStyle.System }; Controls.Add(b); return b;
        }

        private void ChooseFile(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Title = "选择文件", CheckFileExists = true })
                if (dlg.ShowDialog(this) == DialogResult.OK) { path.Text = dlg.FileName; LoadAcl(sender, e); }
        }

        private void ChooseFolder(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog { Description = "选择文件夹", ShowNewFolderButton = false })
                if (dlg.ShowDialog(this) == DialogResult.OK) { path.Text = dlg.SelectedPath; LoadAcl(sender, e); }
        }

        private void LoadAcl(object sender, EventArgs e)
        {
            error.Text = "";
            string target = path.Text.Trim().Trim('"');
            if (target.Length == 0) { error.Text = "请先输入或选择文件/文件夹路径。"; path.BackColor = Color.MistyRose; return; }
            path.BackColor = Color.White;
            try
            {
                bool isDir = Directory.Exists(target);
                if (!isDir && !File.Exists(target)) { error.Text = "路径不存在，或不是可访问的本地文件/文件夹。"; return; }
                FileSystemSecurity security = isDir ? (FileSystemSecurity)Directory.GetAccessControl(target, AccessControlSections.Access | AccessControlSections.Owner | AccessControlSections.Group) : (FileSystemSecurity)File.GetAccessControl(target, AccessControlSections.Access | AccessControlSections.Owner | AccessControlSections.Group);
                var rules = security.GetAccessRules(true, true, typeof(NTAccount)).Cast<FileSystemAccessRule>().ToList();
                var rows = rules.Select(rule => new AclRow {
                    Account = SafeAccount(rule.IdentityReference),
                    Rights = rule.FileSystemRights.ToString(),
                    Allow = rule.AccessControlType == AccessControlType.Allow ? "允许" : "拒绝",
                    Inherited = rule.IsInherited ? "是" : "否",
                    Flags = rule.PropagationFlags.ToString()
                }).OrderBy(x => x.Account).ToList();
                table.DataSource = rows;
                currentPath = target;
                info.Text = string.Format("{0}　｜　类型：{1}　｜　所有者：{2}　｜　ACL 条目：{3}", target, isDir ? "文件夹" : "文件", SafeAccount(security.GetOwner(typeof(SecurityIdentifier))), rows.Count);
                if (rows.Count == 0) error.Text = "未读取到显式 ACL 条目；该对象可能使用父级继承权限或当前账户无权读取。";
                else error.ForeColor = Color.DarkGreen; error.Text = "读取完成。本窗口仅显示信息，不会修改权限。";
            }
            catch (UnauthorizedAccessException) { error.ForeColor = Color.Red; error.Text = "当前账户无权读取该对象的 ACL。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "读取 ACL 失败：" + ex.Message; }
        }

        private static string SafeAccount(IdentityReference identity)
        {
            if (identity == null) return "未知";
            try { return identity.Translate(typeof(NTAccount)).Value; }
            catch { return identity.Value; }
        }

        private string BuildReport()
        {
            if (string.IsNullOrEmpty(currentPath)) return "";
            var sb = new StringBuilder();
            sb.AppendLine("文件权限（ACL）只读报告").AppendLine("路径：" + currentPath).AppendLine("读取时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).AppendLine(info.Text).AppendLine();
            sb.AppendLine("账户/安全主体\t权限\t允许/拒绝\t是否继承\t传播标志");
            var rows = table.DataSource as System.Collections.Generic.List<AclRow>;
            if (rows != null) foreach (var row in rows) sb.AppendLine(row.Account + "\t" + row.Rights + "\t" + row.Allow + "\t" + row.Inherited + "\t" + row.Flags);
            return sb.ToString();
        }

        private void CopyReport(object sender, EventArgs e)
        {
            string text = BuildReport();
            if (text.Length == 0) { error.Text = "请先读取一个文件或文件夹的 ACL。"; return; }
            try { Clipboard.SetText(text); error.ForeColor = Color.DarkGreen; error.Text = "权限报告已复制。"; }
            catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "复制失败：" + ex.Message; }
        }

        private void ExportReport(object sender, EventArgs e)
        {
            string text = BuildReport();
            if (text.Length == 0) { error.Text = "请先读取 ACL。"; return; }
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "ACL权限报告.txt" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dlg.FileName, text, new UTF8Encoding(true)); error.ForeColor = Color.DarkGreen; error.Text = "权限报告已导出。"; }
                catch (Exception ex) { error.ForeColor = Color.Red; error.Text = "导出失败：" + ex.Message; }
            }
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
