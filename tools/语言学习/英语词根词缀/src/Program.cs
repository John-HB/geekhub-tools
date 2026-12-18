using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LanguageLookup
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine +
                (ex == null ? "未知错误" : ex.Message), "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public sealed class Entry
    {
        public string Title;
        public string Category;
        public string Field1;
        public string Field2;
        public string Field3;

        public Entry(string title, string category, string field1, string field2, string field3)
        {
            Title = title ?? "";
            Category = category ?? "";
            Field1 = field1 ?? "";
            Field2 = field2 ?? "";
            Field3 = field3 ?? "";
        }

        public string Key { get { return Title; } }

        public string SearchText
        {
            get
            {
                return (Title + "\n" + Category + "\n" + Field1 + "\n" + Field2 + "\n" + Field3)
                    .ToLowerInvariant();
            }
        }

        public string DetailText(ToolConfig config)
        {
            return Title + "\n" + config.CategoryLabel + "：" + Category +
                "\n" + config.FieldLabels[0] + "：" + Field1 +
                "\n" + config.FieldLabels[1] + "：" + Field2 +
                "\n" + config.FieldLabels[2] + "：" + Field3;
        }
    }

    public sealed class ToolConfig
    {
        public string Title;
        public string FolderName;
        public string Hint;
        public string CategoryLabel;
        public string[] ColumnTitles;
        public int[] ColumnWidths;
        public string[] FieldLabels;
        public bool ShowCategoryTabs;
        public string[] CategoryTabs;
        public string PrimaryFilterLabel;
        public string SecondaryFilterLabel;
    }

    public sealed class MainForm : Form
    {
        private readonly Entry[] allEntries;
        private readonly ToolConfig config = Data.Config;
        private readonly HashSet<string> favorites = new HashSet<string>(StringComparer.Ordinal);
        private readonly ListView list = new ListView();
        private readonly TextBox search = new TextBox();
        private readonly CheckBox favoritesOnly = new CheckBox();
        private readonly Label status = new Label();
        private readonly Label countLabel = new Label();
        private readonly Label detailTitle = new Label();
        private readonly TextBox detailCategory = new TextBox();
        private readonly TextBox[] detailFields = new TextBox[3];
        private readonly Label[] detailLabels = new Label[3];
        private readonly ComboBox primaryFilter = new ComboBox();
        private readonly ComboBox secondaryFilter = new ComboBox();
        private readonly TabControl categoryTabs = new TabControl();
        private readonly Button favoriteButton = new Button();
        private readonly Button copyAllButton = new Button();
        private readonly Button deleteFavoriteButton = new Button();
        private readonly Button copySelectedButton = new Button();
        private readonly Label quickLabel = new Label();
        private readonly GroupBox detailGroup = new GroupBox();
        private string favoritePath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            allEntries = Data.Load();
            Text = config.Title;
            Font = new Font("Microsoft YaHei UI", 9F);
            Icon = SystemIcons.Application;
            ClientSize = new Size(1120, 720);
            MinimumSize = new Size(1040, 700);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            KeyPreview = true;
            BuildUi();
            Resize += (s, e) => LayoutUi();
            LayoutUi();
            RefreshFilters();
            RefreshList();
        }

        private void BuildUi()
        {
            var title = new Label();
            title.Text = config.Title;
            title.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(35, 74, 110);
            title.SetBounds(14, 12, 700, 32);
            title.Parent = this;

            countLabel.TextAlign = ContentAlignment.MiddleRight;
            countLabel.SetBounds(720, 16, 370, 24);
            countLabel.Parent = this;

            var searchLabel = new Label();
            searchLabel.Text = "搜索";
            searchLabel.SetBounds(14, 51, 40, 24);
            searchLabel.Parent = this;
            search.SetBounds(58, 47, 350, 27);
            search.Parent = this;
            search.TextChanged += (s, e) => RefreshList();
            search.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { search.Clear(); e.Handled = true; }
            };

            var hint = new Label();
            hint.Text = config.Hint;
            hint.ForeColor = Color.FromArgb(95, 95, 95);
            hint.SetBounds(420, 51, 390, 24);
            hint.Parent = this;

            favoritesOnly.Text = "只看收藏";
            favoritesOnly.SetBounds(835, 49, 90, 25);
            favoritesOnly.Parent = this;
            favoritesOnly.CheckedChanged += (s, e) => RefreshList();

            quickLabel.Text = "Ctrl+F 搜索 · 双击条目复制";
            quickLabel.ForeColor = Color.FromArgb(110, 110, 110);
            quickLabel.SetBounds(925, 51, 190, 24);
            quickLabel.Parent = this;

            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = true;
            list.HideSelection = false;
            list.MultiSelect = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.Sorting = SortOrder.None;
            list.Parent = this;
            for (int i = 0; i < config.ColumnTitles.Length; i++)
                list.Columns.Add(config.ColumnTitles[i], config.ColumnWidths[i]);
                LayoutSafety.FillLastColumn(list);
            list.SelectedIndexChanged += (s, e) => ShowSelected();
            list.DoubleClick += (s, e) => CopySelected(false);

            if (config.ShowCategoryTabs)
            {
                categoryTabs.SetBounds(14, 84, 650, 49);
                categoryTabs.Parent = this;
                foreach (string tabName in config.CategoryTabs)
                    categoryTabs.TabPages.Add(new TabPage(tabName));
                categoryTabs.Selected += (s, e) => RefreshList();
            }
            else
            {
                if (!string.IsNullOrEmpty(config.PrimaryFilterLabel))
                {
                    var label1 = new Label();
                    label1.Text = config.PrimaryFilterLabel;
                    label1.SetBounds(14, 89, 48, 24);
                    label1.Parent = this;
                    primaryFilter.DropDownStyle = ComboBoxStyle.DropDownList;
                    primaryFilter.SetBounds(64, 85, 170, 26);
                    primaryFilter.Parent = this;
                    primaryFilter.SelectedIndexChanged += (s, e) => RefreshList();
                }
                if (!string.IsNullOrEmpty(config.SecondaryFilterLabel))
                {
                    var label2 = new Label();
                    label2.Text = config.SecondaryFilterLabel;
                    label2.SetBounds(250, 89, 48, 24);
                    label2.Parent = this;
                    secondaryFilter.DropDownStyle = ComboBoxStyle.DropDownList;
                    secondaryFilter.SetBounds(300, 85, 200, 26);
                    secondaryFilter.Parent = this;
                    secondaryFilter.SelectedIndexChanged += (s, e) => RefreshList();
                }
            }

            detailGroup.Text = "详情";
            detailGroup.SetBounds(680, 130, 426, 540);
            detailGroup.Parent = this;
            detailGroup.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;

            detailTitle.SetBounds(14, 27, 394, 42);
            detailTitle.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            detailTitle.Parent = detailGroup;

            var categoryLabel = new Label();
            categoryLabel.Text = config.CategoryLabel;
            categoryLabel.SetBounds(14, 78, 394, 20);
            categoryLabel.Parent = detailGroup;
            detailCategory.ReadOnly = true;
            detailCategory.BorderStyle = BorderStyle.FixedSingle;
            detailCategory.BackColor = Color.White;
            detailCategory.SetBounds(14, 99, 394, 25);
            detailCategory.Parent = detailGroup;

            int[] labelY = { 134, 205, 291 };
            int[] boxY = { 154, 225, 311 };
            int[] boxH = { 43, 58, 66 };
            for (int i = 0; i < 3; i++)
            {
                detailLabels[i] = new Label();
                detailLabels[i].Text = config.FieldLabels[i];
                detailLabels[i].SetBounds(14, labelY[i], 394, 20);
                detailLabels[i].Parent = detailGroup;
                detailFields[i] = new TextBox();
                detailFields[i].Multiline = true;
                detailFields[i].ReadOnly = true;
                detailFields[i].ScrollBars = ScrollBars.Vertical;
                detailFields[i].BorderStyle = BorderStyle.FixedSingle;
                detailFields[i].BackColor = Color.White;
                detailFields[i].SetBounds(14, boxY[i], 394, boxH[i]);
                detailFields[i].Parent = detailGroup;
            }

            favoriteButton.Text = "加入收藏";
            favoriteButton.SetBounds(14, 454, 120, 30);
            favoriteButton.Parent = detailGroup;
            favoriteButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            favoriteButton.Click += (s, e) => ToggleFavorite();

            copyAllButton.Text = "复制完整详情";
            copyAllButton.SetBounds(144, 454, 128, 30);
            copyAllButton.Parent = detailGroup;
            copyAllButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            copyAllButton.Click += (s, e) => CopySelected(true);

            var tip = new Label();
            tip.Text = "收藏保存在本机 GeekHubTools 目录";
            tip.ForeColor = Color.FromArgb(105, 105, 105);
            tip.SetBounds(14, 489, 394, 20);
            tip.Parent = detailGroup;
            tip.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;

            status.SetBounds(14, 678, 410, 23);
            status.Parent = this;
            status.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            status.ForeColor = Color.FromArgb(80, 80, 80);

            copySelectedButton.Text = "复制选中";
            copySelectedButton.SetBounds(478, 675, 90, 29);
            copySelectedButton.Parent = this;
            copySelectedButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            copySelectedButton.Click += (s, e) => CopySelected(false);

            deleteFavoriteButton.Text = "删除收藏";
            deleteFavoriteButton.SetBounds(576, 675, 90, 29);
            deleteFavoriteButton.Parent = this;
            deleteFavoriteButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            deleteFavoriteButton.Click += (s, e) => DeleteFavorite();

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            favoritePath = Path.Combine(local, "GeekHubTools", config.FolderName, "favorites.csv");
            LoadFavorites();
        }

        private void LayoutUi()
        {
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            int bodyTop = config.ShowCategoryTabs ? 145 : 126;
            list.SetBounds(14, bodyTop, 650, height - bodyTop - 56);
            status.SetBounds(14, height - 36, 410, 23);
            copySelectedButton.SetBounds(478, height - 40, 90, 29);
            deleteFavoriteButton.SetBounds(576, height - 40, 90, 29);
            countLabel.SetBounds(width - 390, 16, 360, 24);
            favoritesOnly.SetBounds(width - 290, 49, 90, 25);
            quickLabel.SetBounds(width - 195, 51, 185, 24);
            detailGroup.SetBounds(width - 440, bodyTop, 426, height - bodyTop - 46);
            if (config.ShowCategoryTabs) categoryTabs.SetBounds(14, 84, 650, 49);
        }

        private void RefreshFilters()
        {
            if (!config.ShowCategoryTabs && !string.IsNullOrEmpty(config.PrimaryFilterLabel))
            {
                primaryFilter.Items.Add("全部");
                foreach (Entry entry in allEntries)
                    if (primaryFilter.Items.IndexOf(entry.Category) < 0)
                        primaryFilter.Items.Add(entry.Category);
                primaryFilter.SelectedIndex = 0;
            }
            if (!string.IsNullOrEmpty(config.SecondaryFilterLabel))
            {
                secondaryFilter.Items.Add("全部");
                foreach (Entry entry in allEntries)
                    if (secondaryFilter.Items.IndexOf(entry.Field1) < 0)
                        secondaryFilter.Items.Add(entry.Field1);
                secondaryFilter.SelectedIndex = 0;
            }
        }

        private string OldSelectedKey()
        {
            if (list.SelectedItems.Count == 0) return null;
            Entry entry = list.SelectedItems[0].Tag as Entry;
            return entry == null ? null : entry.Key;
        }

        private void RefreshList()
        {
            if (allEntries == null) return;
            string oldKey = OldSelectedKey();
            string query = search.Text.Trim().ToLowerInvariant();
            string category = config.ShowCategoryTabs
                ? (categoryTabs.SelectedTab == null ? "全部" : categoryTabs.SelectedTab.Text)
                : (primaryFilter.SelectedIndex > 0 ? primaryFilter.SelectedItem as string : "全部");
            string secondary = secondaryFilter.SelectedIndex > 0 ? secondaryFilter.SelectedItem as string : "全部";
            Entry nextSelection = null;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (Entry entry in allEntries)
            {
                if (favoritesOnly.Checked && !favorites.Contains(entry.Key)) continue;
                if (category != "全部" && entry.Category != category) continue;
                if (secondary != "全部" && entry.Field1 != secondary) continue;
                if (query.Length > 0 && entry.SearchText.IndexOf(query, StringComparison.Ordinal) < 0) continue;
                var item = new ListViewItem(new string[] { entry.Title, entry.Field1, entry.Category });
                item.Tag = entry;
                list.Items.Add(item);
                if (entry.Key == oldKey) nextSelection = entry;
            }
            list.EndUpdate();
            if (nextSelection == null && list.Items.Count > 0) nextSelection = list.Items[0].Tag as Entry;
            if (nextSelection != null)
            {
                foreach (ListViewItem item in list.Items)
                {
                    if (ReferenceEquals(item.Tag, nextSelection))
                    {
                        item.Selected = true;
                        item.EnsureVisible();
                        break;
                    }
                }
            }
            status.Text = string.Format("显示 {0} / 共 {1} 条 · 收藏 {2} 条",
                list.Items.Count, allEntries.Length, favorites.Count);
            countLabel.Text = string.Format("内置 {0} 条 · 收藏 {1} 条", allEntries.Length, favorites.Count);
            ShowSelected();
        }

        private Entry SelectedEntry()
        {
            if (list.SelectedItems.Count == 0) return null;
            return list.SelectedItems[0].Tag as Entry;
        }

        private void ShowSelected()
        {
            Entry entry = SelectedEntry();
            if (entry == null)
            {
                detailTitle.Text = "请选择左侧条目查看详情";
                detailCategory.Clear();
                foreach (TextBox box in detailFields) box.Clear();
                favoriteButton.Text = "加入收藏";
                favoriteButton.Enabled = false;
                return;
            }
            favoriteButton.Enabled = true;
            detailTitle.Text = entry.Title;
            detailCategory.Text = entry.Category;
            detailFields[0].Text = entry.Field1;
            detailFields[1].Text = entry.Field2;
            detailFields[2].Text = entry.Field3;
            favoriteButton.Text = favorites.Contains(entry.Key) ? "取消收藏" : "加入收藏";
        }

        private void ToggleFavorite()
        {
            Entry entry = SelectedEntry();
            if (entry == null) return;
            if (favorites.Contains(entry.Key)) favorites.Remove(entry.Key);
            else favorites.Add(entry.Key);
            SaveFavorites();
            RefreshList();
        }

        private void DeleteFavorite()
        {
            Entry entry = SelectedEntry();
            if (entry == null) return;
            if (!favorites.Contains(entry.Key))
            {
                MessageBox.Show("选中的条目尚未收藏。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult result = MessageBox.Show("确定从本机收藏中删除「" + entry.Title + "」吗？\n内置资料不会被删除。",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;
            favorites.Remove(entry.Key);
            SaveFavorites();
            RefreshList();
        }

        private void CopySelected(bool full)
        {
            Entry entry = SelectedEntry();
            if (entry == null)
            {
                MessageBox.Show("请先选择一条记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Clipboard.SetText(full ? entry.DetailText(config) : entry.DetailText(config));
                status.Text = "已复制：" + entry.Title;
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadFavorites()
        {
            favorites.Clear();
            try
            {
                if (!File.Exists(favoritePath)) return;
                foreach (string line in File.ReadAllLines(favoritePath, Encoding.UTF8))
                {
                    if (line.Length == 0) continue;
                    favorites.Add(ParseCsvLine(line)[0]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取收藏失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveFavorites()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(favoritePath));
                using (var writer = new StreamWriter(favoritePath, false, new UTF8Encoding(false)))
                {
                    foreach (Entry entry in allEntries)
                        if (favorites.Contains(entry.Key)) writer.WriteLine(EscapeCsv(entry.Key));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存收藏失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string EscapeCsv(string value)
        {
            if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string[] ParseCsvLine(string line)
        {
            var values = new List<string>();
            var value = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; }
                        else quoted = false;
                    }
                    else value.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { values.Add(value.ToString()); value.Length = 0; }
                else value.Append(c);
            }
            values.Add(value.ToString());
            return values.ToArray();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F)
            {
                search.Focus();
                search.SelectAll();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }
}
