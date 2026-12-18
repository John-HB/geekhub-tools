using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// AA 分摊计算：成员 + 支出 → 应付实付差额 + 最少转账方案（贪心）
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private TextBox txtMember;
    private ListBox lstMembers;
    private DataGridView grid;
    private DataGridViewComboBoxColumn colPayer;
    private DataGridView gridResult;
    private TextBox txtTransfers;
    private Label lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "AA 分摊计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 700);
        Size = new Size(1000, 720);

        // 左侧成员
        var gbMember = new GroupBox { Text = "成员（至少 2 人）", Location = new Point(12, 12), Size = new Size(190, 240) };
        txtMember = new TextBox { Location = new Point(12, 22), Width = 108 };
        var btnAddM = new Button { Text = "添加", Location = new Point(124, 20), Width = 52 };
        btnAddM.Click += (s, e) => AddMember();
        txtMember.KeyPress += (s, e) => { if (e.KeyChar == (char)13) AddMember(); };
        lstMembers = new ListBox { Location = new Point(12, 50), Size = new Size(164, 130), IntegralHeight = false };
        var btnDelM = new Button { Text = "移除选中成员", Location = new Point(12, 190), Width = 164 };
        btnDelM.Click += (s, e) => RemoveMember();
        gbMember.Controls.AddRange(new Control[] { txtMember, btnAddM, lstMembers, btnDelM });

        // 中间支出表
        var gbExp = new GroupBox { Text = "支出记录（参与人留空 = 全员均摊）", Location = new Point(210, 12), Size = new Size(470, 240) };
        grid = new DataGridView
        {
            Location = new Point(10, 20),
            Size = new Size(448, 170),
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.CellSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        colPayer = new DataGridViewComboBoxColumn { Name = "付款人", HeaderText = "付款人", Width = 90, FlatStyle = FlatStyle.Flat };
        var cAmt = new DataGridViewTextBoxColumn { Name = "金额", HeaderText = "金额(元)", Width = 80 };
        var cDesc = new DataGridViewTextBoxColumn { Name = "说明", HeaderText = "说明", Width = 120 };
        var cPart = new DataGridViewTextBoxColumn { Name = "参与人", HeaderText = "参与人(逗号分隔)", Width = 140 };
        grid.Columns.AddRange(new DataGridViewColumn[] { colPayer, cAmt, cDesc, cPart });
        grid.DataError += (s, e) => { };
        var btnAddE = new Button { Text = "添加支出", Location = new Point(10, 200), Width = 90 };
        btnAddE.Click += (s, e) => AddExpense();
        var btnDelE = new Button { Text = "删除选中支出", Location = new Point(110, 200), Width = 110 };
        btnDelE.Click += (s, e) =>
        {
            if (grid.CurrentRow != null && MessageBox.Show("确定删除选中的支出记录？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                grid.Rows.RemoveAt(grid.CurrentRow.Index);
        };
        gbExp.Controls.AddRange(new Control[] { grid, btnAddE, btnDelE });

        // 右侧结果表
        var gbRes = new GroupBox { Text = "结算结果", Location = new Point(688, 12), Size = new Size(290, 240) };
        gridResult = new DataGridView
        {
            ReadOnly = true,
            Location = new Point(10, 20),
            Size = new Size(268, 170),
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        gridResult.Columns.Add("成员", "成员");
        gridResult.Columns.Add("实付", "实付");
        gridResult.Columns.Add("应付", "应付");
        gridResult.Columns.Add("差额", "差额(+收/-付)");
        gridResult.Columns[0].Width = 70;
        gridResult.Columns[1].Width = 60;
        gridResult.Columns[2].Width = 60;
        gridResult.Columns[3].Width = 74;
        gbRes.Controls.Add(gridResult);

        var btnCalc = new Button { Text = "计 算", Location = new Point(12, 262), Size = new Size(150, 40), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        btnCalc.Click += (s, e) => Calc();

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(175, 274), Size = new Size(400, 22) };

        var lblTrans = new Label { Text = "最少转账方案：", AutoSize = true, Location = new Point(12, 312) };
        txtTransfers = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        txtTransfers.SetBounds(12, 332, ClientSize.Width - 24, ClientSize.Height - 332 - 16);

        // 预置示例成员与支出
        foreach (var n in new[] { "小明", "小红", "小刚" }) AddMemberSilent(n);
        SyncPayerItems();
        AddExpenseRow("小明", "300", "第一晚住宿", "");
        AddExpenseRow("小红", "240", "晚餐", "");

        Controls.AddRange(new Control[] { gbMember, gbExp, gbRes, btnCalc, lblHint, lblTrans, txtTransfers });
    }

    private void AddMemberSilent(string name)
    {
        if (name.Length > 0 && !lstMembers.Items.Contains(name)) lstMembers.Items.Add(name);
    }

    private void AddMember()
    {
        lblHint.ForeColor = Color.Firebrick;
        string name = txtMember.Text.Trim();
        if (name.Length == 0) { lblHint.Text = "请输入成员名字"; return; }
        if (lstMembers.Items.Contains(name)) { lblHint.Text = "成员「" + name + "」已存在"; return; }
        lblHint.Text = "";
        lstMembers.Items.Add(name);
        txtMember.Text = "";
        SyncPayerItems();
        txtMember.Focus();
    }

    private void RemoveMember()
    {
        if (lstMembers.SelectedItem == null)
        {
            lblHint.Text = "请先选中要移除的成员";
            return;
        }
        string name = lstMembers.SelectedItem.ToString();
        if (MessageBox.Show("确定移除成员「" + name + "」？其历史支出将保留为无效付款人。", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            lstMembers.Items.Remove(name);
            SyncPayerItems();
        }
    }

    private void SyncPayerItems()
    {
        colPayer.Items.Clear();
        foreach (var m in lstMembers.Items) colPayer.Items.Add(m);
    }

    private void AddExpenseRow(string payer, string amt, string desc, string part)
    {
        int idx = grid.Rows.Add();
        grid.Rows[idx].Cells["付款人"].Value = lstMembers.Items.Count > 0 ? lstMembers.Items[0] : payer;
        grid.Rows[idx].Cells["金额"].Value = amt;
        grid.Rows[idx].Cells["说明"].Value = desc;
        grid.Rows[idx].Cells["参与人"].Value = part;
    }

    private void AddExpense()
    {
        AddExpenseRow("", "", "", "");
    }

    private void Calc()
    {
        lblHint.ForeColor = Color.Firebrick;
        if (lstMembers.Items.Count < 2)
        {
            lblHint.Text = "请先添加至少 2 名成员";
            return;
        }
        var members = new List<string>();
        foreach (var m in lstMembers.Items) members.Add(m.ToString());
        var paid = new Dictionary<string, double>();
        var should = new Dictionary<string, double>();
        foreach (var m in members) { paid[m] = 0; should[m] = 0; }

        for (int r = 0; r < grid.Rows.Count; r++)
        {
            string payer = grid.Rows[r].Cells["付款人"].Value as string ?? "";
            string amtS = (grid.Rows[r].Cells["金额"].Value as string ?? "").Trim();
            string partS = (grid.Rows[r].Cells["参与人"].Value as string ?? "").Trim();
            if (payer.Length == 0 && amtS.Length == 0 && partS.Length == 0) continue; // 空行跳过

            double amt;
            if (!double.TryParse(amtS, NumberStyles.Float, CultureInfo.InvariantCulture, out amt) || amt <= 0)
            {
                lblHint.Text = "第 " + (r + 1) + " 行金额不合法（需为正数）";
                return;
            }
            if (!members.Contains(payer))
            {
                lblHint.Text = "第 " + (r + 1) + " 行付款人不在成员列表中";
                return;
            }
            var participants = new List<string>();
            if (partS.Length == 0) participants.AddRange(members);
            else
            {
                foreach (var p in partS.Split(new[] { ',', '，', ' ', '、' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string name = p.Trim();
                    if (!members.Contains(name))
                    {
                        lblHint.Text = "第 " + (r + 1) + " 行参与人「" + name + "」不在成员列表中";
                        return;
                    }
                    if (!participants.Contains(name)) participants.Add(name);
                }
                if (participants.Count == 0) participants.AddRange(members);
            }
            paid[payer] += amt;
            double share = Math.Round(amt / participants.Count, 2);
            foreach (var p in participants) should[p] += share;
        }

        // 结果表
        gridResult.Rows.Clear();
        var balances = new List<KeyValuePair<string, double>>();
        foreach (var m in members)
        {
            double bal = Math.Round(paid[m] - should[m], 2);
            balances.Add(new KeyValuePair<string, double>(m, bal));
            gridResult.Rows.Add(m, paid[m].ToString("0.##"), should[m].ToString("0.##"), (bal >= 0 ? "+" : "") + bal.ToString("0.##"));
        }

        // 贪心：最大收款方对应最大欠款方
        var cred = new List<KeyValuePair<string, double>>(balances.FindAll(x => x.Value > 0.004));
        var debt = new List<KeyValuePair<string, double>>(balances.FindAll(x => x.Value < -0.004));
        cred.Sort((a, b) => b.Value.CompareTo(a.Value));
        debt.Sort((a, b) => a.Value.CompareTo(b.Value));
        var sb = new System.Text.StringBuilder();
        int guard = 0;
        while (cred.Count > 0 && debt.Count > 0 && guard < 100)
        {
            guard++;
            var c = cred[0]; var d = debt[0];
            double pay = Math.Min(c.Value, -d.Value);
            sb.AppendLine(d.Key + " → " + c.Key + "  转账 ¥" + pay.ToString("0.00"));
            double nc = c.Value - pay, nd = d.Value + pay;
            cred.RemoveAt(0); debt.RemoveAt(0);
            if (nc > 0.004) cred.Add(new KeyValuePair<string, double>(c.Key, nc));
            if (nd < -0.004) debt.Add(new KeyValuePair<string, double>(d.Key, nd));
            cred.Sort((a, b) => b.Value.CompareTo(a.Value));
            debt.Sort((a, b) => a.Value.CompareTo(b.Value));
        }
        if (sb.Length == 0) sb.Append("无需转账，已结清 ✔");
        txtTransfers.Text = sb.ToString();
        lblHint.ForeColor = Color.Gray;
        lblHint.Text = "计算完成，共 " + grid.Rows.Count + " 条支出";
    }
}
