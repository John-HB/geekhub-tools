using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace FoodCalorie
{
    public class FoodItem
    {
        public string Name;
        public double Kcal;      // 每 100g 热量
        public string Category;  // 主食/蛋白/蔬果/零食/自定义
        public bool IsCustom;
    }

    public class MainForm : Form
    {
        List<FoodItem> all = new List<FoodItem>();
        TextBox txtSearch, txtGrams;
        ListView lv;
        Label lblDetail, lblCalc;
        ComboBox cbCat;

        string CustomPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "食物热量速查", "custom_foods.csv");
        }

        // 内置食物表：名称|每100g热量kcal|分类（数据为常见均值，仅供参考）
        static readonly string[] BuiltIn = {
            "米饭(蒸)|116|主食","糙米饭|112|主食","馒头|223|主食","全麦面包|246|主食","白面包|283|主食",
            "面条(煮)|110|主食","挂面(干)|348|主食","米粉|109|主食","燕麦片|367|主食","玉米(鲜)|106|主食",
            "红薯|99|主食","紫薯|106|主食","土豆|77|主食","山药|56|主食","芋头|79|主食",
            "藜麦(煮)|120|主食","小米粥|46|主食","白粥|30|主食","饺子(猪肉)|240|主食","包子(猪肉)|227|主食",
            "油条|388|主食","煎饼|336|主食","蛋炒饭|186|主食","意大利面|158|主食","披萨|266|主食",
            "汉堡包|295|主食","三明治|250|主食","糯米饭|116|主食","荞麦面(干)|340|主食","通心粉|130|主食",
            "年糕|154|主食","烧麦|220|主食",
            "鸡胸肉|133|蛋白","鸡腿(去皮)|146|蛋白","鸡翅|194|蛋白","牛肉(瘦)|106|蛋白","牛肉(肥瘦)|125|蛋白",
            "猪肉(瘦)|143|蛋白","猪肉(五花)|568|蛋白","猪排骨|278|蛋白","羊肉|203|蛋白","三文鱼|139|蛋白",
            "鳕鱼|88|蛋白","带鱼|127|蛋白","鲈鱼|105|蛋白","虾|93|蛋白","蟹肉|62|蛋白","鱿鱼|84|蛋白",
            "鸡蛋|139|蛋白","鸡蛋白|60|蛋白","鸭蛋|180|蛋白","鹌鹑蛋|160|蛋白","豆腐|81|蛋白","豆浆|31|蛋白",
            "牛奶|54|蛋白","酸奶(全脂)|72|蛋白","奶酪|328|蛋白","黄豆|359|蛋白","豆腐干|140|蛋白",
            "猪肝|129|蛋白","培根|181|蛋白","火腿肠|212|蛋白","午餐肉|229|蛋白","鸡爪|254|蛋白","鸭脖|240|蛋白",
            "苹果|53|蔬果","香蕉|93|蔬果","橙子|48|蔬果","葡萄|45|蔬果","西瓜|26|蔬果","哈密瓜|34|蔬果",
            "草莓|32|蔬果","蓝莓|57|蔬果","芒果|35|蔬果","菠萝|44|蔬果","桃子|42|蔬果","梨|50|蔬果",
            "樱桃|46|蔬果","猕猴桃|61|蔬果","榴莲|150|蔬果","荔枝|71|蔬果","龙眼|71|蔬果","柚子|42|蔬果",
            "番茄|15|蔬果","黄瓜|16|蔬果","生菜|15|蔬果","菠菜|28|蔬果","西兰花|36|蔬果","胡萝卜|39|蔬果",
            "白菜|17|蔬果","芹菜|22|蔬果","韭菜|26|蔬果","茄子|23|蔬果","豆角|31|蔬果","青椒|22|蔬果",
            "洋葱|40|蔬果","香菇|26|蔬果","金针菇|32|蔬果","冬瓜|12|蔬果","南瓜|23|蔬果","莲藕|47|蔬果",
            "薯片|548|零食","巧克力|586|零食","冰淇淋|207|零食","蛋糕|348|零食","甜甜圈|428|零食",
            "饼干|435|零食","曲奇|502|零食","混合坚果|607|零食","花生|574|零食","核桃|646|零食",
            "瓜子(炒)|570|零食","爆米花|387|零食","山楂片|321|零食","果冻|70|零食","可乐|43|零食",
            "奶茶|55|零食","啤酒|32|零食","蜂蜜|321|零食","辣条|352|零食","蛋卷|544|零食","锅巴|554|零食",
            "薯条(炸)|312|零食","威化饼干|529|零食","话梅|262|零食","牛肉干|550|零食","猪肉脯|378|零食"
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "食物热量速查";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(760, 620);
            MinimumSize = new Size(700, 540);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(10) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var pnSearch = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
            pnSearch.Controls.Add(new Label { Text = "搜索：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtSearch = new TextBox { Width = 220 };
            txtSearch.TextChanged += (s, e) => RefreshList();
            pnSearch.Controls.Add(txtSearch);
            pnSearch.Controls.Add(new Label { Text = "分类：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            cbCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            cbCat.Items.AddRange(new object[] { "全部", "主食", "蛋白", "蔬果", "零食", "自定义" });
            cbCat.SelectedIndex = 0;
            cbCat.SelectedIndexChanged += (s, e) => RefreshList();
            pnSearch.Controls.Add(cbCat);
            var btnAdd = new Button { Text = "添加自定义食物", AutoSize = true };
            btnAdd.Click += (s, e) => AddCustom();
            var btnDel = new Button { Text = "删除选中自定义", AutoSize = true };
            btnDel.Click += (s, e) => DeleteCustom();
            pnSearch.Controls.Add(btnAdd);
            pnSearch.Controls.Add(btnDel);
            root.Controls.Add(pnSearch);

            lblDetail = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblDetail);

            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = true };
            lv.Columns.Add("食物名称", 220);
            lv.Columns.Add("每100g热量(kcal)", 130, HorizontalAlignment.Right);
            lv.Columns.Add("分类", 80);
            lv.SelectedIndexChanged += (s, e) => ShowDetail();
            root.Controls.Add(lv);

            var pnCalc = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            pnCalc.Controls.Add(new Label { Text = "份量换算，食用克数：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtGrams = new TextBox { Width = 90, Text = "100" };
            txtGrams.TextChanged += (s, e) => ShowDetail();
            pnCalc.Controls.Add(txtGrams);
            pnCalc.Controls.Add(new Label { Text = "g    ", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            lblCalc = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkGreen };
            pnCalc.Controls.Add(lblCalc);
            root.Controls.Add(pnCalc);

            Controls.Add(root);

            LoadBuiltIn();
            LoadCustom();
            RefreshList();
        }

        void LoadBuiltIn()
        {
            foreach (var line in BuiltIn)
            {
                var p = line.Split('|');
                if (p.Length < 3) continue;
                double v;
                if (!double.TryParse(p[1], NumberStyles.Any, CultureInfo.InvariantCulture, out v)) continue;
                all.Add(new FoodItem { Name = p[0], Kcal = v, Category = p[2], IsCustom = false });
            }
        }

        void LoadCustom()
        {
            try
            {
                if (!File.Exists(CustomPath())) return;
                foreach (var line in File.ReadAllLines(CustomPath(), Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var p = line.Split(',');
                    if (p.Length < 3) continue;
                    double v;
                    if (!double.TryParse(p[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v)) continue;
                    // 同名内置食物被自定义覆盖
                    var exist = all.Find(x => x.Name == p[0].Trim());
                    if (exist != null && !exist.IsCustom) { exist.Kcal = v; exist.Category = p[2].Trim(); exist.IsCustom = true; }
                    else all.Add(new FoodItem { Name = p[0].Trim(), Kcal = v, Category = p[2].Trim(), IsCustom = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取自定义食物失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void SaveCustom()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var f in all.Where(x => x.IsCustom))
                    sb.AppendLine(f.Name + "," + f.Kcal.ToString("0.##", CultureInfo.InvariantCulture) + "," + f.Category);
                File.WriteAllText(CustomPath(), sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存自定义食物失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void RefreshList()
        {
            string kw = txtSearch.Text.Trim();
            string cat = cbCat.SelectedIndex <= 0 ? null : cbCat.SelectedItem.ToString();
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var f in all)
            {
                if (cat != null && f.Category != cat) continue;
                if (kw.Length > 0 && (f.Name == null || !f.Name.Contains(kw))) continue;
                var row = new ListViewItem(f.Name);
                row.SubItems.Add(f.Kcal.ToString("0.#"));
                row.SubItems.Add(f.Category + (f.IsCustom ? "(自定义)" : ""));
                row.Tag = f;
                lv.Items.Add(row);
            }
            lv.EndUpdate();
            ShowDetail();
        }

        void ShowDetail()
        {
            if (lv.SelectedItems.Count == 0) { lblDetail.Text = "选中食物后显示详情"; lblCalc.Text = ""; return; }
            var f = (FoodItem)lv.SelectedItems[0].Tag;
            double grams;
            if (!double.TryParse(txtGrams.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out grams) || grams <= 0)
            {
                lblDetail.Text = string.Format("{0}：{1} kcal/100g（{2}）", f.Name, f.Kcal.ToString("0.#"), f.Category);
                lblCalc.Text = "请输入有效克数";
                lblCalc.ForeColor = Color.Red;
                return;
            }
            lblDetail.ForeColor = Color.DarkSlateBlue;
            double total = f.Kcal * grams / 100.0;
            lblDetail.Text = string.Format("{0}：{1} kcal/100g（{2}）", f.Name, f.Kcal.ToString("0.#"), f.Category);
            lblCalc.ForeColor = Color.DarkGreen;
            lblCalc.Text = string.Format("≈ {0:N1} kcal（约需慢跑 {1:F0} 分钟消耗）", total, total / 10.0);
        }

        void AddCustom()
        {
            using (var dlg = new AddFoodForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var exist = all.Find(x => x.Name == dlg.Result.Name);
                    if (exist != null) { exist.Kcal = dlg.Result.Kcal; exist.Category = dlg.Result.Category; exist.IsCustom = true; }
                    else all.Add(dlg.Result);
                    SaveCustom();
                    RefreshList();
                }
            }
        }

        void DeleteCustom()
        {
            if (lv.SelectedItems.Count == 0) { MessageBox.Show("请先选中要删除的自定义食物。", "提示"); return; }
            var f = (FoodItem)lv.SelectedItems[0].Tag;
            if (!f.IsCustom) { MessageBox.Show("内置食物不可删除，仅可覆盖同名自定义项。", "提示"); return; }
            if (MessageBox.Show("确定删除自定义食物「" + f.Name + "」吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            all.Remove(f);
            SaveCustom();
            RefreshList();
        }
    }

    public class AddFoodForm : Form
    {
        public FoodItem Result;
        TextBox txtName, txtKcal;
        ComboBox cbCat;
        Label lblMsg;

        public AddFoodForm()
        {
            Text = "添加自定义食物";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(400, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;

            var l1 = new Label { Text = "名称：", AutoSize = true, Location = new Point(20, 22) };
            txtName = new TextBox { Location = new Point(110, 18), Width = 200 };
            var l2 = new Label { Text = "热量(kcal/100g)：", AutoSize = true, Location = new Point(20, 56) };
            txtKcal = new TextBox { Location = new Point(110, 52), Width = 200 };
            var l3 = new Label { Text = "分类：", AutoSize = true, Location = new Point(20, 90) };
            cbCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(110, 86), Width = 200 };
            cbCat.Items.AddRange(new object[] { "主食", "蛋白", "蔬果", "零食" });
            cbCat.SelectedIndex = 0;
            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Location = new Point(110, 118) };
            var btnOk = new Button { Text = "保存", Location = new Point(110, 150), Width = 80 };
            btnOk.Click += (s, e) =>
            {
                string name = txtName.Text.Trim();
                double v;
                if (name.Length == 0 || name.Contains(",") || name.Contains("|"))
                { lblMsg.Text = "名称不能为空，且不能包含逗号或竖线"; return; }
                if (!double.TryParse(txtKcal.Text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v) || v < 0 || v > 900)
                { lblMsg.Text = "请输入有效热量（0-900 kcal/100g）"; return; }
                Result = new FoodItem { Name = name, Kcal = v, Category = cbCat.SelectedItem.ToString(), IsCustom = true };
                DialogResult = DialogResult.OK;
            };
            var btnCancel = new Button { Text = "取消", Location = new Point(210, 150), Width = 80, DialogResult = DialogResult.Cancel };
            Controls.AddRange(new Control[] { l1, txtName, l2, txtKcal, l3, cbCat, lblMsg, btnOk, btnCancel });
            AcceptButton = btnOk;
        }
    }
}
