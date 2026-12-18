using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PetCareCal
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "疫苗驱虫日历");

        class Pet { public string Name, Species; public DateTime Birth; }
        class Care { public string Pet, Type; public DateTime Date; public int Days; }

        TextBox txtPetName;
        RadioButton rbCat, rbDog;
        DateTimePicker dtpBirth, dtpCare;
        ComboBox cbPet, cbType;
        TextBox txtDays;
        ListBox lstPets;
        ListView lv;
        Label lblMsg;
        readonly List<Pet> pets = new List<Pet>();
        readonly List<Care> cares = new List<Care>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "疫苗驱虫日历";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(720, 780);
            MinimumSize = new Size(700, 740);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            // 宠物管理
            var gbPet = new GroupBox { Text = "宠物管理", Width = 660, Height = 136, Margin = new Padding(0, 2, 0, 2) };
            gbPet.Controls.Add(new Label { Text = "名字：", AutoSize = true, Location = new Point(12, 26) });
            txtPetName = new TextBox { Width = 100, Location = new Point(60, 23) };
            gbPet.Controls.Add(txtPetName);
            rbCat = new RadioButton { Text = "猫", AutoSize = true, Location = new Point(172, 24), Checked = true };
            gbPet.Controls.Add(rbCat);
            rbDog = new RadioButton { Text = "狗", AutoSize = true, Location = new Point(214, 24) };
            gbPet.Controls.Add(rbDog);
            gbPet.Controls.Add(new Label { Text = "生日：", AutoSize = true, Location = new Point(268, 26) });
            dtpBirth = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Location = new Point(312, 23) };
            dtpBirth.Value = DateTime.Today.AddYears(-1);
            gbPet.Controls.Add(dtpBirth);
            var btnAddPet = new Button { Text = "添加宠物", Width = 84, Height = 27, Location = new Point(436, 21) };
            btnAddPet.Click += (s, e) => AddPet();
            gbPet.Controls.Add(btnAddPet);
            var btnDelPet = new Button { Text = "删除选中宠物", Width = 110, Height = 27, Location = new Point(530, 21) };
            btnDelPet.Click += (s, e) => DelPet();
            gbPet.Controls.Add(btnDelPet);
            lstPets = new ListBox { Location = new Point(12, 54), Width = 632, Height = 70 };
            gbPet.Controls.Add(lstPets);
            root.Controls.Add(gbPet);

            // 养护记录
            var gbCare = new GroupBox { Text = "登记养护记录（疫苗 / 驱虫）", Width = 660, Height = 96, Margin = new Padding(0, 2, 0, 2) };
            gbCare.Controls.Add(new Label { Text = "宠物：", AutoSize = true, Location = new Point(12, 30) });
            cbPet = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Location = new Point(60, 26) };
            gbCare.Controls.Add(cbPet);
            gbCare.Controls.Add(new Label { Text = "项目：", AutoSize = true, Location = new Point(184, 30) });
            cbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Location = new Point(232, 26) };
            cbType.Items.AddRange(new object[] { "疫苗", "体内驱虫", "体外驱虫" });
            cbType.SelectedIndex = 0;
            cbType.SelectedIndexChanged += (s, e) => DefaultDays();
            gbCare.Controls.Add(cbType);
            gbCare.Controls.Add(new Label { Text = "上次日期：", AutoSize = true, Location = new Point(356, 30) });
            dtpCare = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Location = new Point(424, 26) };
            gbCare.Controls.Add(dtpCare);
            gbCare.Controls.Add(new Label { Text = "周期(天)：", AutoSize = true, Location = new Point(12, 62) });
            txtDays = new TextBox { Width = 60, Location = new Point(84, 58), Text = "365" };
            gbCare.Controls.Add(txtDays);
            var btnAddCare = new Button { Text = "登记记录", Width = 90, Height = 27, Location = new Point(160, 55) };
            btnAddCare.Click += (s, e) => AddCare();
            gbCare.Controls.Add(btnAddCare);
            var btnDelCare = new Button { Text = "删除选中记录", Width = 110, Height = 27, Location = new Point(262, 55) };
            btnDelCare.Click += (s, e) => DelCare();
            gbCare.Controls.Add(btnDelCare);
            root.Controls.Add(gbCare);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg);

            // 应做安排
            lv = new ListView { Width = 660, Height = 300, View = View.Details, FullRowSelect = true, GridLines = true, Margin = new Padding(0, 4, 0, 0) };
            lv.Columns.Add("宠物", 100);
            lv.Columns.Add("项目", 110);
            lv.Columns.Add("上次日期", 110);
            lv.Columns.Add("周期(天)", 90);
            lv.Columns.Add("下次应做", 110);
            lv.Columns.Add("剩余天数", 110);
            root.Controls.Add(lv);

            root.Controls.Add(new Label
            {
                Text = "排序按下次应做日期从近到远；红色 = 7 天内临期，橙色 = 已逾期。周期参考：狂犬疫苗 365 天、\r\n猫三联/犬四联年复种 365 天、体内驱虫 90 天、体外驱虫 30 天（具体遵医嘱）。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            lstPets.SelectedIndexChanged += (s, e) =>
            {
                if (lstPets.SelectedIndex >= 0 && lstPets.SelectedIndex < pets.Count && cbPet.Items.Count > lstPets.SelectedIndex)
                    cbPet.SelectedIndex = lstPets.SelectedIndex;
            };

            LoadData();
            RefreshPets();
            RefreshList();
        }

        void AddPet()
        {
            lblMsg.Text = "";
            string name = txtPetName.Text.Trim();
            if (name.Length == 0) { lblMsg.Text = "请输入宠物名字"; return; }
            if (dtpBirth.Value.Date > DateTime.Today) { lblMsg.Text = "生日不能晚于今天"; return; }
            pets.Add(new Pet { Name = name, Species = rbCat.Checked ? "猫" : "狗", Birth = dtpBirth.Value.Date });
            txtPetName.Text = "";
            Save();
            RefreshPets();
        }

        void DelPet()
        {
            if (lstPets.SelectedIndex < 0) { lblMsg.Text = "请先在列表中选中要删除的宠物"; return; }
            string name = pets[lstPets.SelectedIndex].Name;
            if (MessageBox.Show("确定删除宠物「" + name + "」及其全部养护记录吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int idx = lstPets.SelectedIndex;
            pets.RemoveAt(idx);
            cares.RemoveAll(c => c.Pet == name);
            Save();
            RefreshPets();
            RefreshList();
        }

        void AddCare()
        {
            lblMsg.Text = "";
            if (cbPet.SelectedIndex < 0) { lblMsg.Text = "请先添加宠物并选择"; return; }
            int days;
            if (!int.TryParse(txtDays.Text.Trim(), out days) || days < 1 || days > 3650)
            { lblMsg.Text = "周期请输入 1-3650 的天数"; return; }
            if (dtpCare.Value.Date > DateTime.Today) { lblMsg.Text = "上次日期不能晚于今天"; return; }
            string pet = cbPet.Text, type = cbType.Text;
            cares.RemoveAll(c => c.Pet == pet && c.Type == type);   // 同宠物同项目覆盖为最新一次
            cares.Add(new Care { Pet = pet, Type = type, Date = dtpCare.Value.Date, Days = days });
            Save();
            RefreshList();
        }

        void DelCare()
        {
            if (lv.SelectedItems.Count == 0) { lblMsg.Text = "请先选中下方要删除的记录"; return; }
            var it = lv.SelectedItems[0];
            if (MessageBox.Show("确定删除该记录吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int idx = (int)it.Tag;
            if (idx >= 0 && idx < cares.Count) cares.RemoveAt(idx);
            Save();
            RefreshList();
        }

        void DefaultDays()
        {
            if (cbType.Text == "疫苗") txtDays.Text = "365";
            else if (cbType.Text == "体内驱虫") txtDays.Text = "90";
            else txtDays.Text = "30";
        }

        void RefreshPets()
        {
            lstPets.BeginUpdate();
            lstPets.Items.Clear();
            cbPet.Items.Clear();
            foreach (var p in pets)
            {
                string s = p.Name + "（" + p.Species + "，生日 " + p.Birth.ToString("yyyy-MM-dd") + "）";
                lstPets.Items.Add(s);
                cbPet.Items.Add(p.Name);
            }
            lstPets.EndUpdate();
            if (cbPet.Items.Count > 0) cbPet.SelectedIndex = 0;
        }

        void RefreshList()
        {
            var items = new List<Tuple<Care, DateTime, int>>();
            foreach (var c in cares)
            {
                DateTime next = c.Date.AddDays(c.Days);
                int remain = (int)(next - DateTime.Today).TotalDays;
                items.Add(Tuple.Create(c, next, remain));
            }
            items.Sort((a, b) => a.Item2.CompareTo(b.Item2));   // 下次应做从近到远

            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var t in items)
            {
                var c = t.Item1;
                var it = new ListViewItem(c.Pet);
                it.SubItems.Add(c.Type);
                it.SubItems.Add(c.Date.ToString("yyyy-MM-dd"));
                it.SubItems.Add(c.Days.ToString());
                it.SubItems.Add(t.Item2.ToString("yyyy-MM-dd"));
                string remainText = t.Item3 < 0 ? "已逾期 " + (-t.Item3) + " 天" : (t.Item3 == 0 ? "今天" : t.Item3 + " 天");
                it.SubItems.Add(remainText);
                it.Tag = cares.IndexOf(c);
                if (t.Item3 < 0) it.ForeColor = Color.DarkOrange;      // 逾期橙标
                else if (t.Item3 <= 7) it.ForeColor = Color.Red;       // 临期红标
                lv.Items.Add(it);
            }
            lv.EndUpdate();
        }

        // ---------- 持久化（CSV，手写转义） ----------
        static string Esc(string s)
        {
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        static string[] ParseLine(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQ)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQ = false;
                    }
                    else cur.Append(c);
                }
                else
                {
                    if (c == '"') inQ = true;
                    else if (c == ',') { list.Add(cur.ToString()); cur.Length = 0; }
                    else cur.Append(c);
                }
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                foreach (var p in pets)
                    sb.AppendLine(Esc(p.Name) + "," + Esc(p.Species) + "," + p.Birth.ToString("yyyy-MM-dd"));
                File.WriteAllText(Path.Combine(DataDir, "pets.csv"), sb.ToString(), Encoding.UTF8);

                var sb2 = new StringBuilder();
                foreach (var c in cares)
                    sb2.AppendLine(Esc(c.Pet) + "," + Esc(c.Type) + "," + c.Date.ToString("yyyy-MM-dd") + "," + c.Days);
                File.WriteAllText(Path.Combine(DataDir, "cares.csv"), sb2.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        void LoadData()
        {
            try
            {
                string f = Path.Combine(DataDir, "pets.csv");
                if (File.Exists(f))
                {
                    foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                    {
                        var p = ParseLine(line);
                        if (p.Length < 3) continue;
                        DateTime d;
                        if (DateTime.TryParseExact(p[2], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d))
                            pets.Add(new Pet { Name = p[0], Species = p[1], Birth = d });
                    }
                }
                string f2 = Path.Combine(DataDir, "cares.csv");
                if (File.Exists(f2))
                {
                    foreach (var line in File.ReadAllLines(f2, Encoding.UTF8))
                    {
                        var p = ParseLine(line);
                        if (p.Length < 4) continue;
                        DateTime d;
                        int days;
                        if (DateTime.TryParseExact(p[2], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d) &&
                            int.TryParse(p[3], out days))
                            cares.Add(new Care { Pet = p[0], Type = p[1], Date = d, Days = days });
                    }
                }
            }
            catch { }
        }
    }
}
