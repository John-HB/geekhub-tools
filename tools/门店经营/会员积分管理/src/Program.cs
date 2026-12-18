using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MemberPoints
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("操作失败：" + e.Exception.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + ((Exception)e.ExceptionObject).Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal sealed class Member
    {
        public string Id, Name, Last4;
        public int Initial;
        public string Masked { get { return "****" + Last4; } }
    }
    internal sealed class Change
    {
        public string Id, MemberId, Date, Type, Note;
        public int Amount;
    }

    internal sealed class MainForm : Form
    {
        private readonly List<Member> members = new List<Member>();
        private readonly List<Change> changes = new List<Change>();
        private readonly DataGridView memberGrid = new DataGridView(), changeGrid = new DataGridView();
        private readonly TextBox memberName = new TextBox(), last4 = new TextBox(), initial = new TextBox(), amount = new TextBox(), note = new TextBox(), search = new TextBox();
        private readonly ComboBox changeType = new ComboBox();
        private readonly DateTimePicker date = new DateTimePicker();
        private readonly Label error = new Label(), status = new Label(), total = new Label();
        private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "会员积分管理");
        private string memberFile, changeFile;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            memberFile = Path.Combine(folder, "members.csv"); changeFile = Path.Combine(folder, "changes.csv");
            Text = "会员积分管理"; Width = 1150; Height = 780; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "会员积分管理", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "仅保存手机号后四位并脱敏显示；充值与赠送增加积分，消费扣减积分。", AutoSize = true, Location = new Point(20, 50) };
            var g1 = new GroupBox { Text = "新增会员", Location = new Point(20, 88), Size = new Size(1080, 112) };
            AddTo(g1, "姓名", 18, 48, memberName, 170); AddTo(g1, "手机号后四位", 208, 48, last4, 130); AddTo(g1, "初始积分", 358, 48, initial, 120);
            var addMember = new Button { Text = "添加会员", Location = new Point(500, 45), Size = new Size(110, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var deleteMember = new Button { Text = "删除选中会员", Location = new Point(624, 45), Size = new Size(130, 32) };
            g1.Controls.Add(addMember); g1.Controls.Add(deleteMember);
            var g2 = new GroupBox { Text = "积分变动（作用于上方选中的会员）", Location = new Point(20, 212), Size = new Size(1080, 100) };
            AddTo(g2, "类型", 18, 48, changeType, 105); AddTo(g2, "积分数", 139, 48, amount, 110); AddTo(g2, "日期", 265, 48, date, 130); AddTo(g2, "备注", 411, 48, note, 260);
            var addChange = new Button { Text = "记一笔变动", Location = new Point(690, 45), Size = new Size(120, 32), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var deleteChange = new Button { Text = "删除选中变动", Location = new Point(824, 45), Size = new Size(130, 32) };
            g2.Controls.Add(addChange); g2.Controls.Add(deleteChange); changeType.Items.AddRange(new object[] { "充值", "消费", "赠送" }); changeType.SelectedIndex = 0;
            var ml = new Label { Text = "会员余额表", Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), Location = new Point(20, 324), AutoSize = true };
            search.SetBounds(230, 318, 240, 27); var exportMembers = new Button { Text = "导出余额表", Location = new Point(484, 316), Size = new Size(110, 32) };
            var exportChanges = new Button { Text = "导出变动明细", Location = new Point(606, 316), Size = new Size(120, 32) };
            memberGrid.SetBounds(20, 358, 570, 270); changeGrid.SetBounds(610, 358, 490, 270);
            SetupGrid(memberGrid, new[] { "姓名", "手机号", "当前积分" }, new[] { "Name", "Masked", "Balance" }, new[] { 30, 35, 35 });
            SetupGrid(changeGrid, new[] { "姓名", "日期", "类型", "积分", "备注" }, new[] { "MemberName", "Date", "Type", "Amount", "Note" }, new[] { 18, 18, 14, 16, 34 });
            error.SetBounds(20, 640, 1080, 28); error.ForeColor = Color.Red;
            total.SetBounds(20, 675, 520, 30); total.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold); total.ForeColor = Color.FromArgb(0, 100, 70);
            status.SetBounds(20, 720, 1080, 25);
            Controls.AddRange(new Control[] { title, intro, g1, g2, ml, memberGrid, changeGrid, error, total, status });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font;
            memberGrid.CellFormatting += delegate { if (memberGrid.CurrentRow != null && memberGrid.CurrentRow.DataBoundItem is Member) RefreshTotals(); };
            memberGrid.SelectionChanged += delegate { RefreshChangeView(); };
            addMember.Click += delegate { AddMember(); }; deleteMember.Click += DeleteMember; addChange.Click += delegate { AddChange(); }; deleteChange.Click += DeleteChange;
            exportMembers.Click += ExportMembers; exportChanges.Click += ExportChanges; search.TextChanged += delegate { RefreshMembers(); };
            Load += delegate { LoadAll(); ApplyFont(); RefreshMembers(); RefreshChangeView(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); }
        private void SetupGrid(DataGridView g, string[] headers, string[] fields, int[] weights)
        {
            g.AutoGenerateColumns = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; g.ReadOnly = true; g.AllowUserToAddRows = false; g.MultiSelect = false; g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.RowHeadersVisible = false;
            for (int i = 0; i < headers.Length; i++) g.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = headers[i], DataPropertyName = fields[i], FillWeight = weights[i] });
        }

        private void LoadAll()
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(memberFile)) foreach (var f in File.ReadAllLines(memberFile).Skip(1).Select(Split)) if (f.Length >= 4) members.Add(new Member { Id = f[0], Name = f[1], Last4 = f[2], Initial = int.Parse(f[3]) });
                if (File.Exists(changeFile)) foreach (var f in File.ReadAllLines(changeFile).Skip(1).Select(Split)) if (f.Length >= 6) changes.Add(new Change { Id = f[0], MemberId = f[1], Date = f[2], Type = f[3], Amount = int.Parse(f[4]), Note = f[5] });
            }
            catch (Exception ex) { error.Text = "数据读取失败：" + ex.Message; }
        }

        private int Balance(Member m) { return m.Initial + changes.Where(x => x.MemberId == m.Id).Sum(x => x.Amount); }

        private void RefreshMembers()
        {
            string key = search.Text.Trim();
            memberGrid.DataSource = members.Where(x => (x.Name + " " + x.Masked).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0).Select(x => new { x.Name, x.Masked, Balance = Balance(x) }).ToList();
            RefreshTotals();
        }

        private void RefreshTotals()
        {
            var m = memberGrid.CurrentRow == null ? null : memberGrid.CurrentRow.DataBoundItem;
            if (m != null) total.Text = "会员总数：" + members.Count + "　总积分：" + members.Sum(Balance);
        }

        private void RefreshChangeView()
        {
            if (memberGrid.CurrentRow == null) { changeGrid.DataSource = null; return; }
            string name = memberGrid.CurrentRow.Cells[0].Value as string;
            var m = members.FirstOrDefault(x => x.Name == name); if (m == null) return;
            changeGrid.DataSource = changes.Where(x => x.MemberId == m.Id).OrderByDescending(x => x.Date).Select(x => new { MemberName = m.Name, x.Date, x.Type, x.Amount, x.Note }).ToList();
        }

        private void AddMember()
        {
            string n = memberName.Text.Trim(), p = last4.Text.Trim(); int init;
            if (n.Length < 1 || n.Length > 30) { error.Text = "会员姓名须为 1～30 个字符。"; return; }
            if (p.Length != 4 || !p.All(char.IsDigit)) { error.Text = "手机号后四位必须恰好是 4 位数字。"; return; }
            if (!int.TryParse(initial.Text, out init) || init < 0 || init > 100000000) { error.Text = "初始积分须为 0～100000000 的整数。"; return; }
            if (members.Any(x => x.Name == n && x.Last4 == p)) { error.Text = "该会员姓名和手机号后四位已存在。"; return; }
            members.Add(new Member { Id = Guid.NewGuid().ToString("N"), Name = n, Last4 = p, Initial = init }); SaveMembers(); error.Text = "";
            memberName.Text = last4.Text = initial.Text = ""; RefreshMembers();
        }

        private void SaveMembers()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,姓名,手机号后四位,初始积分\r\n"); foreach (var m in members) sb.AppendLine(string.Join(",", Csv(m.Id), Csv(m.Name), m.Last4, m.Initial)); File.WriteAllText(memberFile, sb.ToString(), Encoding.UTF8);
        }
        private void SaveChanges()
        {
            Directory.CreateDirectory(folder); var sb = new StringBuilder("编号,会员编号,日期,类型,积分,备注\r\n"); foreach (var c in changes) sb.AppendLine(string.Join(",", Csv(c.Id), Csv(c.MemberId), Csv(c.Date), Csv(c.Type), c.Amount, Csv(c.Note))); File.WriteAllText(changeFile, sb.ToString(), Encoding.UTF8);
        }

        private void AddChange()
        {
            var selected = memberGrid.CurrentRow == null ? null : memberGrid.CurrentRow.DataBoundItem;
            if (selected == null) { error.Text = "请先在会员余额表中选择会员。"; return; }
            string name = memberGrid.CurrentRow.Cells[0].Value as string; var m = members.First(x => x.Name == name); int a;
            if (!int.TryParse(amount.Text, out a) || a <= 0 || a > 100000000) { error.Text = "积分数须为 1～100000000 的整数。"; return; }
            int delta = changeType.SelectedIndex == 1 ? -a : a;
            if (Balance(m) + delta < 0) { error.Text = "积分余额不足，不能完成这笔消费。"; return; }
            changes.Add(new Change { Id = Guid.NewGuid().ToString("N"), MemberId = m.Id, Date = date.Value.ToString("yyyy-MM-dd"), Type = changeType.Text, Amount = delta, Note = note.Text.Trim() });
            SaveChanges(); RefreshMembers(); RefreshChangeView(); error.Text = ""; amount.Text = note.Text = ""; status.Text = "积分变动已保存。";
        }

        private void DeleteMember(object sender, EventArgs e)
        {
            if (memberGrid.CurrentRow == null) { error.Text = "请先选择要删除的会员。"; return; }
            string name = memberGrid.CurrentRow.Cells[0].Value as string; var m = members.FirstOrDefault(x => x.Name == name);
            if (m == null || MessageBox.Show("确定删除会员“" + m.Name + "”及其全部积分变动吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            members.Remove(m); changes.RemoveAll(x => x.MemberId == m.Id); SaveMembers(); SaveChanges(); RefreshMembers(); RefreshChangeView(); status.Text = "会员已删除。";
        }

        private void DeleteChange(object sender, EventArgs e)
        {
            if (changeGrid.CurrentRow == null) { error.Text = "请先选择要删除的积分变动。"; return; }
            // 当前视图为匿名投影，通过日期/类型/积分/备注与选中会员定位原记录。
            string memberName = changeGrid.CurrentRow.Cells[0].Value as string; string d = changeGrid.CurrentRow.Cells[1].Value as string; string type = changeGrid.CurrentRow.Cells[2].Value as string; int a = Convert.ToInt32(changeGrid.CurrentRow.Cells[3].Value); string note = changeGrid.CurrentRow.Cells[4].Value as string ?? "";
            var m = members.FirstOrDefault(x => x.Name == memberName); var c = m == null ? null : changes.FirstOrDefault(x => x.MemberId == m.Id && x.Date == d && x.Type == type && x.Amount == a && x.Note == note);
            if (c == null || MessageBox.Show("确定删除这笔积分变动吗？", "删除确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            changes.Remove(c); SaveChanges(); RefreshMembers(); RefreshChangeView(); status.Text = "积分变动已删除。";
        }

        private void ExportMembers(object sender, EventArgs e)
        {
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "会员余额表.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var sb = new StringBuilder("姓名,脱敏手机号,当前积分\r\n"); foreach (var m in members) sb.AppendLine(string.Join(",", Csv(m.Name), Csv(m.Masked), Balance(m)));
                try { File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "余额表已导出。"; } catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }

        private void ExportChanges(object sender, EventArgs e)
        {
            using (var d = new SaveFileDialog { Filter = "CSV 文件 (*.csv)|*.csv", FileName = "会员积分变动明细.csv" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var sb = new StringBuilder("姓名,日期,类型,积分,备注\r\n"); foreach (var c in changes) { var m = members.FirstOrDefault(x => x.Id == c.MemberId); if (m != null) sb.AppendLine(string.Join(",", Csv(m.Name), Csv(c.Date), Csv(c.Type), c.Amount, Csv(c.Note))); }
                try { File.WriteAllText(d.FileName, sb.ToString(), new UTF8Encoding(true)); status.Text = "变动明细已导出。"; } catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }

        private static string Csv(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
        private static string[] Split(string s)
        {
            var list = new List<string>(); var b = new StringBuilder(); bool q = false;
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (c == '"') { if (q && i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else q = !q; } else if (c == ',' && !q) { list.Add(b.ToString()); b.Clear(); } else b.Append(c); }
            list.Add(b.ToString()); return list.ToArray();
        }
        private static void AddTo(Control parent, string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); parent.Controls.Add(l); parent.Controls.Add(box); }
    }
}
