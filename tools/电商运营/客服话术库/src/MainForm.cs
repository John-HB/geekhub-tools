using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    // 话术库：分类名 → 话术列表
    List<KeyValuePair<string, List<string>>> cats = new List<KeyValuePair<string, List<string>>>();

    TextBox txtSearch;
    ListBox lbCats, lbScripts;
    TextBox txtEditor;
    Label lblStatus;
    // 搜索模式下保存 (分类, 原文)，用于双击复制
    List<KeyValuePair<string, string>> searchHits = new List<KeyValuePair<string, string>>();

    string FilePath
    {
        get
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "客服话术库");
            Directory.CreateDirectory(d);
            return Path.Combine(d, "scripts.txt");
        }
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "客服话术库";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(900, 620);
        MinimumSize = new Size(780, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        LoadData();
    }

    static Button Btn(string t, int x, int y, int w, Control p, EventHandler onClick)
    {
        var b = new Button { Text = t, Location = new Point(x, y), Width = w };
        b.Click += onClick;
        p.Controls.Add(b);
        return b;
    }

    void BuildUI()
    {
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 40 };
        new Label { Text = "搜索：", Location = new Point(10, 12), AutoSize = true, Parent = pnlTop };
        txtSearch = new TextBox { Location = new Point(60, 8), Width = 240, Parent = pnlTop };
        txtSearch.TextChanged += (s, e) => RefreshScripts();
        Btn("导入 txt", 320, 6, 90, pnlTop, (s, e) => ImportTxt());
        Btn("导出 txt", 415, 6, 90, pnlTop, (s, e) => ExportTxt());
        lblStatus = new Label { Location = new Point(520, 12), Size = new Size(360, 22), AutoSize = false, Parent = pnlTop };
        Controls.Add(pnlTop);

        var pnlLeft = new Panel { Dock = DockStyle.Left, Width = 210 };
        lbCats = new ListBox { Location = new Point(8, 8), Size = new Size(192, 420) };
        lbCats.SelectedIndexChanged += (s, e) => { RefreshScripts(); };
        pnlLeft.Controls.Add(lbCats);
        Btn("添加分类", 8, 436, 90, pnlLeft, (s, e) => AddCat());
        Btn("重命名", 104, 436, 90, pnlLeft, (s, e) => RenameCat());
        Btn("删除分类", 8, 470, 90, pnlLeft, (s, e) => DelCat());
        Btn("添加默认分类", 104, 470, 96, pnlLeft, (s, e) => SeedDefault(true));
        Controls.Add(pnlLeft);

        var pnlMain = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        lbScripts = new ListBox { Location = new Point(8, 8), Size = new Size(640, 360) };
        lbScripts.DoubleClick += (s, e) => CopySelected();
        pnlMain.Controls.Add(lbScripts);

        new Label { Text = "话术内容（编辑后点添加/保存）：", Location = new Point(8, 376), AutoSize = true, Parent = pnlMain };
        txtEditor = new TextBox { Location = new Point(8, 398), Size = new Size(640, 60), Multiline = true, ScrollBars = ScrollBars.Vertical };
        pnlMain.Controls.Add(txtEditor);
        Btn("添加话术", 8, 466, 100, pnlMain, (s, e) => AddScript());
        Btn("保存修改", 116, 466, 100, pnlMain, (s, e) => SaveScript());
        Btn("删除话术", 224, 466, 100, pnlMain, (s, e) => DelScript());
        Btn("复制", 332, 466, 80, pnlMain, (s, e) => CopySelected());
        Controls.Add(pnlMain);
        pnlMain.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }

    // ---------- 数据读写 ----------
    void LoadData()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                Parse(File.ReadAllText(FilePath, Encoding.UTF8));
            }
            else
            {
                SeedDefault(false);
                SaveData();
            }
            RefreshCats();
        }
        catch (Exception ex) { MessageBox.Show("读取话术库失败：" + ex.Message, "错误"); }
    }

    void Parse(string text)
    {
        cats.Clear();
        foreach (var raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string line = raw.Trim();
            if (line.StartsWith("[分类]", StringComparison.Ordinal))
            {
                string name = line.Substring(4).Trim();
                if (name.Length > 0) cats.Add(new KeyValuePair<string, List<string>>(name, new List<string>()));
            }
            else if (cats.Count > 0)
            {
                cats[cats.Count - 1].Value.Add(line);
            }
        }
    }

    void SaveData()
    {
        try
        {
            var sb = new StringBuilder();
            foreach (var c in cats)
            {
                sb.AppendLine("[分类]" + c.Key);
                foreach (var s in c.Value) sb.AppendLine(s);
            }
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误"); }
    }

    void SeedDefault(bool append)
    {
        if (!append && cats.Count > 0) return;
        Add("欢迎语", new[] { "欢迎光临！请问有什么可以帮您？", "您好，欢迎来到本店，很高兴为您服务~" });
        Add("催付", new[] { "亲，看到您拍下了宝贝还没付款哦，库存紧张，尽快完成支付就能安排发货啦~", "您好，订单还未支付，如需修改收货信息请尽快告知我们哦。" });
        Add("售后", new[] { "非常抱歉给您带来不便，麻烦您拍一下问题照片，我们马上为您处理。", "收到您的反馈了，我们会尽快核实并在 24 小时内给您答复。" });
        Add("物流", new[] { "您的包裹已发出，可在订单页查看物流轨迹，预计 3 天内送达。", "物流显示异常的订单我们已联系快递核实，请您稍等，有结果第一时间同步您。" });
        Add("退款", new[] { "收到您的退货后我们会尽快验收，退款将在 1-3 个工作日内原路返回。", "亲，您的退款申请已提交成功，请留意账户到账通知哦。" });
        if (append) { RefreshCats(); SaveData(); }
    }

    void Add(string name, string[] items)
    {
        var list = new List<string>(items);
        cats.Add(new KeyValuePair<string, List<string>>(name, list));
    }

    // ---------- 分类操作 ----------
    void RefreshCats()
    {
        string old = lbCats.SelectedItem as string;
        lbCats.BeginUpdate();
        lbCats.Items.Clear();
        foreach (var c in cats) lbCats.Items.Add(c.Key);
        lbCats.EndUpdate();
        int idx = lbCats.Items.IndexOf(old);
        lbCats.SelectedIndex = idx >= 0 ? idx : (lbCats.Items.Count > 0 ? 0 : -1);
    }

    int CurCatIndex()
    {
        if (lbCats.SelectedIndex < 0) return -1;
        string name = lbCats.SelectedItem.ToString();
        for (int i = 0; i < cats.Count; i++)
            if (cats[i].Key == name) return i;
        return -1;
    }

    static string AskText(string title, string label, string init)
    {
        using (var f = new Form
        {
            Text = title,
            Font = new Font("Microsoft YaHei UI", 9F),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false,
            ClientSize = new Size(360, 120)
        })
        {
            new Label { Text = label, Location = new Point(12, 14), AutoSize = true, Parent = f };
            var box = new TextBox { Location = new Point(12, 40), Width = 330, Text = init ?? "", Parent = f };
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(180, 80), Width = 75, Parent = f };
            var no = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(265, 80), Width = 75, Parent = f };
            f.AcceptButton = ok; f.CancelButton = no;
            return f.ShowDialog() == DialogResult.OK ? box.Text.Trim() : null;
        }
    }

    void AddCat()
    {
        string name = AskText("添加分类", "分类名称：", "");
        if (string.IsNullOrEmpty(name)) return;
        foreach (var c in cats) if (c.Key == name) { MessageBox.Show("分类已存在。", "提示"); return; }
        cats.Add(new KeyValuePair<string, List<string>>(name, new List<string>()));
        RefreshCats(); SaveData();
    }

    void RenameCat()
    {
        int i = CurCatIndex();
        if (i < 0) { MessageBox.Show("请先选择分类。", "提示"); return; }
        string name = AskText("重命名分类", "新名称：", cats[i].Key);
        if (string.IsNullOrEmpty(name) || name == cats[i].Key) return;
        foreach (var c in cats) if (c.Key == name) { MessageBox.Show("分类已存在。", "提示"); return; }
        cats[i] = new KeyValuePair<string, List<string>>(name, cats[i].Value);
        RefreshCats(); SaveData();
    }

    void DelCat()
    {
        int i = CurCatIndex();
        if (i < 0) { MessageBox.Show("请先选择分类。", "提示"); return; }
        var r = MessageBox.Show("确定删除分类「" + cats[i].Key + "」及其全部 " + cats[i].Value.Count + " 条话术？",
            "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        cats.RemoveAt(i);
        RefreshCats(); SaveData();
    }

    // ---------- 话术操作 ----------
    void RefreshScripts()
    {
        lbScripts.BeginUpdate();
        lbScripts.Items.Clear();
        searchHits.Clear();
        string kw = (txtSearch.Text ?? "").Trim();
        if (kw.Length > 0)
        {
            foreach (var c in cats)
                foreach (var s in c.Value)
                    if (s.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 || c.Key.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lbScripts.Items.Add("[" + c.Key + "] " + s);
                        searchHits.Add(new KeyValuePair<string, string>(c.Key, s));
                    }
        }
        else
        {
            int i = CurCatIndex();
            if (i >= 0)
                foreach (var s in cats[i].Value)
                {
                    lbScripts.Items.Add(s);
                    searchHits.Add(new KeyValuePair<string, string>(cats[i].Key, s));
                }
        }
        lbScripts.EndUpdate();
    }

    string RawSelected()
    {
        int i = lbScripts.SelectedIndex;
        if (i < 0 || i >= searchHits.Count) return null;
        return searchHits[i].Value;
    }

    void CopySelected()
    {
        string raw = RawSelected();
        if (raw == null) { MessageBox.Show("请先选择一条话术。", "提示"); return; }
        try
        {
            Clipboard.SetText(raw);
            lblStatus.Text = "已复制：" + (raw.Length > 22 ? raw.Substring(0, 22) + "…" : raw);
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
    }

    // 多行输入压成单行存储，保证 txt 格式一行一条
    static string OneLine(string s) { return (s ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); }

    void AddScript()
    {
        if ((txtSearch.Text ?? "").Trim().Length > 0) { MessageBox.Show("搜索模式下不能添加，请先清空搜索框。", "提示"); return; }
        int i = CurCatIndex();
        if (i < 0) { MessageBox.Show("请先选择分类。", "提示"); return; }
        string t = OneLine(txtEditor.Text);
        if (t.Length == 0) { MessageBox.Show("话术内容不能为空。", "提示"); return; }
        cats[i].Value.Add(t);
        txtEditor.Text = "";
        RefreshScripts(); SaveData();
        lbScripts.SelectedIndex = lbScripts.Items.Count - 1;
        lblStatus.Text = "已添加到「" + cats[i].Key + "」。";
    }

    void SaveScript()
    {
        if ((txtSearch.Text ?? "").Trim().Length > 0) { MessageBox.Show("搜索模式下不能修改，请先清空搜索框。", "提示"); return; }
        int i = CurCatIndex();
        int sel = lbScripts.SelectedIndex;
        if (i < 0 || sel < 0) { MessageBox.Show("请先选中一条话术。", "提示"); return; }
        string t = OneLine(txtEditor.Text);
        if (t.Length == 0) { MessageBox.Show("话术内容不能为空。", "提示"); return; }
        cats[i].Value[sel] = t;
        RefreshScripts(); SaveData();
        lbScripts.SelectedIndex = sel;
        lblStatus.Text = "已保存修改。";
    }

    void DelScript()
    {
        if ((txtSearch.Text ?? "").Trim().Length > 0) { MessageBox.Show("搜索模式下不能删除，请先清空搜索框。", "提示"); return; }
        int i = CurCatIndex();
        int sel = lbScripts.SelectedIndex;
        if (i < 0 || sel < 0) { MessageBox.Show("请先选中一条话术。", "提示"); return; }
        var r = MessageBox.Show("确定删除这条话术？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        cats[i].Value.RemoveAt(sel);
        RefreshScripts(); SaveData();
    }

    // ---------- 导入导出 ----------
    void ImportTxt()
    {
        using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var parsed = new List<KeyValuePair<string, List<string>>>();
                foreach (var raw in File.ReadAllLines(dlg.FileName, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("[分类]", StringComparison.Ordinal))
                    {
                        string name = line.Substring(4).Trim();
                        if (name.Length > 0) parsed.Add(new KeyValuePair<string, List<string>>(name, new List<string>()));
                    }
                    else if (parsed.Count > 0 && line.Length > 0)
                        parsed[parsed.Count - 1].Value.Add(line);
                }
                if (parsed.Count == 0) { MessageBox.Show("文件中没有找到 [分类] 标记行。", "提示"); return; }
                var r = MessageBox.Show("是=追加到现有话术库\n否=替换全部话术库", "导入方式",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.Yes)
                {
                    // 同名分类合并
                    foreach (var p in parsed)
                    {
                        int idx = -1;
                        for (int i = 0; i < cats.Count; i++) if (cats[i].Key == p.Key) idx = i;
                        if (idx >= 0) cats[idx].Value.AddRange(p.Value);
                        else cats.Add(p);
                    }
                }
                else cats = parsed;
                RefreshCats(); SaveData();
                MessageBox.Show("导入完成，共 " + parsed.Count + " 个分类。", "完成");
            }
            catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
        }
    }

    void ExportTxt()
    {
        using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "话术库_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var sb = new StringBuilder();
                foreach (var c in cats)
                {
                    sb.AppendLine("[分类]" + c.Key);
                    foreach (var s in c.Value) sb.AppendLine(s);
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
