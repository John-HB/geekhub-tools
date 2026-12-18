using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MindMapSimple
{
    internal sealed class MindNode
    {
        public string Title { get; set; }
        public string Note { get; set; }
        public List<MindNode> Children { get; set; } = new List<MindNode>();
    }

    internal static class Program
    {
        public const string ToolName = "思维导图简版";
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", ToolName);
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(80, 137, 154);
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception); AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            try { Directory.CreateDirectory(DataDir); } catch { } Application.Run(new MainForm());
        }
        public static void ShowError(Exception ex) { if (ex != null) try { MessageBox.Show("操作未完成：" + ex.Message, ToolName, MessageBoxButtons.OK, MessageBoxIcon.Warning); } catch { } }
        public static void Style(Control c) { c.Font = UiFont; c.ForeColor = Color.FromArgb(36, 51, 56); }
        public static Button Button(string text, EventHandler click)
        {
            var b = new Button { Text = text, Height = 32, Width = 104, BackColor = Color.FromArgb(231, 244, 247), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(193, 222, 229); Style(b); if (click != null) b.Click += click; return b;
        }
        public static string Escape(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n"); }
        public static string Unescape(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) if (s[i] == '\\' && i + 1 < s.Length) { char c = s[++i]; sb.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c); } else sb.Append(s[i]);
            return sb.ToString();
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly List<MindNode> roots = new List<MindNode>();
        private readonly TreeView tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, LabelEdit = false, ShowLines = true, ShowPlusMinus = true };
        private readonly TextBox note = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly Label noteTitle = new Label { AutoSize = true };
        private readonly Label stat = new Label { AutoSize = true };
        private bool loadingNote;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = Program.ToolName; Width = 1120; Height = 730; MinimumSize = new Size(930, 610); StartPosition = FormStartPosition.CenterScreen;
 BackColor = Color.FromArgb(247, 250, 251); Program.Style(this); Build(); LoadData(); RebuildTree(); UpdateStats();
        }
        private void Build()
        {
            Controls.Add(new Label { Text = "思维导图简版", AutoSize = true, Location = new Point(24, 18), Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold), ForeColor = Program.Accent });
            Controls.Add(new Label { Text = "从一个中心主题出发，逐层展开你的思路", AutoSize = true, Location = new Point(26, 52), ForeColor = Color.FromArgb(105, 122, 128) });
            var bar = new FlowLayoutPanel { Location = new Point(24, 88), Width = 1072, Height = 42, WrapContents = false };
            bar.Controls.Add(Program.Button("添加主题", (s, e) => AddRoot()));
            bar.Controls.Add(Program.Button("添加子节点", (s, e) => AddChild()));
            bar.Controls.Add(Program.Button("重命名", (s, e) => Rename()));
            bar.Controls.Add(Program.Button("删除节点", (s, e) => Delete()));
            bar.Controls.Add(Program.Button("导出文本", (s, e) => Export(false)));
            bar.Controls.Add(Program.Button("导出 Markdown", (s, e) => Export(true)));
            bar.Controls.Add(Program.Button("全部展开", (s, e) => tree.ExpandAll())); bar.Controls.Add(Program.Button("全部折叠", (s, e) => tree.CollapseAll())); Controls.Add(bar);
            var split = new SafeSplitContainer { Location = new Point(24, 144), Size = new Size(1072, 520), Orientation = Orientation.Vertical, Panel1MinSize = 330, Panel2MinSize = 350, BackColor = Color.White };
            SplitterSafety.Set(split, 520);
            Program.Style(tree); tree.BorderStyle = BorderStyle.FixedSingle; split.Panel1.Controls.Add(tree);
            noteTitle.Text = "节点备注"; noteTitle.Location = new Point(15, 12); noteTitle.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); noteTitle.ForeColor = Program.Accent; split.Panel2.Controls.Add(noteTitle);
            note.Location = new Point(15, 45); note.Size = new Size(500, 400); note.BorderStyle = BorderStyle.FixedSingle; Program.Style(note); split.Panel2.Controls.Add(note);
            var hint = new Label { Text = "备注会自动保存；删除节点会连同它的所有子节点一起删除。", AutoSize = true, Location = new Point(15, 465), ForeColor = Color.FromArgb(112, 128, 133) }; split.Panel2.Controls.Add(hint);
            Controls.Add(split); stat.Location = new Point(24, 681); Program.Style(stat); Controls.Add(stat);
            tree.AfterSelect += (s, e) => LoadSelectedNote(); note.TextChanged += (s, e) => { if (!loadingNote && SelectedNode() != null) { SelectedNode().Note = note.Text; SaveData(); } };
            note.Leave += (s, e) => SaveData();
        }
        private MindNode SelectedNode() { return tree.SelectedNode == null ? null : tree.SelectedNode.Tag as MindNode; }
        private void LoadSelectedNote()
        {
            loadingNote = true; var n = SelectedNode(); noteTitle.Text = n == null ? "节点备注" : "备注：" + n.Title; note.Text = n == null ? "" : n.Note; loadingNote = false;
        }
        private void RebuildTree()
        {
            MindNode old = SelectedNode(); string oldTitle = old == null ? null : old.Title; tree.Nodes.Clear();
            foreach (var n in roots) AddTreeNode(tree.Nodes, n);
            if (oldTitle != null) { var found = FindNode(oldTitle); if (found != null) { tree.SelectedNode = found; found.EnsureVisible(); } }
            if (tree.SelectedNode == null && tree.Nodes.Count > 0) tree.SelectedNode = tree.Nodes[0]; LoadSelectedNote(); UpdateStats();
        }
        private void AddTreeNode(TreeNodeCollection collection, MindNode n)
        {
            var tn = new TreeNode(n.Title) { Tag = n }; collection.Add(tn); foreach (var c in n.Children) AddTreeNode(tn.Nodes, c);
        }
        private TreeNode FindNode(string title) { foreach (TreeNode n in tree.Nodes.Cast<TreeNode>()) { var found = FindNode(n, title); if (found != null) return found; } return null; }
        private TreeNode FindNode(TreeNode n, string title) { if (n.Text == title) return n; foreach (TreeNode c in n.Nodes) { var f = FindNode(c, title); if (f != null) return f; } return null; }
        private void AddRoot() { var n = new MindNode { Title = "新主题" }; using (var f = new NameForm("添加中心主题", n.Title)) if (f.ShowDialog(this) == DialogResult.OK) { n.Title = f.Value; roots.Add(n); RebuildTree(); tree.SelectedNode = FindNode(n.Title); SaveData(); } }
        private void AddChild()
        {
            var parent = SelectedNode(); if (parent == null) { MessageBox.Show("请先选择一个父节点。", Program.ToolName); return; }
            var n = new MindNode { Title = "新节点" }; using (var f = new NameForm("添加子节点", n.Title)) if (f.ShowDialog(this) == DialogResult.OK) { n.Title = f.Value; parent.Children.Add(n); RebuildTree(); tree.SelectedNode = FindNode(n.Title); SaveData(); }
        }
        private void Rename()
        {
            var n = SelectedNode(); if (n == null) { MessageBox.Show("请先选择一个节点。", Program.ToolName); return; }
            string old = n.Title; using (var f = new NameForm("重命名节点", n.Title)) if (f.ShowDialog(this) == DialogResult.OK) { n.Title = f.Value; RebuildTree(); tree.SelectedNode = FindNode(n.Title); SaveData(); }
        }
        private void Delete()
        {
            var n = SelectedNode(); if (n == null) { MessageBox.Show("请先选择一个节点。", Program.ToolName); return; }
            int count = Count(n); if (MessageBox.Show("确定删除“" + n.Title + "”吗？\n该操作会同时删除其下 " + (count - 1) + " 个子节点。", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (!Remove(roots, n)) foreach (var r in roots) if (Remove(r.Children, n)) break; RebuildTree(); SaveData();
        }
        private bool Remove(List<MindNode> list, MindNode target) { int i = list.IndexOf(target); if (i >= 0) { list.RemoveAt(i); return true; } return list.Any(n => Remove(n.Children, target)); }
        private int Count(MindNode n) { return 1 + n.Children.Sum(Count); }
        private void UpdateStats() { int total = roots.Sum(Count); int max = roots.Select(Depth).DefaultIfEmpty(0).Max(); stat.Text = "主题 " + roots.Count + " 个 · 节点 " + total + " 个 · 最大层级 " + max + " 层"; }
        private int Depth(MindNode n) { return 1 + (n.Children.Count == 0 ? 0 : n.Children.Max(Depth)); }
        private void Export(bool markdown)
        {
            if (roots.Count == 0) { MessageBox.Show("当前思维导图为空。", Program.ToolName); return; }
            using (var d = new SaveFileDialog { Filter = markdown ? "Markdown 文件|*.md" : "文本文件|*.txt", FileName = "思维导图_" + DateTime.Today.ToString("yyyyMMdd") + (markdown ? ".md" : ".txt") }) if (d.ShowDialog(this) == DialogResult.OK)
                {
                    var sb = new StringBuilder(); if (markdown) sb.AppendLine("# " + roots[0].Title); else sb.AppendLine(roots[0].Title);
                    for (int i = 0; i < roots.Count; i++) { if (i > 0) { if (markdown) sb.AppendLine(); sb.AppendLine(markdown ? "# " + roots[i].Title : roots[i].Title); } if (!string.IsNullOrWhiteSpace(roots[i].Note)) foreach (string line in roots[i].Note.Replace("\r\n", "\n").Split('\n')) sb.AppendLine(markdown ? "> " + line : "  " + line); AppendChildren(sb, roots[i], markdown, 1); }
                    File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); stat.Text = "已导出：" + d.FileName;
                }
        }
        private void AppendChildren(StringBuilder sb, MindNode parent, bool markdown, int depth)
        {
            foreach (var n in parent.Children)
            {
                if (markdown) { sb.AppendLine(); sb.AppendLine(new string('#', Math.Min(6, depth + 1)) + " " + n.Title); if (!string.IsNullOrWhiteSpace(n.Note)) foreach (string line in n.Note.Replace("\r\n", "\n").Split('\n')) sb.AppendLine("> " + line); }
                else { sb.AppendLine(new string(' ', depth * 2) + "- " + n.Title); if (!string.IsNullOrWhiteSpace(n.Note)) foreach (string line in n.Note.Replace("\r\n", "\n").Split('\n')) sb.AppendLine(new string(' ', depth * 2 + 2) + line); }
                AppendChildren(sb, n, markdown, depth + 1);
            }
        }
        private string DataFile { get { return Path.Combine(Program.DataDir, "mindmap.txt"); } }
        private void SaveData()
        {
            var sb = new StringBuilder(); foreach (var r in roots) WriteNode(sb, r, 0); File.WriteAllText(DataFile, sb.ToString(), new UTF8Encoding(true)); UpdateStats();
        }
        private void WriteNode(StringBuilder sb, MindNode n, int depth) { sb.AppendLine(depth.ToString() + "\t" + Program.Escape(n.Title) + "\t" + Program.Escape(n.Note)); foreach (var c in n.Children) WriteNode(sb, c, depth + 1); }
        private void LoadData()
        {
            if (!File.Exists(DataFile)) { roots.Add(new MindNode { Title = "我的思维导图" }); return; }
            var stack = new List<MindNode>();
            foreach (string line in File.ReadAllLines(DataFile, Encoding.UTF8))
            {
                string[] p = line.Split(new[] { '\t' }, 3); int depth; if (p.Length < 3 || !int.TryParse(p[0], out depth) || depth < 0) continue;
                var n = new MindNode { Title = Program.Unescape(p[1]), Note = Program.Unescape(p[2]) };
                if (depth == 0) { roots.Add(n); stack.Clear(); stack.Add(n); }
                else if (depth <= stack.Count) { while (stack.Count > depth) stack.RemoveAt(stack.Count - 1); stack[depth - 1].Children.Add(n); stack.Add(n); }
            }
            if (roots.Count == 0) roots.Add(new MindNode { Title = "我的思维导图" });
        }
    }

    internal sealed class NameForm : Form
    {
        private readonly TextBox text = new TextBox { Width = 400 }; public string Value { get { return text.Text.Trim(); } }
        public NameForm(string title, string initial)
        {
            Text = title; Width = 510; Height = 175; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; BackColor = Color.White; Program.Style(this); text.Text = initial;
            var label = new Label { Text = "节点名称", AutoSize = true, Location = new Point(24, 28) }; Program.Style(label); Controls.Add(label); text.Location = new Point(95, 23); Controls.Add(text);
            var ok = Program.Button("保存", (s, e) => { if (Value.Length == 0) { MessageBox.Show("节点名称不能为空。", Program.ToolName); DialogResult = DialogResult.None; } }); ok.Location = new Point(265, 105); ok.DialogResult = DialogResult.OK; Controls.Add(ok);
            var cancel = Program.Button("取消", (s, e) => { }); cancel.Location = new Point(380, 105); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        }
    }
}
