using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    // 单品
    NumericUpDown numCost, numTax, numMargin, numProfit;
    RadioButton rbMargin, rbProfit;
    Label lblSingleResult;
    // 反算
    NumericUpDown numPrice2, numCost2, numTax2;
    Label lblReverseResult;
    // 批量
    TextBox txtBatchInput;
    NumericUpDown numBatchMargin, numBatchTax;
    ListView lvBatch;
    Label lblBatchStatus;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "商品定价计算器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(860, 600);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildSingleTab());
        tabs.TabPages.Add(BuildReverseTab());
        tabs.TabPages.Add(BuildBatchTab());
        Controls.Add(tabs);
    }

    static Label MkLabel(string t, int x, int y, Control parent)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true };
        parent.Controls.Add(l);
        return l;
    }

    static NumericUpDown MkNum(int x, int y, int dp, Control parent, double max = 1000000000)
    {
        var n = new NumericUpDown
        {
            Location = new Point(x, y),
            Width = 130,
            DecimalPlaces = dp,
            Maximum = (decimal)max,
            TextAlign = HorizontalAlignment.Right
        };
        parent.Controls.Add(n);
        return n;
    }

    TabPage BuildSingleTab()
    {
        var p = new TabPage("单品计算") { Padding = new Padding(16) };

        MkLabel("成本价（元）：", 20, 24, p);
        numCost = MkNum(130, 20, 2, p);
        MkLabel("税费率 %（可选，计入成本）：", 20, 58, p);
        numTax = MkNum(230, 54, 2, p);

        rbMargin = new RadioButton { Text = "按期望毛利率定价", Location = new Point(20, 92), AutoSize = true, Checked = true };
        rbProfit = new RadioButton { Text = "按期望利润额定价", Location = new Point(20, 120), AutoSize = true };
        p.Controls.Add(rbMargin); p.Controls.Add(rbProfit);

        MkLabel("期望毛利率 %：", 40, 154, p);
        numMargin = MkNum(150, 150, 2, p, 99.99);
        MkLabel("期望利润额（元）：", 40, 184, p);
        numProfit = MkNum(170, 180, 2, p, 1000000000);

        numMargin.Enabled = true;
        numProfit.Enabled = false;
        rbMargin.CheckedChanged += (s, e) => { numMargin.Enabled = rbMargin.Checked; numProfit.Enabled = !rbMargin.Checked; };

        var btn = new Button { Text = "计算建议售价", Location = new Point(20, 224), Width = 140 };
        btn.Click += (s, e) => CalcSingle();
        p.Controls.Add(btn);

        lblSingleResult = new Label
        {
            Location = new Point(20, 268),
            Size = new Size(700, 120),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Text = "输入成本价与目标毛利率（或利润额），点击计算。\r\n公式：售价 = 成本 × (1+税率) ÷ (1-毛利率)"
        };
        p.Controls.Add(lblSingleResult);
        return p;
    }

    void CalcSingle()
    {
        try
        {
            double cost = (double)numCost.Value;
            double tax = (double)numTax.Value / 100.0;
            double costWithTax = cost * (1 + tax);
            if (cost < 0) { MessageBox.Show("成本价不能为负数。", "提示"); return; }

            double price, profit, marginPct;
            if (rbMargin.Checked)
            {
                double gm = (double)numMargin.Value / 100.0;
                if (gm >= 1) { MessageBox.Show("毛利率需小于 100%。", "提示"); return; }
                price = costWithTax / (1 - gm);
                profit = price - costWithTax;
                marginPct = gm * 100;
            }
            else
            {
                profit = (double)numProfit.Value;
                price = costWithTax + profit;
                marginPct = price > 0 ? profit / price * 100 : 0;
            }

            lblSingleResult.Text =
                "含税成本：" + costWithTax.ToString("N2") + " 元\r\n" +
                "建议售价：" + price.ToString("N2") + " 元\r\n" +
                "单件利润：" + profit.ToString("N2") + " 元\r\n" +
                "毛利率：" + marginPct.ToString("N2") + " %";
        }
        catch (Exception ex) { MessageBox.Show("计算失败：" + ex.Message, "错误"); }
    }

    TabPage BuildReverseTab()
    {
        var p = new TabPage("反算毛利") { Padding = new Padding(16) };

        MkLabel("售价（元）：", 20, 24, p);
        numPrice2 = MkNum(130, 20, 2, p);
        MkLabel("成本价（元）：", 20, 58, p);
        numCost2 = MkNum(130, 54, 2, p);
        MkLabel("税费率 %（可选）：", 20, 92, p);
        numTax2 = MkNum(150, 88, 2, p);

        var btn = new Button { Text = "反算毛利", Location = new Point(20, 126), Width = 140 };
        btn.Click += (s, e) => CalcReverse();
        p.Controls.Add(btn);

        lblReverseResult = new Label
        {
            Location = new Point(20, 168),
            Size = new Size(700, 130),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Text = "输入售价与成本，反算利润额与毛利率。\r\n毛利率 = (售价 - 含税成本) ÷ 售价"
        };
        p.Controls.Add(lblReverseResult);
        return p;
    }

    void CalcReverse()
    {
        try
        {
            double price = (double)numPrice2.Value;
            double cost = (double)numCost2.Value;
            double costWithTax = cost * (1 + (double)numTax2.Value / 100.0);
            if (price <= 0) { MessageBox.Show("售价必须大于 0。", "提示"); return; }

            double profit = price - costWithTax;
            double marginPct = profit / price * 100;
            double costRatio = costWithTax / price * 100;

            lblReverseResult.Text =
                "含税成本：" + costWithTax.ToString("N2") + " 元\r\n" +
                "利润额：" + profit.ToString("N2") + " 元\r\n" +
                "毛利率：" + marginPct.ToString("N2") + " %\r\n" +
                "成本占比：" + costRatio.ToString("N2") + " %";
        }
        catch (Exception ex) { MessageBox.Show("计算失败：" + ex.Message, "错误"); }
    }

    TabPage BuildBatchTab()
    {
        var p = new TabPage("批量计算") { Padding = new Padding(16) };

        MkLabel("粘贴多行「商品名 TAB 成本」（逗号分隔也可）：", 20, 16, p);
        txtBatchInput = new TextBox
        {
            Location = new Point(20, 40),
            Size = new Size(360, 300),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };
        p.Controls.Add(txtBatchInput);

        MkLabel("毛利率 %：", 400, 44, p);
        numBatchMargin = MkNum(480, 40, 2, p, 99.99);
        numBatchMargin.Value = 30;

        MkLabel("税率 %：", 400, 78, p);
        numBatchTax = MkNum(480, 74, 2, p);

        var btnCalc = new Button { Text = "批量计算", Location = new Point(400, 112), Width = 120 };
        btnCalc.Click += (s, e) => BatchCalc();
        p.Controls.Add(btnCalc);

        var btnExport = new Button { Text = "导出 CSV", Location = new Point(530, 112), Width = 120 };
        btnExport.Click += (s, e) => BatchExport();
        p.Controls.Add(btnExport);

        lvBatch = new ListView
        {
            Location = new Point(400, 146),
            Size = new Size(400, 340),
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        lvBatch.Columns.Add("商品名", 140);
        lvBatch.Columns.Add("成本", 70, HorizontalAlignment.Right);
        lvBatch.Columns.Add("含税成本", 80, HorizontalAlignment.Right);
        lvBatch.Columns.Add("建议售价", 80, HorizontalAlignment.Right);
        p.Controls.Add(lvBatch);

        lblBatchStatus = new Label { Location = new Point(400, 492), Size = new Size(400, 20), AutoSize = false };
        p.Controls.Add(lblBatchStatus);

        var btnCopy = new Button { Text = "复制结果", Location = new Point(20, 350), Width = 120 };
        btnCopy.Click += (s, e) =>
        {
            if (lvBatch.Items.Count == 0) return;
            var sb = new StringBuilder("商品名\t成本\t含税成本\t建议售价\r\n");
            foreach (ListViewItem it in lvBatch.Items)
                sb.AppendLine(string.Join("\t", it.SubItems[0].Text, it.SubItems[1].Text, it.SubItems[2].Text, it.SubItems[3].Text));
            try { Clipboard.SetText(sb.ToString()); lblBatchStatus.Text = "已复制到剪贴板。"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
        };
        p.Controls.Add(btnCopy);
        return p;
    }

    void BatchCalc()
    {
        try
        {
            lvBatch.Items.Clear();
            double gm = (double)numBatchMargin.Value / 100.0;
            double tax = (double)numBatchTax.Value / 100.0;
            if (gm >= 1) { MessageBox.Show("毛利率需小于 100%。", "提示"); return; }

            int ok = 0, skip = 0, idx = 0;
            var lines = txtBatchInput.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                string t = line.Trim();
                if (t.Length == 0) continue;
                string[] parts = t.Split(new[] { '\t', ',' , '，' });
                string name; double cost;
                if (parts.Length >= 2 && Util.TryD(parts[parts.Length - 1], out cost))
                    name = parts[0].Trim();
                else if (Util.TryD(t, out cost))
                    name = "商品" + (++idx);
                else { skip++; continue; }

                double costWithTax = cost * (1 + tax);
                double price = costWithTax / (1 - gm);
                var it = new ListViewItem(name);
                it.SubItems.Add(cost.ToString("N2"));
                it.SubItems.Add(costWithTax.ToString("N2"));
                it.SubItems.Add(price.ToString("N2"));
                lvBatch.Items.Add(it);
                ok++;
            }
            lblBatchStatus.Text = "计算完成：" + ok + " 行成功，" + skip + " 行无法解析已跳过。";
        }
        catch (Exception ex) { MessageBox.Show("批量计算失败：" + ex.Message, "错误"); }
    }

    void BatchExport()
    {
        if (lvBatch.Items.Count == 0) { MessageBox.Show("请先批量计算。", "提示"); return; }
        using (var dlg = new SaveFileDialog
        {
            Filter = "CSV 文件|*.csv",
            FileName = "定价表_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv"
        })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(Util.Row("商品名", "成本", "含税成本", "建议售价"));
                foreach (ListViewItem it in lvBatch.Items)
                    sb.AppendLine(Util.Row(it.SubItems[0].Text, it.SubItems[1].Text, it.SubItems[2].Text, it.SubItems[3].Text));
                Util.WriteText(dlg.FileName, sb.ToString());
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
