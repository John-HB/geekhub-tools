using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace GeekHubTools
{
    public sealed class RefItem
    {
        public string Category;
        public string Title;
        public string Summary;
        public string Detail;
        public RefItem(string category, string title, string summary, string detail)
        {
            Category = category; Title = title; Summary = summary; Detail = detail;
        }
        public string SearchText
        {
            get { return Category + " " + Title + " " + Summary + " " + Detail; }
        }
    }

    public static class Theme
    {
        public static readonly Font UiFont = new Font("Microsoft YaHei UI", 9F);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color ErrorColor = Color.FromArgb(220, 38, 38);
        public static void Apply(Control control)
        {
            control.Font = UiFont;
            if (control is MenuStrip) return;
            foreach (Control child in control.Controls) Apply(child);
        }
        public static Button Button(string text, EventHandler click)
        {
            Button b = new Button();
            b.Text = text; b.AutoSize = true; b.Padding = new Padding(7, 3, 7, 3);
            if (click != null) b.Click += click;
            return b;
        }
        public static Label Label(string text)
        {
            Label l = new Label(); l.Text = text; l.AutoSize = true;
            l.Margin = new Padding(3, 7, 3, 3); return l;
        }
        public static TextBox Input(bool multiline)
        {
            TextBox t = new TextBox(); t.Multiline = multiline;
            if (multiline) { t.ScrollBars = ScrollBars.Vertical; t.AcceptsReturn = true; }
            return t;
        }
        public static void Copy(string text, Control owner)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show(owner, "没有可复制的内容。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Clipboard.SetText(text); }
            catch (Exception ex) { MessageBox.Show(owner, "复制失败：" + ex.Message); }
        }
    }

    public static class Csv
    {
        public static string Escape(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        public static List<string[]> Read(string path)
        {
            List<string[]> rows = new List<string[]>();
            if (!File.Exists(path)) return rows;
            string text = File.ReadAllText(path, Encoding.UTF8);
            List<string> row = new List<string>(); StringBuilder field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else quoted = false;
                    }
                    else field.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); rows.Add(row.ToArray()); row.Clear(); field.Length = 0; }
                else field.Append(c);
            }
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
            return rows;
        }
        public static void Write(string path, IEnumerable<string[]> rows)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string[] row in rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(Escape(row[i]));
                }
                sb.Append("\r\n");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }
    }

    public static class Store
    {
        public static string Folder(string toolName)
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", toolName);
            Directory.CreateDirectory(path);
            return path;
        }
        public static string PathFor(string toolName, string file)
        {
            return Path.Combine(Folder(toolName), file);
        }
    }

    public class ReferenceForm : Form
    {
        protected readonly string ToolName;
        private readonly List<RefItem> items;
        private readonly List<RefItem> favorites = new List<RefItem>();
        private readonly TextBox search;
        private readonly ComboBox category;
        private readonly ListView list;
        private readonly TextBox detail;
        private readonly Label status;
        private readonly string favoritePath;

        public ReferenceForm(string toolName, string title, string subtitle, List<RefItem> data)
        {
            UiSkin.Skin(this);
            ToolName = toolName;
            items = data;
            favoritePath = Store.PathFor(toolName, "favorites.csv");
            Text = title; Width = 1060; Height = 720; StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 560); Font = Theme.UiFont;

            Label head = new Label(); head.Text = subtitle; head.Dock = DockStyle.Top; head.Height = 34;
            head.Padding = new Padding(10, 9, 10, 0); head.ForeColor = Color.FromArgb(71, 85, 105);
            Controls.Add(head);

 Panel top = new Panel(); top.Dock = DockStyle.Top; top.Height = 47; top.Padding = new Padding(8, 5, 8, 5);
            search = Theme.Input(false); search.Location = new Point(8, 9); search.Width = 330;
            search.TextChanged += delegate { RefreshList(); };
            top.Controls.Add(search);
            category = new ComboBox(); category.Location = new Point(347, 7); category.Width = 160; category.DropDownStyle = ComboBoxStyle.DropDownList;
            List<string> cats = new List<string>(); cats.Add("全部分类");
            foreach (RefItem item in items) if (!cats.Contains(item.Category)) cats.Add(item.Category);
            category.Items.AddRange(cats.ToArray());
            if (category.Items.Count > 0) category.SelectedIndex = 0;
            category.SelectedIndexChanged += delegate { RefreshList(); };
            top.Controls.Add(category);
            status = Theme.Label(""); status.Location = new Point(520, 9); status.Width = 480; status.ForeColor = Theme.ErrorColor;
            top.Controls.Add(status);
            Controls.Add(top);

            SplitContainer split = new SafeSplitContainer(); split.Dock = DockStyle.Fill;
            split.SplitterIncrement = 10; split.Panel1MinSize = 390; split.Panel2MinSize = 300; SplitterSafety.Set(split, 590);
            list = new ListView(); list.Dock = DockStyle.Fill; list.View = View.Details; list.FullRowSelect = true;
            list.GridLines = true; list.MultiSelect = false;
            list.Columns.Add("分类", 100); list.Columns.Add("条目", 170); list.Columns.Add("摘要", 310);
            LayoutSafety.FillLastColumn(list);
            list.SelectedIndexChanged += delegate { ShowDetail(); };
            split.Panel1.Controls.Add(list);
 Panel right = new Panel(); right.Dock = DockStyle.Fill; right.Padding = new Padding(8);
            detail = Theme.Input(true); detail.Dock = DockStyle.Fill; detail.ReadOnly = true;
            detail.BackColor = Color.White; detail.ScrollBars = ScrollBars.Vertical;
            right.Controls.Add(detail);
            FlowLayoutPanel actions = new FlowLayoutPanel(); actions.Dock = DockStyle.Bottom; actions.Height = 44; actions.Padding = new Padding(0, 5, 0, 0);
            actions.Controls.Add(Theme.Button("复制详情", delegate { if (list.SelectedItems.Count == 0) SetError("请先选择一条资料。"); else { Theme.Copy(DetailText(list.SelectedItems[0].Tag as RefItem), this); SetError(""); } }));
            actions.Controls.Add(Theme.Button("收藏", delegate { SaveFavorite(); }));
            actions.Controls.Add(Theme.Button("删除收藏", delegate { DeleteFavorite(); }));
            right.Controls.Add(actions); right.Controls.SetChildIndex(detail, 0);
            split.Panel2.Controls.Add(right); Controls.Add(split);

 Panel bottom = new Panel(); bottom.Dock = DockStyle.Bottom; bottom.Height = 32;
            Label hint = Theme.Label("提示：收藏保存在本机；删除收藏前会再次确认。"); hint.Dock = DockStyle.Fill;
            bottom.Controls.Add(hint); Controls.Add(bottom);
            split.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
            LoadFavorites(); RefreshList();
        }

        private void RefreshList()
        {
            string key = search.Text.Trim().ToLowerInvariant(); string cat = category.SelectedItem as string;
            list.BeginUpdate(); list.Items.Clear();
            foreach (RefItem item in items)
            {
                if (cat != null && cat != "全部分类" && item.Category != cat) continue;
                if (key.Length > 0 && item.SearchText.ToLowerInvariant().IndexOf(key) < 0) continue;
                ListViewItem row = new ListViewItem(new string[] { item.Category, item.Title, item.Summary }); row.Tag = item;
                list.Items.Add(row);
            }
            list.EndUpdate();
            if (list.Items.Count == 0) detail.Text = "没有匹配的资料，请更换关键词或分类。";
            else if (list.SelectedItems.Count == 0) ShowFirst();
            status.Text = "共 " + list.Items.Count + " 条";
            status.ForeColor = list.Items.Count == 0 ? Theme.ErrorColor : SystemColors.ControlText;
        }
        private void ShowFirst()
        {
            if (list.Items.Count > 0) { list.Items[0].Selected = true; ShowDetail(); }
        }
        private void ShowDetail()
        {
            if (list.SelectedItems.Count == 0) return;
            detail.Text = DetailText(list.SelectedItems[0].Tag as RefItem);
        }
        private static string DetailText(RefItem item)
        {
            if (item == null) return "";
            return "【" + item.Category + "】" + item.Title + "\r\n\r\n" + item.Detail +
                "\r\n\r\n摘要：" + item.Summary;
        }
        private void SaveFavorite()
        {
            if (list.SelectedItems.Count == 0) { SetError("请先选择要收藏的资料。"); return; }
            RefItem item = list.SelectedItems[0].Tag as RefItem;
            foreach (RefItem f in favorites) if (f.Category == item.Category && f.Title == item.Title) { SetError("该资料已经收藏。"); return; }
            favorites.Add(item); PersistFavorites(); SetError("已收藏：" + item.Title); ShowFavorites();
        }
        private void DeleteFavorite()
        {
            if (list.SelectedItems.Count == 0) { SetError("请先选择要删除的收藏。"); return; }
            RefItem item = list.SelectedItems[0].Tag as RefItem;
            RefItem found = null;
            foreach (RefItem f in favorites) if (f.Category == item.Category && f.Title == item.Title) { found = f; break; }
            if (found == null) { SetError("所选资料不在收藏中。"); return; }
            if (MessageBox.Show(this, "确定删除收藏“" + item.Title + "”吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            favorites.Remove(found); PersistFavorites(); SetError("收藏已删除。"); ShowFavorites();
        }
        private void ShowFavorites()
        {
            if (list.SelectedItems.Count == 0) return;
            RefItem item = list.SelectedItems[0].Tag as RefItem;
            foreach (RefItem f in favorites) if (f.Category == item.Category && f.Title == item.Title) { detail.Text = "★ 已收藏\r\n\r\n" + DetailText(item); return; }
        }
        private void LoadFavorites()
        {
            foreach (string[] row in Csv.Read(favoritePath))
            {
                if (row.Length < 4) continue;
                favorites.Add(new RefItem(row[0], row[1], row[2], row[3]));
            }
        }
        private void PersistFavorites()
        {
            List<string[]> rows = new List<string[]>();
            foreach (RefItem f in favorites) rows.Add(new string[] { f.Category, f.Title, f.Summary, f.Detail });
            Csv.Write(favoritePath, rows);
        }
        private void SetError(string text) { status.Text = text; }
    }
}
