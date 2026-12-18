using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace BatchRename
{
    public class MainForm : Form
    {
        private readonly TextBox txtDir = new TextBox();
        private readonly Button btnBrowse = new Button();
        private readonly CheckBox chkRecursive = new CheckBox();
        private readonly TextBox txtExt = new TextBox();
        private readonly Button btnRefresh = new Button();

        private readonly TextBox txtPrefix = new TextBox();
        private readonly TextBox txtSuffix = new TextBox();
        private readonly TextBox txtFind = new TextBox();
        private readonly TextBox txtReplace = new TextBox();
        private readonly CheckBox chkSeq = new CheckBox();
        private readonly TextBox txtSeqBase = new TextBox();
        private readonly NumericUpDown numStart = new NumericUpDown();
        private readonly NumericUpDown numDigits = new NumericUpDown();
        private readonly TextBox txtNewExt = new TextBox();
        private readonly RadioButton rbCaseNone = new RadioButton();
        private readonly RadioButton rbCaseLower = new RadioButton();
        private readonly RadioButton rbCaseUpper = new RadioButton();

        private readonly ListView lv = new ListView();
        private readonly Button btnExecute = new Button();
        private readonly Label lblSummary = new Label();
        private readonly Timer debounce = new Timer();

        private readonly List<Item> items = new List<Item>();

        private class Item
        {
            public string FullPath;
            public string OldName;
            public string NewName;
            public bool Conflict;
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "批量重命名";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(856, 580);
            MinimumSize = new Size(780, 540);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", AutoSize = true, Location = new Point(12, 16) };
            txtDir.SetBounds(62, 13, 550, 23);
            btnBrowse.Text = "浏览...";
            btnBrowse.SetBounds(618, 12, 66, 25);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "选择要重命名文件的目录" })
                {
                    if (Directory.Exists(txtDir.Text)) fbd.SelectedPath = txtDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK) txtDir.Text = fbd.SelectedPath;
                }
            };
            chkRecursive.Text = "包含子目录";
            chkRecursive.SetBounds(692, 14, 120, 24);

            var lblExt = new Label { Text = "扩展名过滤（如 .jpg, .png，留空=全部）：", AutoSize = true, Location = new Point(12, 47) };
            txtExt.SetBounds(280, 44, 380, 23);
            btnRefresh.Text = "刷新预览";
            btnRefresh.SetBounds(692, 43, 110, 26);
            btnRefresh.Click += (s, e) => RefreshPreview();

            // 规则区
            var grp = new GroupBox { Text = "重命名规则（自上而下依次应用）" };
            grp.SetBounds(12, 74, 832, 146);

            AddLabel(grp, "添加前缀：", 10, 26);
            txtPrefix.SetBounds(88, 23, 140, 23);
            AddLabel(grp, "添加后缀：", 240, 26);
            txtSuffix.SetBounds(318, 23, 140, 23);
            AddLabel(grp, "查找：", 470, 26);
            txtFind.SetBounds(520, 23, 130, 23);
            AddLabel(grp, "替换为：", 655, 26);
            txtReplace.SetBounds(718, 23, 104, 23);

            chkSeq.Text = "序号命名";
            chkSeq.SetBounds(10, 55, 86, 24);
            AddLabel(grp, "基名：", 100, 59);
            txtSeqBase.SetBounds(150, 54, 90, 23);
            txtSeqBase.Text = "文件";
            AddLabel(grp, "起始：", 250, 59);
            numStart.SetBounds(300, 54, 56, 23);
            numStart.Minimum = 0;
            numStart.Maximum = 999999;
            numStart.Value = 1;
            AddLabel(grp, "位数：", 366, 59);
            numDigits.SetBounds(412, 54, 46, 23);
            numDigits.Minimum = 1;
            numDigits.Maximum = 10;
            numDigits.Value = 3;
            AddLabel(grp, "扩展名改为：", 470, 59);
            txtNewExt.SetBounds(560, 54, 90, 23);
            var hintExt = new Label { Text = "（留空不改扩展名）", AutoSize = true, ForeColor = Color.Gray, Location = new Point(656, 58) };
            grp.Controls.Add(hintExt);

            AddLabel(grp, "文件名大小写：", 10, 92);
            rbCaseNone.Text = "不变";
            rbCaseNone.SetBounds(110, 89, 56, 24);
            rbCaseNone.Checked = true;
            rbCaseLower.Text = "全部转小写";
            rbCaseLower.SetBounds(170, 89, 96, 24);
            rbCaseUpper.Text = "全部转大写";
            rbCaseUpper.SetBounds(270, 89, 96, 24);

            var hint = new Label
            {
                Text = "规则说明：序号命名会用“基名+编号”整体替换原主名；扩展名改为如填 jpg 表示 .jpg；各项留空表示不启用。",
                AutoSize = true,
                ForeColor = Color.Gray,
                Location = new Point(10, 120)
            };
            grp.Controls.Add(hint);
            grp.Controls.AddRange(new Control[]
            {
                txtPrefix, txtSuffix, txtFind, txtReplace, chkSeq, txtSeqBase, numStart, numDigits,
                txtNewExt, rbCaseNone, rbCaseLower, rbCaseUpper
            });

            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.HideSelection = false;
            lv.Columns.Add("原文件名", 300);
            lv.Columns.Add("新文件名", 300);
            lv.Columns.Add("状态", 210);
            lv.SetBounds(12, 228, 832, 300);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            btnExecute.Text = "执行重命名...";
            btnExecute.SetBounds(12, 540, 150, 30);
            btnExecute.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnExecute.Click += BtnExecute_Click;

            lblSummary.AutoSize = true;
            lblSummary.SetBounds(175, 548, 600, 18);
            lblSummary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblSummary.Text = "请选择目录";

            Controls.AddRange(new Control[]
            {
                lblDir, txtDir, btnBrowse, chkRecursive, lblExt, txtExt, btnRefresh,
                grp, lv, btnExecute, lblSummary
            });

            // 输入防抖后自动刷新预览
            debounce.Interval = 400;
            debounce.Tick += (s, e) => RefreshPreview();
            txtDir.TextChanged += (s, e) => SchedulePreview();
            txtExt.TextChanged += (s, e) => SchedulePreview();
            chkRecursive.CheckedChanged += (s, e) => SchedulePreview();
            txtPrefix.TextChanged += (s, e) => SchedulePreview();
            txtSuffix.TextChanged += (s, e) => SchedulePreview();
            txtFind.TextChanged += (s, e) => SchedulePreview();
            txtReplace.TextChanged += (s, e) => SchedulePreview();
            chkSeq.CheckedChanged += (s, e) => SchedulePreview();
            txtSeqBase.TextChanged += (s, e) => SchedulePreview();
            numStart.ValueChanged += (s, e) => SchedulePreview();
            numDigits.ValueChanged += (s, e) => SchedulePreview();
            txtNewExt.TextChanged += (s, e) => SchedulePreview();
            rbCaseNone.CheckedChanged += (s, e) => SchedulePreview();
            rbCaseLower.CheckedChanged += (s, e) => SchedulePreview();
            rbCaseUpper.CheckedChanged += (s, e) => SchedulePreview();
        }

        private static Label AddLabel(Control parent, string text, int x, int y)
        {
            var l = new Label { Text = text, AutoSize = true, Location = new Point(x, y) };
            parent.Controls.Add(l);
            return l;
        }

        private void SchedulePreview()
        {
            debounce.Stop();
            debounce.Start();
        }

        private static void CollectFiles(string dir, bool recursive, List<string> acc)
        {
            try
            {
                acc.AddRange(Directory.GetFiles(dir));
                if (recursive)
                    foreach (var sub in Directory.GetDirectories(dir))
                        CollectFiles(sub, true, acc);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        private static HashSet<string> ParseExts(string text)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return set;
            foreach (var part in text.Split(new[] { ',', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var e = part.Trim().TrimStart('*').TrimStart('.').Trim();
                if (e.Length > 0) set.Add("." + e);
            }
            return set;
        }

        private static string NormalizeExt(string text)
        {
            var e = text.Trim().TrimStart('*').TrimStart('.').Trim();
            return e.Length > 0 ? "." + e : "";
        }

        private void RefreshPreview()
        {
            debounce.Stop();
            lv.BeginUpdate();
            lv.Items.Clear();
            lv.Groups.Clear();
            items.Clear();
            try
            {
                string dir = txtDir.Text.Trim();
                if (dir.Length == 0 || !Directory.Exists(dir))
                {
                    lblSummary.Text = "请先选择有效目录";
                    return;
                }
                var exts = ParseExts(txtExt.Text);
                var files = new List<string>();
                CollectFiles(dir, chkRecursive.Checked, files);
                files.RemoveAll(f => exts.Count > 0 && !exts.Contains(Path.GetExtension(f)));
                files.Sort(StringComparer.CurrentCulture);

                string prefix = txtPrefix.Text, suffix = txtSuffix.Text;
                string find = txtFind.Text, repl = txtReplace.Text;
                string newExt = NormalizeExt(txtNewExt.Text);
                bool useSeq = chkSeq.Checked;
                string seqBase = txtSeqBase.Text;
                int seq = (int)numStart.Value;
                int digits = Math.Max(1, (int)numDigits.Value);

                foreach (var path in files)
                {
                    string oldName = Path.GetFileName(path);
                    string stem = Path.GetFileNameWithoutExtension(oldName);
                    string ext = Path.GetExtension(oldName);
                    // 规则按顺序应用：前缀 -> 后缀 -> 查找替换 -> 序号 -> 扩展名 -> 大小写
                    if (prefix.Length > 0) stem = prefix + stem;
                    if (suffix.Length > 0) stem = stem + suffix;
                    if (find.Length > 0) stem = stem.Replace(find, repl);
                    if (useSeq) { stem = seqBase + seq.ToString("D" + digits); seq++; }
                    if (newExt.Length > 0) ext = newExt;
                    string newName = stem + ext;
                    if (rbCaseLower.Checked) newName = newName.ToLowerInvariant();
                    else if (rbCaseUpper.Checked) newName = newName.ToUpperInvariant();
                    items.Add(new Item { FullPath = path, OldName = oldName, NewName = newName });
                }

                // 冲突检测（Windows 文件名不区分大小写）
                var targets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var it in items)
                {
                    string target = Path.Combine(Path.GetDirectoryName(it.FullPath), it.NewName);
                    if (!targets.ContainsKey(target)) targets[target] = 0;
                    targets[target]++;
                }
                foreach (var it in items)
                {
                    string target = Path.Combine(Path.GetDirectoryName(it.FullPath), it.NewName);
                    string status;
                    bool conflict = false;
                    if (string.Equals(it.OldName, it.NewName, StringComparison.OrdinalIgnoreCase))
                        status = "无变化";
                    else if (targets[target] > 1) { status = "冲突：与其它文件重名"; conflict = true; }
                    else if (File.Exists(target)) { status = "冲突：目标已存在"; conflict = true; }
                    else status = "就绪";
                    it.Conflict = conflict;
                    var row = new ListViewItem(new[] { it.OldName, it.NewName, status });
                    if (conflict) row.ForeColor = Color.Firebrick;
                    lv.Items.Add(row);
                }
                int ready = items.Count(i => !i.Conflict && !string.Equals(i.OldName, i.NewName, StringComparison.OrdinalIgnoreCase));
                int conflictCount = items.Count(i => i.Conflict);
                lblSummary.Text = string.Format("共 {0} 个文件；待重命名 {1} 个；冲突 {2} 个（红色）；其余无变化", items.Count, ready, conflictCount);
            }
            catch (Exception ex)
            {
                MessageBox.Show("生成预览失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                lv.EndUpdate();
            }
        }

        private void BtnExecute_Click(object sender, EventArgs e)
        {
            RefreshPreview(); // 使用最新规则生成预览
            var toDo = items.Where(i => !i.Conflict && !string.Equals(i.OldName, i.NewName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (toDo.Count == 0)
            {
                MessageBox.Show("没有可执行的重命名项。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var sb = new StringBuilder();
            int shown = Math.Min(8, toDo.Count);
            for (int i = 0; i < shown; i++)
                sb.AppendLine(toDo[i].OldName + "  →  " + toDo[i].NewName);
            if (toDo.Count > shown) sb.AppendLine("……等共 " + toDo.Count + " 个文件");
            sb.AppendLine().AppendLine("确定要执行吗？（执行时若目标名已存在将自动跳过）");
            if (MessageBox.Show(sb.ToString(), "确认执行重命名", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            int ok = 0, skipped = 0, failed = 0;
            var errors = new StringBuilder();
            foreach (var it in toDo)
            {
                string target = Path.Combine(Path.GetDirectoryName(it.FullPath), it.NewName);
                try
                {
                    if (File.Exists(target))
                    {
                        skipped++;
                        continue;
                    }
                    File.Move(it.FullPath, target);
                    ok++;
                }
                catch (Exception ex)
                {
                    failed++;
                    if (errors.Length < 2000) errors.AppendLine(it.OldName + "：" + ex.Message);
                }
            }
            lblSummary.Text = string.Format("执行完成：成功 {0}，跳过 {1}（目标已存在），失败 {2}", ok, skipped, failed);
            if (failed > 0)
                MessageBox.Show("有 " + failed + " 个文件重命名失败：\r\n" + errors, "执行结果",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshPreview();
        }
    }
}
