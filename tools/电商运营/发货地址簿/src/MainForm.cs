using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    // 一条地址记录
    class Addr
    {
        public string Name = "", Phone = "", Region = "", Detail = "", Remark = "";
        public string Full() { return Name + " " + Phone + " " + Region + " " + Detail; }
        public bool Match(string kw)
        {
            return Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                || Phone.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                || Region.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                || Detail.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                || Remark.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    List<Addr> all = new List<Addr>();
    ListView lv;
    TextBox txtSearch;
    Label lblStatus;

    string FilePath
    {
        get
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "发货地址簿");
            Directory.CreateDirectory(d);
            return Path.Combine(d, "addresses.csv");
        }
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "发货地址簿";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(920, 600);
        MinimumSize = new Size(800, 520);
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

    // ---------- CSV 读写（RFC4180） ----------
    static string Esc(string s)
    {
        if (s == null) s = "";
        bool need = s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0;
        if (!need) return s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuote = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuote)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuote = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == '"') inQuote = true;
                else if (c == ',') { row.Add(field.ToString()); field.Length = 0; }
                else if (c == '\r') { }
                else if (c == '\n') { row.Add(field.ToString()); field.Length = 0; rows.Add(row.ToArray()); row.Clear(); }
                else field.Append(c);
            }
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }

    void LoadData()
    {
        try
        {
            all.Clear();
            if (File.Exists(FilePath))
            {
                var rows = ParseCsv(File.ReadAllText(FilePath, Encoding.UTF8));
                foreach (var r in rows)
                {
                    if (r.Length >= 5 && r[0] == "姓名") continue; // 表头
                    if (r.Length == 0 || (r.Length == 1 && r[0].Length == 0)) continue;
                    var a = new Addr
                    {
                        Name = r.Length > 0 ? r[0] : "",
                        Phone = r.Length > 1 ? r[1] : "",
                        Region = r.Length > 2 ? r[2] : "",
                        Detail = r.Length > 3 ? r[3] : "",
                        Remark = r.Length > 4 ? r[4] : ""
                    };
                    all.Add(a);
                }
            }
            RefreshList();
        }
        catch (Exception ex) { MessageBox.Show("读取地址簿失败：" + ex.Message, "错误"); }
    }

    void SaveData()
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("姓名,电话,省市区,详细地址,备注");
            foreach (var a in all)
                sb.AppendLine(string.Join(",", Esc(a.Name), Esc(a.Phone), Esc(a.Region), Esc(a.Detail), Esc(a.Remark)));
            File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误"); }
    }

    // ---------- UI ----------
    void BuildUI()
    {
        var pnlTop = new Panel { Dock = DockStyle.Top, Height = 40 };
        Btn("新建", 10, 6, 70, pnlTop, (s, e) => EditAddr(null));
        Btn("编辑", 85, 6, 70, pnlTop, (s, e) => EditSelected());
        Btn("删除", 160, 6, 70, pnlTop, (s, e) => DelSelected());
        Btn("复制完整地址", 235, 6, 110, pnlTop, (s, e) => CopyFull());
        Btn("导入 CSV", 350, 6, 90, pnlTop, (s, e) => ImportCsv());
        Btn("导出 CSV", 445, 6, 90, pnlTop, (s, e) => ExportCsv());
        new Label { Text = "搜索：", Location = new Point(550, 12), AutoSize = true, Parent = pnlTop };
        txtSearch = new TextBox { Location = new Point(600, 8), Width = 200, Parent = pnlTop };
        txtSearch.TextChanged += (s, e) => RefreshList();
        Controls.Add(pnlTop);

        lv = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        lv.Columns.Add("姓名", 100);
        lv.Columns.Add("电话", 120);
        lv.Columns.Add("省市区", 180);
        lv.Columns.Add("详细地址", 280);
        lv.Columns.Add("备注", 180);
        lv.DoubleClick += (s, e) => EditSelected();
        Controls.Add(lv);

        lblStatus = new Label { Dock = DockStyle.Bottom, Height = 24, Text = "共 0 条。" };
        Controls.Add(lblStatus);
        lv.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
    }

    void RefreshList()
    {
        lv.BeginUpdate();
        lv.Items.Clear();
        string kw = (txtSearch.Text ?? "").Trim();
        foreach (var a in all)
        {
            if (kw.Length > 0 && !a.Match(kw)) continue;
            var it = new ListViewItem(a.Name);
            it.SubItems.Add(a.Phone);
            it.SubItems.Add(a.Region);
            it.SubItems.Add(a.Detail);
            it.SubItems.Add(a.Remark);
            lv.Items.Add(it);
        }
        lv.EndUpdate();
        lblStatus.Text = "共 " + all.Count + " 条，当前显示 " + lv.Items.Count + " 条。";
    }

    Addr Selected()
    {
        if (lv.SelectedItems.Count == 0)
        {
            MessageBox.Show("请先在列表中选择一条地址。", "提示");
            return null;
        }
        string name = lv.SelectedItems[0].SubItems[0].Text;
        string phone = lv.SelectedItems[0].SubItems[1].Text;
        foreach (var a in all)
            if (a.Name == name && a.Phone == phone) return a;
        return null;
    }

    void EditAddr(Addr a)
    {
        bool isNew = a == null;
        var f = new Form
        {
            Text = isNew ? "新建地址" : "编辑地址",
            Font = new Font("Microsoft YaHei UI", 9F),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false,
            ClientSize = new Size(420, 260)
        };
        var labels = new[] { "姓名：", "电话：", "省市区：", "详细地址：", "备注：" };
        var boxes = new TextBox[5];
        for (int i = 0; i < 5; i++)
        {
            new Label { Text = labels[i], Location = new Point(16, 18 + i * 38), AutoSize = true, Parent = f };
            boxes[i] = new TextBox { Location = new Point(110, 14 + i * 38), Width = 280 };
            if (isNew) boxes[i].Text = "";
            else boxes[i].Text = new[] { a.Name, a.Phone, a.Region, a.Detail, a.Remark }[i];
            f.Controls.Add(boxes[i]);
        }
        var ok = new Button { Text = "保存", DialogResult = DialogResult.OK, Location = new Point(230, 220), Width = 75, Parent = f };
        var no = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(315, 220), Width = 75, Parent = f };
        f.AcceptButton = ok; f.CancelButton = no;
        if (f.ShowDialog() != DialogResult.OK) return;

        if (boxes[0].Text.Trim().Length == 0) { MessageBox.Show("姓名不能为空。", "提示"); return; }

        if (isNew)
        {
            var n = new Addr
            {
                Name = boxes[0].Text.Trim(), Phone = boxes[1].Text.Trim(),
                Region = boxes[2].Text.Trim(), Detail = boxes[3].Text.Trim(),
                Remark = boxes[4].Text.Trim()
            };
            all.Add(n);
        }
        else
        {
            a.Name = boxes[0].Text.Trim(); a.Phone = boxes[1].Text.Trim();
            a.Region = boxes[2].Text.Trim(); a.Detail = boxes[3].Text.Trim();
            a.Remark = boxes[4].Text.Trim();
        }
        SaveData(); RefreshList();
    }

    void EditSelected()
    {
        var a = Selected();
        if (a != null) EditAddr(a);
    }

    void DelSelected()
    {
        var a = Selected();
        if (a == null) return;
        var r = MessageBox.Show("确定删除「" + a.Name + "」的地址？", "确认删除",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        all.Remove(a);
        SaveData(); RefreshList();
    }

    void CopyFull()
    {
        var a = Selected();
        if (a == null) return;
        try
        {
            Clipboard.SetText(a.Full());
            lblStatus.Text = "已复制：" + a.Full();
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
    }

    void ImportCsv()
    {
        using (var dlg = new OpenFileDialog { Filter = "CSV 文件|*.csv|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var rows = ParseCsv(File.ReadAllText(dlg.FileName, Encoding.UTF8));
                int ok = 0;
                foreach (var r in rows)
                {
                    if (r.Length > 0 && r[0] == "姓名") continue;
                    if (r.Length == 0 || (r.Length == 1 && r[0].Trim().Length == 0)) continue;
                    all.Add(new Addr
                    {
                        Name = r.Length > 0 ? r[0].Trim() : "",
                        Phone = r.Length > 1 ? r[1].Trim() : "",
                        Region = r.Length > 2 ? r[2].Trim() : "",
                        Detail = r.Length > 3 ? r[3].Trim() : "",
                        Remark = r.Length > 4 ? r[4].Trim() : ""
                    });
                    ok++;
                }
                SaveData(); RefreshList();
                MessageBox.Show("导入完成，新增 " + ok + " 条。", "完成");
            }
            catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
        }
    }

    void ExportCsv()
    {
        using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "地址簿_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("姓名,电话,省市区,详细地址,备注");
                foreach (var a in all)
                    sb.AppendLine(string.Join(",", Esc(a.Name), Esc(a.Phone), Esc(a.Region), Esc(a.Detail), Esc(a.Remark)));
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("已导出：" + dlg.FileName, "完成");
            }
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误"); }
        }
    }
}
