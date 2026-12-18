using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class MainForm : Form
{
    NumericUpDown numPrice;          // 原价
    NumericUpDown numDiscount;       // 直接折扣 X 折
    TextBox txtStairs;               // 满减阶梯，每行一档
    NumericUpDown numGiftMin, numGiftCost; // 满赠门槛/赠品成本
    CheckBox chkSecond;              // 第二件半价
    CheckBox chkStack;               // 叠加两档满减
    NumericUpDown numSt1M, numSt1N, numSt2M, numSt2N;
    ListView lv;
    Label lblStatus;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "促销折扣计算";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(920, 640);
        MinimumSize = new Size(820, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
    }

    static Label L(string t, int x, int y, Control p)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true };
        p.Controls.Add(l);
        return l;
    }

    static NumericUpDown N(int x, int y, int dp, Control p, double max = 99999999)
    {
        var n = new NumericUpDown { Location = new Point(x, y), Width = 110, DecimalPlaces = dp, Maximum = (decimal)max, TextAlign = HorizontalAlignment.Right };
        p.Controls.Add(n);
        return n;
    }

    GroupBox G(string t, int x, int y, int w, int h, Control p = null)
    {
        var g = new GroupBox { Text = t, Location = new Point(x, y), Size = new Size(w, h) };
        (p ?? this).Controls.Add(g);
        return g;
    }

    void BuildUI()
    {
        var gPrice = G("原价", 12, 12, 300, 60);
        L("商品原价（元）：", 14, 28, gPrice);
        numPrice = N(130, 24, 2, gPrice);
        numPrice.Value = 199;

        var gDisc = G("直接折扣", 12, 80, 300, 60);
        L("折扣（几折）：", 14, 28, gDisc);
        numDiscount = N(120, 24, 1, gDisc, 9.9);
        numDiscount.Value = 8;
        L("折", 236, 28, gDisc);

        var gStair = G("满减（每行一档，如：满100减20 或 100,20）", 12, 148, 300, 150);
        txtStairs = new TextBox { Multiline = true, Location = new Point(12, 22), Size = new Size(274, 116), ScrollBars = ScrollBars.Vertical };
        txtStairs.Text = "满100减10\r\n满200减30\r\n满300减50";
        gStair.Controls.Add(txtStairs);

        var gGift = G("满赠（赠品成本计入让利）", 12, 306, 300, 90);
        L("满（元）：", 14, 30, gGift);
        numGiftMin = N(90, 26, 2, gGift);
        numGiftMin.Value = 100;
        L("赠品成本（元）：", 14, 58, gGift);
        numGiftCost = N(110, 54, 2, gGift);
        numGiftCost.Value = 8;

        var gSecond = G("第二件半价", 12, 404, 300, 56);
        chkSecond = new CheckBox { Text = "启用（按购买 2 件估算）", Location = new Point(14, 24), AutoSize = true, Checked = true };
        gSecond.Controls.Add(chkSecond);

        var gStack = G("叠加满减（两档同时满门槛则叠加）", 12, 468, 300, 120);
        chkStack = new CheckBox { Text = "启用叠加计算", Location = new Point(14, 20), AutoSize = true, Checked = true };
        gStack.Controls.Add(chkStack);
        L("满", 16, 48, gStack); numSt1M = N(40, 44, 2, gStack);
        L("减", 158, 48, gStack); numSt1N = N(182, 44, 2, gStack);
        numSt1M.Value = 100; numSt1N.Value = 10;
        L("满", 16, 80, gStack); numSt2M = N(40, 76, 2, gStack);
        L("减", 158, 80, gStack); numSt2N = N(182, 76, 2, gStack);
        numSt2M.Value = 300; numSt2N.Value = 40;

        var btn = new Button { Text = "生成对比", Location = new Point(12, 598), Width = 130, Height = 30 };
        btn.Click += (s, e) => Calc();
        Controls.Add(btn);

        lv = new ListView
        {
            Location = new Point(326, 12),
            Size = new Size(570, 560),
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        lv.Columns.Add("方案", 150);
        lv.Columns.Add("实付总价", 100, HorizontalAlignment.Right);
        lv.Columns.Add("折后单价", 100, HorizontalAlignment.Right);
        lv.Columns.Add("优惠金额", 100, HorizontalAlignment.Right);
        lv.Columns.Add("相当于", 90, HorizontalAlignment.Right);
        Controls.Add(lv);

        lblStatus = new Label { Location = new Point(326, 580), Size = new Size(400, 22), AutoSize = false };
        Controls.Add(lblStatus);

        var btnCopy = new Button { Text = "复制结果", Location = new Point(326, 598), Width = 130, Height = 30 };
        btnCopy.Click += (s, e) => CopyResult();
        Controls.Add(btnCopy);
    }

    // 支持「满100减20」和「100,20」两种写法
    static readonly Regex ReFull = new Regex(@"满\s*(\d+(?:\.\d+)?)\s*减\s*(\d+(?:\.\d+)?)");
    static readonly Regex RePair = new Regex(@"(\d+(?:\.\d+)?)\s*[,，]\s*(\d+(?:\.\d+)?)");

    void AddRow(string plan, double pay, double unit, double save, double zhe)
    {
        var it = new ListViewItem(plan);
        it.SubItems.Add(pay.ToString("N2"));
        it.SubItems.Add(unit.ToString("N2"));
        it.SubItems.Add(save.ToString("N2"));
        it.SubItems.Add(zhe.ToString("0.#") + "折");
        lv.Items.Add(it);
    }

    void Calc()
    {
        try
        {
            lv.Items.Clear();
            double p = (double)numPrice.Value;
            if (p <= 0) { MessageBox.Show("请先输入大于 0 的原价。", "提示"); return; }

            // 直接折扣
            double d = (double)numDiscount.Value;
            if (d > 0 && d < 10)
            {
                double pay = p * d / 10;
                AddRow("直接" + d.ToString("0.#") + "折", pay, pay, p - pay, d);
            }

            // 阶梯满减：原价只按最高满足档减一次
            double bestCut = 0; string bestName = null;
            foreach (var line in txtStairs.Lines)
            {
                string t = (line ?? "").Trim();
                if (t.Length == 0) continue;
                Match m = ReFull.Match(t);
                if (!m.Success) m = RePair.Match(t);
                if (!m.Success) continue;
                double min = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                double cut = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                if (cut >= min) continue; // 减额大于门槛视为非法档
                if (p >= min && cut > bestCut) { bestCut = cut; bestName = "满" + min.ToString("0.##") + "减" + cut.ToString("0.##"); }
            }
            if (bestName != null)
            {
                double pay = p - bestCut;
                AddRow(bestName + "（阶梯取最优档）", pay, pay, bestCut, pay / p * 10);
            }

            // 满赠
            double gmin = (double)numGiftMin.Value, gcost = (double)numGiftCost.Value;
            if (gcost > 0 && p >= gmin)
            {
                double zhe = p / (p + gcost) * 10;
                AddRow("满" + gmin.ToString("0.##") + "赠（成本" + gcost.ToString("0.##") + "）", p, p - gcost, gcost, zhe);
            }

            // 第二件半价（按 2 件）
            if (chkSecond.Checked)
            {
                double pay2 = p * 1.5;
                AddRow("第二件半价（购2件）", pay2, p * 0.75, p * 0.5, 7.5);
            }

            // 叠加两档满减
            if (chkStack.Checked)
            {
                double m1 = (double)numSt1M.Value, n1 = (double)numSt1N.Value;
                double m2 = (double)numSt2M.Value, n2 = (double)numSt2N.Value;
                if (p >= m1 && p >= m2 && n1 + n2 > 0)
                {
                    double pay = p - n1 - n2;
                    if (pay < 0) pay = 0;
                    AddRow("叠加满" + m1.ToString("0.##") + "减" + n1.ToString("0.##") + " & 满" + m2.ToString("0.##") + "减" + n2.ToString("0.##"),
                        pay, pay, p - pay, pay / p * 10);
                }
            }

            lblStatus.Text = "共 " + lv.Items.Count + " 个方案。相当于几折 = 实付 ÷ 原价 × 10。";
        }
        catch (Exception ex) { MessageBox.Show("计算失败：" + ex.Message, "错误"); }
    }

    void CopyResult()
    {
        if (lv.Items.Count == 0) { MessageBox.Show("请先生成对比。", "提示"); return; }
        try
        {
            var sb = new StringBuilder();
            sb.Append("方案\t实付总价\t折后单价\t优惠金额\t相当于");
            sb.AppendLine();
            foreach (ListViewItem it in lv.Items)
            {
                for (int i = 0; i < it.SubItems.Count; i++)
                {
                    if (i > 0) sb.Append('\t');
                    sb.Append(it.SubItems[i].Text);
                }
                sb.AppendLine();
            }
            Clipboard.SetText(sb.ToString());
            lblStatus.Text = "已复制到剪贴板。";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
    }
}
