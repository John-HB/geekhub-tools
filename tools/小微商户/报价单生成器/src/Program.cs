using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    const string Tool = "报价单生成器";
    const string File = "quote.csv";
    readonly List<string[]> items = new List<string[]>();
    TextBox cust, no, item, spec, q;
    NumericUpDown qty, unit;
    NumericUpDown tax, discount;
    DataGridView grid;
    Label err, res;
    TextBox preview;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(1000, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("客户", 16, 20, 40, 23));
        cust = Kit.TextBox("", 58, 17, 150, false); Controls.Add(cust);
        Controls.Add(Kit.Label("报价单号", 216, 20, 66, 23));
        no = Kit.TextBox("Q" + DateTime.Today.ToString("yyMMdd"), 284, 17, 110, false); Controls.Add(no);
        Controls.Add(Kit.Label("税率%", 404, 20, 50, 23));
        tax = Kit.Number(13m, 0, 30, 0, 452, 17, 60); Controls.Add(tax);
        Controls.Add(Kit.Label("整单折扣%", 524, 20, 70, 23));
        discount = Kit.Number(0m, 0, 50, 0, 596, 17, 60); Controls.Add(discount);
        Controls.Add(Kit.Label("品名", 16, 58, 40, 23));
        item = Kit.TextBox("", 58, 55, 180, false); Controls.Add(item);
        Controls.Add(Kit.Label("规格", 246, 58, 40, 23));
        spec = Kit.TextBox("", 288, 55, 160, false); Controls.Add(spec);
        Controls.Add(Kit.Label("数量", 456, 58, 40, 23));
        qty = Kit.Number(1m, 0.01m, 99999, 2, 498, 55, 80); Controls.Add(qty);
        Controls.Add(Kit.Label("单价", 586, 58, 40, 23));
        unit = Kit.Number(0m, 0, 1000000, 2, 628, 55, 90); Controls.Add(unit);
        err = Kit.ErrorLabel(726, 58, 274); Controls.Add(err);
        Controls.Add(Kit.Button("添加明细", 16, 86, 100, Add));
        Controls.Add(Kit.Button("删除选中", 126, 86, 100, Delete));
        Controls.Add(Kit.Button("清空明细", 236, 86, 100, Clear));
        Controls.Add(Kit.Button("生成报价文本", 346, 86, 120, Build));
        Controls.Add(Kit.Button("导出明细 CSV", 476, 86, 120, (s, e) => Kit.ExportGrid(grid, "报价明细.csv")));
        q = Kit.TextBox("", 756, 89, 244, false); q.TextChanged += (s, e) => Refresh1(); Controls.Add(q);
        res = Kit.Label("", 16, 118, 984, 30); res.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold); res.ForeColor = Color.SeaGreen; Controls.Add(res);
        grid = Kit.Grid(16, 154, 560, 300, "品名", "规格", "数量", "单价", "金额");
        Controls.Add(grid);
        preview = Kit.TextBox("", 586, 154, 414, true);
        preview.Height = 300;
        preview.ScrollBars = ScrollBars.Vertical;
        Controls.Add(preview);
        Label tip = Kit.Label("说明：金额自动按数量×单价累加，折扣与税额在底部汇总；导出 CSV 为明细，报价文本可直接粘贴发给客户。", 16, 464, 984, 40);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        Label tip2 = Kit.Label("本工具不生成 PDF 合同，涉税与报价有效期条款请按公司规范补充。", 16, 508, 984, 30);
        tip2.ForeColor = Color.DimGray;
        Controls.Add(tip2);
        Refresh1();
    }

    void Refresh1()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        double sum = 0;
        foreach (string[] r in items)
        {
            double q2, p2;
            double.TryParse(r[2], out q2);
            double.TryParse(r[3], out p2);
            double amt = q2 * p2;
            sum += amt;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r[0], r[1], q2.ToString("0.##"), p2.ToString("0.00"), amt.ToString("0.00"));
        }
        double off = sum * (double)discount.Value / 100.0;
        double net = sum - off;
        double t = net * (double)tax.Value / 100.0;
        res.Text = "合计 " + sum.ToString("0.00") + " 元，折扣 −" + off.ToString("0.00") + "，不含税 " + net.ToString("0.00") +
            "，税额 " + t.ToString("0.00") + "，价税合计 " + (net + t).ToString("0.00") + " 元（" + items.Count + " 条明细）";
    }

    void Add(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (item.Text.Trim().Length == 0) { Kit.SetError(err, "请填写品名。"); return; }
        if (unit.Value <= 0) { Kit.SetError(err, "单价需大于 0。"); return; }
        items.Add(new string[] { item.Text.Trim(), spec.Text.Trim(), ((double)qty.Value).ToString("0.##"), ((double)unit.Value).ToString("0.00") });
        item.Text = ""; spec.Text = "";
        Refresh1();
    }

    void Delete(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (grid.SelectedRows.Count == 0) { Kit.SetError(err, "请先在表格中选择一条明细。"); return; }
        int idx = grid.SelectedRows[0].Index;
        if (idx < 0) return;
        string nm = Cell(grid, idx, 0) + " " + Cell(grid, idx, 1);
        if (!Kit.DeleteConfirm(nm)) return;
        for (int i = 0; i < items.Count; i++)
            if (items[i][0] == Cell(grid, idx, 0) && items[i][1] == Cell(grid, idx, 1) && items[i][2] == Cell(grid, idx, 2)) { items.RemoveAt(i); break; }
        Refresh1();
    }

    void Clear(object sender, EventArgs e)
    {
        if (items.Count == 0) return;
        if (!Kit.DeleteConfirm("全部 " + items.Count + " 条明细")) return;
        items.Clear();
        preview.Text = "";
        Refresh1();
    }

    void Build(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (items.Count == 0) { Kit.SetError(err, "请先添加至少一条明细。"); return; }
        double sum = 0;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("报 价 单");
        sb.AppendLine("单号：" + (no.Text.Trim().Length == 0 ? "—" : no.Text.Trim()));
        sb.AppendLine("客户：" + (cust.Text.Trim().Length == 0 ? "—" : cust.Text.Trim()));
        sb.AppendLine("日期：" + DateTime.Today.ToString("yyyy-MM-dd"));
        sb.AppendLine();
        sb.AppendLine("序号 | 品名 | 规格 | 数量 | 单价 | 金额");
        int i = 1;
        foreach (string[] r in items)
        {
            double q2, p2;
            double.TryParse(r[2], out q2);
            double.TryParse(r[3], out p2);
            double amt = q2 * p2;
            sum += amt;
            sb.AppendLine(i + " | " + r[0] + " | " + r[1] + " | " + q2.ToString("0.##") + " | " + p2.ToString("0.00") + " | " + amt.ToString("0.00"));
            i++;
        }
        double off = sum * (double)discount.Value / 100.0;
        double net = sum - off;
        double t = net * (double)tax.Value / 100.0;
        sb.AppendLine();
        sb.AppendLine("合计金额：" + sum.ToString("0.00") + " 元");
        if (off > 0) sb.AppendLine("整单折扣（" + ((int)discount.Value) + "%）：−" + off.ToString("0.00") + " 元");
        sb.AppendLine("不含税金额：" + net.ToString("0.00") + " 元");
        sb.AppendLine("税额（" + ((int)tax.Value) + "%）：" + t.ToString("0.00") + " 元");
        sb.AppendLine("价税合计：" + (net + t).ToString("0.00") + " 元");
        sb.AppendLine();
        sb.AppendLine("报价有效期：7 天（自报价日起）");
        sb.AppendLine("付款方式：预付 50%，余款发货前结清（按双方约定调整）");
        sb.AppendLine("交货期：以双方确认为准");
        sb.AppendLine("备注：本报价不含运费与安装费，如有变更另行通知。");
        preview.Text = sb.ToString();
        Refresh1();
    }

    static string Cell(DataGridView g, int r, int c)
    {
        object v = g.Rows[r].Cells[c].Value;
        return v == null ? "" : v.ToString();
    }
}
