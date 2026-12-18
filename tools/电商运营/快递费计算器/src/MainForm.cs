using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    // 计价模板：首重价 + 续重每kg价 + 每单固定费
    class Tpl { public string Name = ""; public double First = 8, Cont = 2, Fixed = 0; }

    List<Tpl> tpls = new List<Tpl>();
    ComboBox cboTpl;
    NumericUpDown numFirst, numCont, numFixed;
    TextBox txtInput;
    ListView lv;
    Label lblTotal, lblStatus;

    string FilePath
    {
        get
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "快递费计算器");
            Directory.CreateDirectory(d);
            return Path.Combine(d, "templates.csv");
        }
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "快递费计算器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(880, 600);
        MinimumSize = new Size(780, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        LoadTpls();
    }

    static Label L(string t, int x, int y, Control p)
    {
        var l = new Label { Text = t, Location = new Point(x, y), AutoSize = true };
        p.Controls.Add(l);
        return l;
    }

    static NumericUpDown N(int x, int y, int dp, Control p)
    {
        var n = new NumericUpDown { Location = new Point(x, y), Width = 110, DecimalPlaces = dp, Maximum = 999999, TextAlign = HorizontalAlignment.Right };
        p.Controls.Add(n);
        return n;
    }

    static bool TryD(string s, out double v)
    {
        v = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim();
        bool ok = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        return ok && !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }

    void BuildUI()
    {
        var gTpl = new GroupBox { Text = "计价模板", Location = new Point(12, 12), Size = new Size(300, 230) };
        Controls.Add(gTpl);

        L("模板：", 16, 30, gTpl);
        cboTpl = new ComboBox { Location = new Point(60, 26), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        cboTpl.SelectedIndexChanged += (s, e) => ShowTpl();
        gTpl.Controls.Add(cboTpl);

        L("首重价（元）：", 16, 66, gTpl);
        numFirst = N(120, 62, 2, gTpl);
        L("续重每公斤（元）：", 16, 100, gTpl);
        numCont = N(130, 96, 2, gTpl);
        L("每单固定费（元）：", 16, 134, gTpl);
        numFixed = N(130, 130, 2, gTpl);

        var btnSave = new Button { Text = "保存模板修改", Location = new Point(16, 170), Width = 120 };
        btnSave.Click += (s, e) => SaveCurrent();
        gTpl.Controls.Add(btnSave);
        var btnNew = new Button { Text = "新建", Location = new Point(142, 170), Width = 60 };
        btnNew.Click += (s, e) => NewTpl();
        gTpl.Controls.Add(btnNew);
        var btnDel = new Button { Text = "删除", Location = new Point(208, 170), Width = 60 };
        btnDel.Click += (s, e) => DelTpl();
        gTpl.Controls.Add(btnDel);

        var gRule = new GroupBox { Text = "计费规则", Location = new Point(12, 250), Size = new Size(300, 130) };
        gRule.Controls.Add(new Label
        {
            Text = "不足 1kg 按首重计；超过 1kg 的部分按续重每公斤向上取整（如 1.4kg 收 1kg 续重、2.3kg 收 2kg 续重），再加每单固定费。",
            Location = new Point(14, 22),
            Size = new Size(272, 96)
        });
        Controls.Add(gRule);

        var gInput = new GroupBox { Text = "批量重量（每行一个重量kg，或 名称TAB重量）", Location = new Point(326, 12), Size = new Size(530, 180) };
        txtInput = new TextBox { Multiline = true, Location = new Point(10, 20), Size = new Size(510, 118), ScrollBars = ScrollBars.Vertical };
        txtInput.Text = "订单1\t0.8\r\n订单2\t1.4\r\n3.2";
        gInput.Controls.Add(txtInput);
        var btnCalc = new Button { Text = "计算运费", Location = new Point(10, 144), Width = 110 };
        btnCalc.Click += (s, e) => Calc();
        gInput.Controls.Add(btnCalc);
        var btnCopy = new Button { Text = "复制结果", Location = new Point(130, 144), Width = 110 };
        btnCopy.Click += (s, e) => CopyResult();
        gInput.Controls.Add(btnCopy);
        Controls.Add(gInput);

        lv = new ListView
        {
            Location = new Point(326, 200),
            Size = new Size(530, 320),
            View = View.Details, FullRowSelect = true, GridLines = true
        };
        lv.Columns.Add("名称", 220);
        lv.Columns.Add("重量kg", 90, HorizontalAlignment.Right);
        lv.Columns.Add("续重kg", 90, HorizontalAlignment.Right);
        lv.Columns.Add("运费", 110, HorizontalAlignment.Right);
        Controls.Add(lv);

        lblTotal = new Label { Location = new Point(326, 526), Size = new Size(260, 24), AutoSize = false, ForeColor = Color.Firebrick, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
        Controls.Add(lblTotal);
        lblStatus = new Label { Location = new Point(596, 526), Size = new Size(260, 24), AutoSize = false };
        Controls.Add(lblStatus);
    }

    // ---------- 模板管理 ----------
    void LoadTpls()
    {
        try
        {
            tpls.Clear();
            if (File.Exists(FilePath))
            {
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    string[] p = line.Split(',');
                    if (p.Length >= 4 && p[0] != "名称")
                    {
                        double a, b, c;
                        if (double.TryParse(p[1], out a) && double.TryParse(p[2], out b) && double.TryParse(p[3], out c))
                            tpls.Add(new Tpl { Name = p[0], First = a, Cont = b, Fixed = c });
                    }
                }
            }
            if (tpls.Count == 0)
            {
                tpls.Add(new Tpl { Name = "中通快递", First = 8, Cont = 2, Fixed = 0 });
                tpls.Add(new Tpl { Name = "圆通速递", First = 8, Cont = 2, Fixed = 0 });
                tpls.Add(new Tpl { Name = "顺丰速运", First = 13, Cont = 5, Fixed = 0 });
                SaveTpls();
            }
            RefreshTplList();
        }
        catch (Exception ex) { MessageBox.Show("读取模板失败：" + ex.Message, "错误"); }
    }

    void SaveTpls()
    {
        try
        {
            var sb = new StringBuilder("名称,首重价,续重价,固定费\r\n");
            foreach (var t in tpls)
                sb.AppendLine(t.Name + "," + t.First.ToString("0.##") + "," + t.Cont.ToString("0.##") + "," + t.Fixed.ToString("0.##"));
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex) { MessageBox.Show("保存模板失败：" + ex.Message, "错误"); }
    }

    void RefreshTplList()
    {
        cboTpl.Items.Clear();
        foreach (var t in tpls) cboTpl.Items.Add(t.Name);
        if (cboTpl.Items.Count > 0) cboTpl.SelectedIndex = 0;
    }

    void ShowTpl()
    {
        int i = cboTpl.SelectedIndex;
        if (i < 0) return;
        numFirst.Value = (decimal)tpls[i].First;
        numCont.Value = (decimal)tpls[i].Cont;
        numFixed.Value = (decimal)tpls[i].Fixed;
    }

    void SaveCurrent()
    {
        int i = cboTpl.SelectedIndex;
        if (i < 0) return;
        tpls[i].First = (double)numFirst.Value;
        tpls[i].Cont = (double)numCont.Value;
        tpls[i].Fixed = (double)numFixed.Value;
        SaveTpls();
        lblStatus.Text = "模板「" + tpls[i].Name + "」已保存。";
    }

    void NewTpl()
    {
        string name = "";
        using (var f = new Form
        {
            Text = "新建模板",
            Font = Font,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false,
            ClientSize = new Size(320, 110)
        })
        {
            new Label { Text = "模板名称：", Location = new Point(14, 16), AutoSize = true, Parent = f };
            var box = new TextBox { Location = new Point(90, 12), Width = 200, Parent = f };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(140, 60), Width = 70, Parent = f };
            new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(220, 60), Width = 70, Parent = f };
            f.AcceptButton = ok; f.CancelButton = (Button)f.Controls[f.Controls.Count - 1];
            if (f.ShowDialog() != DialogResult.OK) return;
            name = box.Text.Trim();
        }
        if (name.Length == 0) { MessageBox.Show("名称不能为空。", "提示"); return; }
        foreach (var t in tpls) if (t.Name == name) { MessageBox.Show("模板已存在。", "提示"); return; }
        tpls.Add(new Tpl { Name = name, First = (double)numFirst.Value, Cont = (double)numCont.Value, Fixed = (double)numFixed.Value });
        SaveTpls(); RefreshTplList();
        cboTpl.SelectedIndex = cboTpl.Items.Count - 1;
    }

    void DelTpl()
    {
        int i = cboTpl.SelectedIndex;
        if (i < 0) return;
        if (tpls.Count <= 1) { MessageBox.Show("至少保留一个模板。", "提示"); return; }
        var r = MessageBox.Show("确定删除模板「" + tpls[i].Name + "」？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        tpls.RemoveAt(i);
        SaveTpls(); RefreshTplList();
    }

    // ---------- 计算 ----------
    double FeeOf(double w, Tpl t)
    {
        // 不足 1kg 按首重；超出部分向上取整按续重；先四舍五入消除浮点误差
        double extra = w <= 1 ? 0 : Math.Ceiling(Math.Round(w - 1.0, 6));
        return t.First + extra * t.Cont + t.Fixed;
    }

    void Calc()
    {
        try
        {
            int i = cboTpl.SelectedIndex;
            if (i < 0) { MessageBox.Show("请先选择模板。", "提示"); return; }
            // 面板上的值优先于已保存值
            var t = new Tpl
            {
                Name = tpls[i].Name,
                First = (double)numFirst.Value,
                Cont = (double)numCont.Value,
                Fixed = (double)numFixed.Value
            };
            lv.Items.Clear();
            double total = 0;
            int ok = 0, skip = 0;
            var lines = txtInput.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                string s = line.Trim();
                if (s.Length == 0) continue;
                string[] parts = s.Split(new[] { '\t', ',', '，' });
                string name; double w;
                if (parts.Length >= 2 && TryD(parts[parts.Length - 1], out w)) name = parts[0].Trim();
                else if (TryD(s, out w)) name = "包裹" + (ok + 1);
                else { skip++; continue; }

                double fee = FeeOf(w, t);
                var it = new ListViewItem(name);
                it.SubItems.Add(w.ToString("0.##"));
                it.SubItems.Add(w <= 1 ? "0" : Math.Ceiling(Math.Round(w - 1.0, 6)).ToString("0.##"));
                it.SubItems.Add(fee.ToString("N2"));
                lv.Items.Add(it);
                total += fee;
                ok++;
            }
            lblTotal.Text = "合计：" + total.ToString("N2") + " 元";
            lblStatus.Text = "模板「" + t.Name + "」成功 " + ok + " 行，跳过 " + skip + " 行。";
        }
        catch (Exception ex) { MessageBox.Show("计算失败：" + ex.Message, "错误"); }
    }

    void CopyResult()
    {
        if (lv.Items.Count == 0) { MessageBox.Show("请先计算。", "提示"); return; }
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("名称\t重量kg\t续重kg\t运费");
            foreach (ListViewItem it in lv.Items)
                sb.AppendLine(it.SubItems[0].Text + "\t" + it.SubItems[1].Text + "\t" + it.SubItems[2].Text + "\t" + it.SubItems[3].Text);
            sb.Append(lblTotal.Text);
            Clipboard.SetText(sb.ToString());
            lblStatus.Text = "已复制到剪贴板。";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
    }
}
