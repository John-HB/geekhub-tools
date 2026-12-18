using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LedgerTool
{
    public class Record
    {
        public DateTime Date;
        public string Type;     // 收入 / 支出
        public string Category;
        public double Amount;
        public string Note;
    }

    public class Store
    {
        public List<Record> Records = new List<Record>();
        public List<string> Categories = new List<string>();

        public static string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "个人记账本");
        }

        static string Csv(string s)
        {
            s = s ?? "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        static string UnCsv(string s)
        {
            return (s ?? "").Replace("\"\"", "\"");
        }

        public void LoadAll()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                string catPath = Path.Combine(Dir(), "categories.csv");
                if (File.Exists(catPath))
                {
                    var cats = File.ReadAllLines(catPath, Encoding.UTF8)
                        .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList();
                    if (cats.Count > 0) Categories = cats;
                }
                if (Categories.Count == 0)
                    Categories = new List<string> { "餐饮", "交通", "购物", "居住", "娱乐", "医疗", "工资", "其他" };

                string path = Path.Combine(Dir(), "records.csv");
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (var line in lines.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var p = ParseCsvLine(line);
                    if (p.Length < 5) continue;
                    DateTime d; double amt;
                    if (!DateTime.TryParseExact(p[0], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d)) continue;
                    if (!double.TryParse(p[3].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out amt)) continue;
                    Records.Add(new Record { Date = d, Type = p[1].Trim(), Category = UnCsv(p[2]).Trim(), Amount = amt, Note = UnCsv(p[4]) });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取记账数据失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        static string[] ParseCsvLine(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else cur.Append(c);
                }
                else if (c == '"') inQuote = true;
                else if (c == ',') { list.Add(cur.ToString()); cur.Clear(); }
                else cur.Append(c);
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        public bool SaveAll(out string err)
        {
            err = null;
            try
            {
                Directory.CreateDirectory(Dir());
                var sb = new StringBuilder();
                sb.AppendLine("date,type,category,amount,note");
                foreach (var r in Records.OrderByDescending(x => x.Date))
                    sb.AppendLine(r.Date.ToString("yyyy-MM-dd") + "," + Csv(r.Type) + "," + Csv(r.Category) + "," +
                        r.Amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "," + Csv(r.Note));
                File.WriteAllText(Path.Combine(Dir(), "records.csv"), sb.ToString(), Encoding.UTF8);

                File.WriteAllLines(Path.Combine(Dir(), "categories.csv"), Categories, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                return false;
            }
        }
    }

    public class MainForm : Form
    {
        Store store;
        ComboBox cbMonth;
        ListView lv;
        Label lblSummary;
        CategoryBarPanel pnBars;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "个人记账本";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(860, 640);
            MinimumSize = new Size(780, 560);
            StartPosition = FormStartPosition.CenterScreen;

            store = new Store();
            store.LoadAll();

            var pnTop = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(8, 8, 0, 0) };
            cbMonth = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            cbMonth.SelectedIndexChanged += (s, e) => RefreshList();
            var btnAdd = new Button { Text = "添加记录", AutoSize = true };
            btnAdd.Click += (s, e) => AddRecord();
            var btnDel = new Button { Text = "删除选中", AutoSize = true };
            btnDel.Click += (s, e) => DeleteSelected();
            var btnCat = new Button { Text = "分类设置", AutoSize = true };
            btnCat.Click += (s, e) => ManageCategories();
            var btnExport = new Button { Text = "导出 CSV", AutoSize = true };
            btnExport.Click += (s, e) => ExportCsv();
            pnTop.Controls.Add(new Label { Text = "月份筛选：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            pnTop.Controls.Add(cbMonth);
            pnTop.Controls.Add(btnAdd);
            pnTop.Controls.Add(btnDel);
            pnTop.Controls.Add(btnCat);
            pnTop.Controls.Add(btnExport);

            lblSummary = new Label { Dock = DockStyle.Top, Height = 24, AutoSize = false, Padding = new Padding(10, 4, 0, 0), ForeColor = Color.DarkSlateBlue };

            pnBars = new CategoryBarPanel { Dock = DockStyle.Fill };

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("日期", 90);
            lv.Columns.Add("类型", 60);
            lv.Columns.Add("分类", 80);
            lv.Columns.Add("金额(元)", 100, HorizontalAlignment.Right);
            lv.Columns.Add("备注", 400);

            // 底部：分类占比条形图；中部：记录列表；顶部：汇总标签 + 工具栏
            var pnBottom = new Panel { Dock = DockStyle.Bottom, Height = 130 };
            pnBars.Parent = pnBottom;
            pnBars.Dock = DockStyle.Fill;
            pnBottom.Controls.Add(pnBars);

            Controls.Add(pnBottom);
            Controls.Add(lblSummary);
            Controls.Add(pnTop);
            Controls.Add(lv);
            lv.BringToFront(); // 修正 Dock 顺序

            RebuildMonths();
            RefreshList();
        }

        void RebuildMonths()
        {
            int sel = cbMonth.SelectedIndex;
            cbMonth.Items.Clear();
            var months = store.Records.Select(r => r.Date.ToString("yyyy-MM")).Distinct().OrderByDescending(x => x).ToList();
            cbMonth.Items.Add("全部月份");
            foreach (var m in months) cbMonth.Items.Add(m);
            if (sel >= 0 && sel < cbMonth.Items.Count) cbMonth.SelectedIndex = sel;
            else cbMonth.SelectedIndex = 0;
        }

        IEnumerable<Record> Filtered()
        {
            if (cbMonth.SelectedIndex <= 0) return store.Records.OrderByDescending(r => r.Date);
            string m = cbMonth.SelectedItem.ToString();
            return store.Records.Where(r => r.Date.ToString("yyyy-MM") == m).OrderByDescending(r => r.Date);
        }

        void RefreshList()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            double income = 0, expense = 0;
            var catSum = new SortedDictionary<string, double>();
            foreach (var r in Filtered())
            {
                var row = new ListViewItem(r.Date.ToString("yyyy-MM-dd"));
                row.SubItems.Add(r.Type);
                row.SubItems.Add(r.Category);
                row.SubItems.Add((r.Type == "收入" ? "+" : "-") + r.Amount.ToString("N2"));
                row.SubItems.Add(r.Note ?? "");
                row.BackColor = r.Type == "收入" ? Color.FromArgb(235, 248, 235) : Color.White;
                row.Tag = r;
                lv.Items.Add(row);
                if (r.Type == "收入") income += r.Amount;
                else
                {
                    expense += r.Amount;
                    if (!catSum.ContainsKey(r.Category)) catSum[r.Category] = 0;
                    catSum[r.Category] += r.Amount;
                }
            }
            lv.EndUpdate();
            lblSummary.Text = string.Format("总收入：{0:N2} 元    总支出：{1:N2} 元    结余：{2:N2} 元    （{3} 条记录）",
                income, expense, income - expense, lv.Items.Count);
            pnBars.SetData(catSum, expense);
        }

        void AddRecord()
        {
            using (var dlg = new AddRecordForm(store.Categories))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    store.Records.Add(dlg.Result);
                    string err;
                    if (!store.SaveAll(out err))
                    {
                        MessageBox.Show("保存失败：" + err, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    RebuildMonths();
                    RefreshList();
                }
            }
        }

        void DeleteSelected()
        {
            if (lv.SelectedItems.Count == 0) { MessageBox.Show("请先在列表中选中要删除的记录。", "提示"); return; }
            if (MessageBox.Show(string.Format("确定删除选中的 {0} 条记录吗？删除后不可恢复。", lv.SelectedItems.Count),
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (ListViewItem it in lv.SelectedItems)
                store.Records.Remove((Record)it.Tag);
            string err;
            if (!store.SaveAll(out err))
            {
                MessageBox.Show("保存失败：" + err, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            RebuildMonths();
            RefreshList();
        }

        void ManageCategories()
        {
            using (var dlg = new CategoryManageForm(store.Categories))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string err;
                    store.SaveAll(out err);
                    RefreshList();
                }
            }
        }

        void ExportCsv()
        {
            try
            {
                var list = Filtered().ToList();
                if (list.Count == 0) { MessageBox.Show("当前筛选下没有可导出的记录。", "提示"); return; }
                using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "记账明细_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
                {
                    if (dlg.ShowDialog() != DialogResult.OK) return;
                    var sb = new StringBuilder();
                    sb.AppendLine("日期,类型,分类,金额(元),备注");
                    foreach (var r in list)
                        sb.AppendLine(r.Date.ToString("yyyy-MM-dd") + "," + Escape(r.Type) + "," + Escape(r.Category) + "," +
                            r.Amount.ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + "," + Escape(r.Note));
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("已导出到：\n" + dlg.FileName, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static string Escape(string s)
        {
            s = s ?? "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n")) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }

    // 分类支出占比：文本 + 简单条形
    public class CategoryBarPanel : Panel
    {
        SortedDictionary<string, double> data = new SortedDictionary<string, double>();
        double total;

        public CategoryBarPanel() { DoubleBuffered = true; }

        public void SetData(SortedDictionary<string, double> d, double expenseTotal)
        {
            data = d; total = expenseTotal;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.White);
            g.DrawString(total <= 0 ? "暂无支出记录" : "支出分类占比：", Font, Brushes.Gray, 10, 4);
            if (total <= 0 || data.Count == 0) return;
            int y = 26;
            var colors = new[] { Color.SteelBlue, Color.IndianRed, Color.SeaGreen, Color.DarkOrange, Color.MediumPurple, Color.Teal, Color.Goldenrod, Color.RosyBrown, Color.SlateGray };
            int i = 0;
            foreach (var kv in data.OrderByDescending(x => x.Value))
            {
                double pct = kv.Value / total;
                string label = string.Format("{0}  {1:N2} 元  {2:P1}", kv.Key, kv.Value, pct);
                g.DrawString(label, Font, Brushes.Black, 10, y);
                float maxW = Width - 240;
                if (maxW > 50)
                {
                    var brush = new SolidBrush(colors[i % colors.Length]);
                    g.FillRectangle(brush, 200, y + 3, (float)(maxW * pct), 13);
                    brush.Dispose();
                }
                y += 22;
                i++;
                if (y > Height - 20) break;
            }
        }
    }

    // 添加/编辑记录对话框
    public class AddRecordForm : Form
    {
        public Record Result;
        DateTimePicker dtp;
        ComboBox cbType, cbCat;
        TextBox txtAmount, txtNote;
        Label lblMsg;

        public AddRecordForm(List<string> categories)
        {
            Text = "添加记录";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(420, 320);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;

            var lbl = new Label { Text = "日期：", AutoSize = true, Location = new Point(20, 22) };
            dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Location = new Point(110, 18), Width = 200 };
            Controls.Add(lbl); Controls.Add(dtp);

            var l2 = new Label { Text = "类型：", AutoSize = true, Location = new Point(20, 56) };
            cbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(110, 52), Width = 200 };
            cbType.Items.AddRange(new object[] { "支出", "收入" });
            cbType.SelectedIndex = 0;
            Controls.Add(l2); Controls.Add(cbType);

            var l3 = new Label { Text = "分类：", AutoSize = true, Location = new Point(20, 90) };
            cbCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(110, 86), Width = 200 };
            foreach (var c in categories) cbCat.Items.Add(c);
            cbCat.SelectedIndex = Math.Min(cbCat.Items.Count - 1, 0);
            Controls.Add(l3); Controls.Add(cbCat);

            var l4 = new Label { Text = "金额(元)：", AutoSize = true, Location = new Point(20, 124) };
            txtAmount = new TextBox { Location = new Point(110, 120), Width = 200 };
            Controls.Add(l4); Controls.Add(txtAmount);

            var l5 = new Label { Text = "备注：", AutoSize = true, Location = new Point(20, 158) };
            txtNote = new TextBox { Location = new Point(110, 154), Width = 260 };
            Controls.Add(l5); Controls.Add(txtNote);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Location = new Point(110, 190) };
            Controls.Add(lblMsg);

            var btnOk = new Button { Text = "保存", Location = new Point(110, 225), Width = 80 };
            btnOk.Click += (s, e) =>
            {
                double amt;
                if (!double.TryParse(txtAmount.Text.Trim(), out amt) || amt <= 0)
                { lblMsg.Text = "请输入大于 0 的金额"; return; }
                Result = new Record { Date = dtp.Value.Date, Type = cbType.SelectedItem.ToString(), Category = cbCat.SelectedItem.ToString(), Amount = amt, Note = txtNote.Text.Trim() };
                DialogResult = DialogResult.OK;
            };
            var btnCancel = new Button { Text = "取消", Location = new Point(210, 225), Width = 80, DialogResult = DialogResult.Cancel };
            Controls.Add(btnOk); Controls.Add(btnCancel);
        }
    }

    // 分类增删
    public class CategoryManageForm : Form
    {
        ListBox lb;
        TextBox txtNew;
        List<string> cats;

        public CategoryManageForm(List<string> categories)
        {
            cats = categories;
            Text = "分类设置";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(380, 400);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;

            lb = new ListBox { Location = new Point(16, 14), Size = new Size(180, 300) };
            foreach (var c in cats) lb.Items.Add(c);
            Controls.Add(lb);

            var btnDel = new Button { Text = "删除选中", Location = new Point(210, 14), Width = 130 };
            btnDel.Click += (s, e) =>
            {
                if (lb.SelectedIndex < 0) { MessageBox.Show("请先选中分类。", "提示"); return; }
                if (MessageBox.Show("确定删除分类「" + lb.SelectedItem + "」？（已有记录中的该分类不会改名）", "确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cats.Remove(lb.SelectedItem.ToString());
                    lb.Items.RemoveAt(lb.SelectedIndex);
                }
            };
            txtNew = new TextBox { Location = new Point(210, 60), Width = 130 };
            var btnAdd = new Button { Text = "添加分类", Location = new Point(210, 95), Width = 130 };
            btnAdd.Click += (s, e) =>
            {
                string name = txtNew.Text.Trim();
                if (name.Length == 0 || name.Contains(",")) { MessageBox.Show("分类名不能为空且不能包含逗号。", "输入无效"); return; }
                if (cats.Contains(name)) { MessageBox.Show("该分类已存在。", "提示"); return; }
                cats.Add(name);
                lb.Items.Add(name);
                txtNew.Clear();
            };
            var btnOk = new Button { Text = "完成", Location = new Point(210, 330), Width = 130 };
            btnOk.Click += (s, e) => DialogResult = DialogResult.OK;
            Controls.Add(btnDel); Controls.Add(txtNew); Controls.Add(btnAdd); Controls.Add(btnOk);
            AcceptButton = btnOk;
        }
    }
}
