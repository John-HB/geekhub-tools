using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

// 装备重量清单：物品重量 → 总重 + 占体重比 + 分类统计，超重红字提醒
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
    private NumericUpDown numBody;
    private ListView lvCat;
    private Label lblTotal, lblRatio, lblWarn;

    private static readonly string[] Cats = { "基础装备", "衣物", "食物", "饮水", "电子", "其他" };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "装备重量清单";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(780, 620);
        Size = new Size(800, 640);

        var l1 = new Label { Text = "体重（kg）：", AutoSize = true, Location = new Point(18, 30) };
        numBody = new NumericUpDown { Location = new Point(100, 26), Width = 80, Minimum = 10, Maximum = 300, DecimalPlaces = 1, Value = 65 };

        var btnCalc = new Button { Text = "统 计", Location = new Point(210, 24), Width = 90 };
        btnCalc.Click += (s, e) => Compute();
        var btnAdd = new Button { Text = "添加物品", Location = new Point(310, 24), Width = 90 };
        btnAdd.Click += (s, e) => AddRow("", "", "其他");
        var btnDel = new Button { Text = "删除选中行", Location = new Point(410, 24), Width = 100 };
        btnDel.Click += (s, e) =>
        {
            if (grid.CurrentRow != null && MessageBox.Show("确定删除选中的物品行？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                grid.Rows.RemoveAt(grid.CurrentRow.Index);
                Compute();
            }
        };
        var btnClear = new Button { Text = "清空", Location = new Point(520, 24), Width = 70 };
        btnClear.Click += (s, e) =>
        {
            if (grid.Rows.Count > 0 && MessageBox.Show("确定清空全部物品？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                grid.Rows.Clear();
                Compute();
            }
        };

        grid = new DataGridView
        {
            Location = new Point(15, 70),
            Size = new Size(470, ClientSize.Height - 70 - 16),
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
        };
        var cName = new DataGridViewTextBoxColumn { Name = "名称", HeaderText = "物品名称", Width = 180 };
        var cWeight = new DataGridViewTextBoxColumn { Name = "重量", HeaderText = "重量(克)", Width = 90 };
        var cCat = new DataGridViewComboBoxColumn { Name = "分类", HeaderText = "分类", Width = 100, FlatStyle = FlatStyle.Flat };
        cCat.Items.AddRange(Cats);
        grid.Columns.AddRange(new DataGridViewColumn[] { cName, cWeight, cCat });
        grid.DataError += (s, e) => { };

        // 右侧统计
        lblTotal = new Label { Text = "总重量：—", AutoSize = true, Location = new Point(505, 76), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        lblRatio = new Label { Text = "占体重比：—", AutoSize = true, Location = new Point(505, 104), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), ForeColor = Color.RoyalBlue };
        lblWarn = new Label { Text = "", AutoSize = false, Location = new Point(505, 134), Size = new Size(270, 56), ForeColor = Color.Firebrick, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };

        lvCat = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Location = new Point(505, 196),
            Size = new Size(275, ClientSize.Height - 196 - 16),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = BorderStyle.FixedSingle
        };
        lvCat.Columns.Add("分类", 90);
        lvCat.Columns.Add("重量", 90);
        lvCat.Columns.Add("占比", 80);

        Controls.AddRange(new Control[] { l1, numBody, btnCalc, btnAdd, btnDel, btnClear, grid, lblTotal, lblRatio, lblWarn, lvCat });

        // 预置示例装备
        AddRow("帐篷", "2000", "基础装备");
        AddRow("睡袋", "1200", "基础装备");
        AddRow("防潮垫", "450", "基础装备");
        AddRow("炉具套锅", "500", "基础装备");
        AddRow("冲锋衣", "600", "衣物");
        AddRow("登山鞋", "1200", "衣物");
        AddRow("水壶(满水)", "900", "饮水");
        AddRow("干粮", "800", "食物");
        AddRow("头灯", "100", "电子");
        AddRow("急救包", "150", "其他");
        Compute();
    }

    private void AddRow(string name, string weight, string cat)
    {
        int idx = grid.Rows.Add();
        grid.Rows[idx].Cells["名称"].Value = name;
        grid.Rows[idx].Cells["重量"].Value = weight;
        grid.Rows[idx].Cells["分类"].Value = cat;
    }

    private void Compute()
    {
        double total = 0;
        var perCat = new Dictionary<string, double>();
        bool bad = false;
        for (int r = 0; r < grid.Rows.Count; r++)
        {
            string name = (grid.Rows[r].Cells["名称"].Value as string ?? "").Trim();
            string wS = (grid.Rows[r].Cells["重量"].Value as string ?? "").Trim();
            string cat = grid.Rows[r].Cells["分类"].Value as string ?? "其他";
            if (name.Length == 0 && wS.Length == 0) continue;
            double w;
            if (!double.TryParse(wS, NumberStyles.Float, CultureInfo.InvariantCulture, out w) || w < 0)
            {
                bad = true;
                continue;
            }
            total += w;
            if (!perCat.ContainsKey(cat)) perCat[cat] = 0;
            perCat[cat] += w;
        }

        double body = (double)numBody.Value;
        double kg = total / 1000.0;
        double ratio = body > 0 ? kg / body * 100.0 : 0;
        lblTotal.Text = "总重量：" + kg.ToString("0.00") + " kg（" + total.ToString("0") + " 克）";
        lblRatio.Text = "占体重比：" + ratio.ToString("0.0") + "%（体重 " + body.ToString("0.0") + " kg）";

        if (ratio > 10)
            lblWarn.Text = "⚠ 超重提醒：装备超过体重的 10%，\r\n建议精简或分摊背负。";
        else if (ratio > 8)
            lblWarn.ForeColor = Color.DarkOrange;
        else
            lblWarn.ForeColor = Color.Green;
        if (ratio > 10)
            lblWarn.ForeColor = Color.Firebrick;
        else if (ratio <= 8)
            lblWarn.Text = "✔ 重量合理（≤8% 体重）";
        else
            lblWarn.Text = "接近建议上限，可再精简";

        lvCat.Items.Clear();
        foreach (var cat in Cats)
        {
            double w;
            if (!perCat.TryGetValue(cat, out w)) w = 0;
            var item = new ListViewItem(cat);
            item.SubItems.Add((w / 1000.0).ToString("0.00") + " kg");
            item.SubItems.Add(total > 0 ? (w * 100.0 / total).ToString("0.0") + "%" : "—");
            lvCat.Items.Add(item);
        }
        if (bad) lblWarn.Text = lblWarn.Text + "\r\n存在非法重量行，已忽略";
    }
}
