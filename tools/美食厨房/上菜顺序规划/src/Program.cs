using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 上菜顺序规划：菜品(制作分钟/是否占灶) + 灶台数 → 贪心调度时间线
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
    private DataGridView grid;
    private NumericUpDown numStoves;
    private DateTimePicker dtpStart;
    private TextBox txtOut;
    private Label lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "上菜顺序规划";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(840, 660);
        Size = new Size(860, 680);

        var gb1 = new GroupBox { Text = "菜品清单", Location = new Point(12, 12), Size = new Size(430, 250) };
        grid = new DataGridView
        {
            Location = new Point(10, 20),
            Size = new Size(408, 180),
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        var cName = new DataGridViewTextBoxColumn { Name = "菜名", HeaderText = "菜名", Width = 150 };
        var cMin = new DataGridViewTextBoxColumn { Name = "分钟", HeaderText = "制作(分钟)", Width = 90 };
        var cStove = new DataGridViewCheckBoxColumn { Name = "占灶", HeaderText = "占灶", Width = 70 };
        grid.Columns.AddRange(new DataGridViewColumn[] { cName, cMin, cStove });
        grid.DataError += (s, e) => { };
        var btnAdd = new Button { Text = "添加菜", Location = new Point(10, 208), Width = 80 };
        btnAdd.Click += (s, e) => AddRow("", "", true);
        var btnDel = new Button { Text = "删除选中", Location = new Point(100, 208), Width = 90 };
        btnDel.Click += (s, e) =>
        {
            if (grid.CurrentRow != null && MessageBox.Show("确定删除选中的菜品？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                grid.Rows.RemoveAt(grid.CurrentRow.Index);
        };
        gb1.Controls.AddRange(new Control[] { grid, btnAdd, btnDel });

        var gb2 = new GroupBox { Text = "条件", Location = new Point(452, 12), Size = new Size(386, 90) };
        var l1 = new Label { Text = "灶台数：", AutoSize = true, Location = new Point(16, 30) };
        numStoves = new NumericUpDown { Location = new Point(80, 26), Width = 60, Minimum = 1, Maximum = 6, Value = 2 };
        var l2 = new Label { Text = "开始时间：", AutoSize = true, Location = new Point(16, 62) };
        dtpStart = new DateTimePicker { Format = DateTimePickerFormat.Time, ShowUpDown = true, Location = new Point(90, 58), Width = 90, Value = DateTime.Today.AddHours(17.5) };
        gb2.Controls.AddRange(new Control[] { l1, numStoves, l2, dtpStart });

        var btnRun = new Button { Text = "生成时间线", Location = new Point(452, 110), Size = new Size(150, 40), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        btnRun.Click += (s, e) => Run();
        var btnCopy = new Button { Text = "复制时间线", Location = new Point(612, 110), Size = new Size(100, 40) };
        btnCopy.Click += (s, e) => Copy();

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(452, 158), Size = new Size(386, 40) };

        txtOut = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 10F),
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        txtOut.SetBounds(12, 274, ClientSize.Width - 24, ClientSize.Height - 274 - 16);

        Controls.AddRange(new Control[] { gb1, gb2, btnRun, btnCopy, lblHint, txtOut });

        // 示例菜单
        AddRow("凉拌黄瓜", "10", false);
        AddRow("番茄炒蛋", "8", true);
        AddRow("红烧排骨", "45", true);
        AddRow("清炒时蔬", "6", true);
        AddRow("紫菜蛋花汤", "10", true);
    }

    private void AddRow(string name, string min, bool stove)
    {
        int idx = grid.Rows.Add();
        grid.Rows[idx].Cells["菜名"].Value = name;
        grid.Rows[idx].Cells["分钟"].Value = min;
        grid.Rows[idx].Cells["占灶"].Value = stove;
    }

    private class Task
    {
        public string Name;
        public int Minutes;
        public bool NeedStove;
        public int Start;
        public int StoveNo; // 0 = 免灶
    }

    private void Run()
    {
        lblHint.ForeColor = Color.Firebrick;
        var tasks = new List<Task>();
        for (int r = 0; r < grid.Rows.Count; r++)
        {
            string name = (grid.Rows[r].Cells["菜名"].Value as string ?? "").Trim();
            string minS = (grid.Rows[r].Cells["分钟"].Value as string ?? "").Trim();
            object stoveV = grid.Rows[r].Cells["占灶"].Value;
            bool needStove = !(stoveV is bool) || (bool)stoveV; // 默认占灶
            if (name.Length == 0 && minS.Length == 0) continue;
            if (name.Length == 0) { lblHint.Text = "第 " + (r + 1) + " 行请填写菜名"; return; }
            int m;
            if (!int.TryParse(minS, out m) || m <= 0) { lblHint.Text = "第 " + (r + 1) + " 行「" + name + "」制作分钟需为正整数"; return; }
            tasks.Add(new Task { Name = name, Minutes = m, NeedStove = needStove });
        }
        if (tasks.Count == 0)
        {
            lblHint.Text = "请先添加至少一道菜";
            return;
        }
        lblHint.Text = "";

        // 贪心 LPT：按耗时降序分配到最早空闲的灶台；免灶菜视为可并行准备
        int stoves = (int)numStoves.Value;
        var stoveTime = new int[stoves];
        tasks.Sort((a, b) => b.Minutes.CompareTo(a.Minutes));
        foreach (var t in tasks)
        {
            if (!t.NeedStove)
            {
                t.Start = 0;
                t.StoveNo = 0;
                continue;
            }
            int best = 0;
            for (int i = 1; i < stoves; i++) if (stoveTime[i] < stoveTime[best]) best = i;
            t.Start = stoveTime[best];
            t.StoveNo = best + 1;
            stoveTime[best] = t.Start + t.Minutes;
        }

        int finish = 0;
        foreach (var t in tasks) finish = Math.Max(finish, t.Start + t.Minutes);
        DateTime baseT = dtpStart.Value;

        tasks.Sort((a, b) => { int c = a.Start.CompareTo(b.Start); return c != 0 ? c : a.StoveNo.CompareTo(b.StoveNo); });

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("── 上菜时间线（开火 " + baseT.ToString("HH:mm") + "）──");
        foreach (var t in tasks)
        {
            DateTime s = baseT.AddMinutes(t.Start);
            DateTime e = baseT.AddMinutes(t.Start + t.Minutes);
            string tag = t.StoveNo == 0 ? "免灶并行" : "灶台" + t.StoveNo;
            sb.AppendLine(s.ToString("HH:mm") + " – " + e.ToString("HH:mm") + "  " + t.Name + "（" + tag + "）");
        }
        sb.AppendLine();
        sb.AppendLine("全部完成：" + baseT.AddMinutes(finish).ToString("HH:mm") + "，总耗时 " + finish + " 分钟");
        txtOut.Text = sb.ToString();
        lblHint.ForeColor = Color.Gray;
        lblHint.Text = "调度完成：按耗时长的菜优先上灶（LPT 贪心），免灶凉菜从开始即可并行准备";
    }

    private void Copy()
    {
        if (txtOut.Text.Length == 0) { lblHint.Text = "暂无时间线可复制"; return; }
        try
        {
            Clipboard.SetText(txtOut.Text);
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "时间线已复制";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
    }
}
