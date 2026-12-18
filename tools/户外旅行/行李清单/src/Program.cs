using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

// 行李清单：分类模板 + 自定义增删 + 勾选持久化（多套存档）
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
    private TreeView tv;
    private TextBox txtName, txtItem;
    private ComboBox cboCat, cboSaves;
    private Label lblHint;

    private static readonly string[][] Defaults =
    {
        new[] { "证件", "身份证", "护照/通行证", "现金/银行卡", "驾照", "学生证/优惠证件", "证件照片" },
        new[] { "衣物", "换洗衣物", "外套/风衣", "泳衣泳镜", "睡衣", "舒适运动鞋", "帽子", "太阳镜", "雨伞" },
        new[] { "电子", "手机及充电器", "充电宝", "耳机", "相机及存储卡", "插排/转换插头", "智能手表" },
        new[] { "洗漱", "牙刷牙膏", "毛巾浴巾", "洗面奶", "洗发水沐浴露", "防晒霜", "护肤品小样", "梳子" },
        new[] { "药品", "感冒药", "肠胃药", "创可贴", "晕车药", "防蚊液", "体温计" },
        new[] { "其他", "水杯", "纸巾/湿巾", "塑料袋", "零食", "书籍/娱乐", "颈枕", "行李锁" }
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "行李清单";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(880, 640);
        Size = new Size(920, 660);

        tv = new TreeView
        {
            CheckBoxes = true,
            BorderStyle = BorderStyle.FixedSingle,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        tv.SetBounds(12, 12, 430, ClientSize.Height - 12 - 16);
        tv.BeforeCheck += (s, e) => { if (e.Node.Level == 0) e.Cancel = true; }; // 分类节点不参与勾选

        // 右侧操作区
        int rx = 460, rw = ClientSize.Width - rx - 16;

        var lblName = new Label { Text = "清单名：", AutoSize = true, Location = new Point(rx, 18) };
        txtName = new TextBox { Location = new Point(rx + 62, 14), Width = 120, Text = "默认清单" };
        var btnSave = new Button { Text = "保存存档", Location = new Point(rx + 190, 12), Width = 90 };
        btnSave.Click += (s, e) => SaveArchive();

        var lblSaves = new Label { Text = "已有存档：", AutoSize = true, Location = new Point(rx, 52) };
        cboSaves = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(rx + 62, 48), Width = 120 };
        var btnLoad = new Button { Text = "载入", Location = new Point(rx + 190, 46), Width = 50 };
        btnLoad.Click += (s, e) => LoadArchive();
        var btnDelArc = new Button { Text = "删除存档", Location = new Point(rx + 245, 46), Width = 80 };
        btnDelArc.Click += (s, e) => DeleteArchive();

        var lblCat = new Label { Text = "添加分类：", AutoSize = true, Location = new Point(rx, 88) };
        cboCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(rx + 62, 84), Width = 120 };
        var lblItem = new Label { Text = "物品名称：", AutoSize = true, Location = new Point(rx, 120) };
        txtItem = new TextBox { Location = new Point(rx + 62, 116), Width = 178 };
        var btnAdd = new Button { Text = "添加物品", Location = new Point(rx + 190, 114), Width = 90 };
        btnAdd.Click += (s, e) => AddItem();
        var btnDelItem = new Button { Text = "删除选中物品", Location = new Point(rx + 285, 114), Width = 110 };
        btnDelItem.Click += (s, e) => DeleteItem();
        AcceptButton = btnAdd;

        var btnCopy = new Button { Text = "复制清单文本", Location = new Point(rx, 150), Width = 130 };
        btnCopy.Click += (s, e) => CopyList();
        var btnReset = new Button { Text = "重置为模板", Location = new Point(rx + 140, 150), Width = 100 };
        btnReset.Click += (s, e) => ResetList();

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(rx, 186), Size = new Size(rw, 40) };

        var lblTip = new Label
        {
            Text = "提示：勾选状态会随存档一起保存；\r\n复制文本会按分类输出 ☑/☐ 清单。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(rx, 232)
        };

        Controls.AddRange(new Control[] { tv, lblName, txtName, btnSave, lblSaves, cboSaves, btnLoad, btnDelArc, lblCat, cboCat, lblItem, txtItem, btnAdd, btnDelItem, btnCopy, btnReset, lblHint, lblTip });

        foreach (var cat in Defaults) cboCat.Items.Add(cat[0]);
        if (cboCat.Items.Count > 0) cboCat.SelectedIndex = 0;
        RefreshSaves(false);
        // 优先载入「默认清单」存档，否则用模板
        if (File.Exists(ArchivePath("默认清单"))) LoadArchiveFile("默认清单");
        else BuildDefaults();
        txtName.Text = "默认清单";
    }

    private static string DataDir()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "行李清单");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    private string ArchivePath(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return Path.Combine(DataDir(), name + ".csv");
    }

    private static string Esc(string s)
    {
        if (s == null) s = "";
        if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    private static List<string> ParseLine(string line)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool inQ = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQ)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQ = false;
                }
                else sb.Append(c);
            }
            else
            {
                if (c == '"') inQ = true;
                else if (c == ',') { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
        }
        res.Add(sb.ToString());
        return res;
    }

    private void BuildDefaults()
    {
        tv.Nodes.Clear();
        foreach (var cat in Defaults)
        {
            var root = new TreeNode(cat[0]);
            for (int i = 1; i < cat.Length; i++) root.Nodes.Add(new TreeNode(cat[i]));
            tv.Nodes.Add(root);
        }
        tv.ExpandAll();
    }

    private void RefreshSaves(bool keepUi)
    {
        cboSaves.Items.Clear();
        if (Directory.Exists(DataDir()))
            foreach (var f in Directory.GetFiles(DataDir(), "*.csv"))
                cboSaves.Items.Add(Path.GetFileNameWithoutExtension(f));
        if (!keepUi && cboSaves.Items.Count > 0) cboSaves.SelectedIndex = 0;
    }

    private void AddItem()
    {
        lblHint.ForeColor = Color.Firebrick;
        string name = txtItem.Text.Trim();
        if (name.Length == 0) { lblHint.Text = "请输入物品名称"; return; }
        string cat = cboCat.Text;
        TreeNode root = null;
        foreach (TreeNode n in tv.Nodes) if (n.Text == cat) root = n;
        if (root == null) { root = new TreeNode(cat); tv.Nodes.Add(root); cboCat.Items.Add(cat); }
        foreach (TreeNode n in root.Nodes)
            if (n.Text == name) { lblHint.Text = "该分类下已存在同名物品"; return; }
        root.Nodes.Add(new TreeNode(name));
        root.Expand();
        txtItem.Text = "";
        txtItem.Focus();
        lblHint.Text = "";
    }

    private void DeleteItem()
    {
        lblHint.ForeColor = Color.Firebrick;
        var node = tv.SelectedNode;
        if (node == null || node.Level != 1)
        {
            lblHint.Text = "请先在左侧选中一个具体物品再删除";
            return;
        }
        if (MessageBox.Show("确定删除物品「" + node.Text + "」？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            node.Remove();
            lblHint.Text = "";
        }
    }

    private void ResetList()
    {
        if (MessageBox.Show("确定重置为默认模板？当前勾选与自定义物品将丢失。", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            BuildDefaults();
            lblHint.Text = "";
        }
    }

    private void SaveArchive()
    {
        lblHint.ForeColor = Color.Firebrick;
        string name = txtName.Text.Trim();
        if (name.Length == 0) { lblHint.Text = "请填写清单名"; return; }
        lblHint.Text = "";
        var sb = new StringBuilder();
        foreach (TreeNode root in tv.Nodes)
            foreach (TreeNode item in root.Nodes)
                sb.AppendLine(Esc(root.Text) + "," + Esc(item.Text) + "," + (item.Checked ? "1" : "0"));
        try
        {
            File.WriteAllText(ArchivePath(name), sb.ToString(), new UTF8Encoding(false));
            RefreshSaves(true);
            int idx = cboSaves.Items.IndexOf(name);
            if (idx >= 0) cboSaves.SelectedIndex = idx;
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "已保存存档：" + name;
        }
        catch (Exception ex)
        {
            MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadArchive()
    {
        if (cboSaves.SelectedItem == null)
        {
            lblHint.Text = "没有可选存档";
            return;
        }
        string name = cboSaves.SelectedItem.ToString();
        if (MessageBox.Show("载入存档「" + name + "」会覆盖当前清单，确定？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            LoadArchiveFile(name);
    }

    private void LoadArchiveFile(string name)
    {
        try
        {
            tv.Nodes.Clear();
            foreach (var line in File.ReadAllLines(ArchivePath(name)))
            {
                if (line.Trim().Length == 0) continue;
                var f = ParseLine(line);
                if (f.Count < 2) continue;
                TreeNode root = null;
                foreach (TreeNode n in tv.Nodes) if (n.Text == f[0]) root = n;
                if (root == null) { root = new TreeNode(f[0]); tv.Nodes.Add(root); }
                var item = new TreeNode(f[1]);
                if (f.Count > 2 && f[2] == "1") item.Checked = true;
                root.Nodes.Add(item);
            }
            tv.ExpandAll();
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "已载入存档：" + name;
        }
        catch (Exception ex)
        {
            MessageBox.Show("载入失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteArchive()
    {
        if (cboSaves.SelectedItem == null) { lblHint.Text = "没有可删除的存档"; return; }
        string name = cboSaves.SelectedItem.ToString();
        if (MessageBox.Show("确定删除存档「" + name + "」？", "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            try
            {
                File.Delete(ArchivePath(name));
                RefreshSaves(false);
                lblHint.ForeColor = Color.Gray;
                lblHint.Text = "已删除存档：" + name;
            }
            catch (Exception ex)
            {
                MessageBox.Show("删除失败：" + ex.Message, "提示");
            }
        }
    }

    private void CopyList()
    {
        var sb = new StringBuilder();
        int total = 0, done = 0;
        foreach (TreeNode root in tv.Nodes)
        {
            sb.AppendLine("【" + root.Text + "】");
            foreach (TreeNode item in root.Nodes)
            {
                total++;
                if (item.Checked) done++;
                sb.AppendLine((item.Checked ? "☑ " : "☐ ") + item.Text);
            }
            sb.AppendLine();
        }
        if (total == 0) { lblHint.Text = "清单为空"; return; }
        sb.Insert(0, "行李清单（" + done + "/" + total + "）" + Environment.NewLine + Environment.NewLine);
        try
        {
            Clipboard.SetText(sb.ToString());
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "已复制清单文本（" + done + "/" + total + " 已打包）";
        }
        catch (Exception ex)
        {
            MessageBox.Show("复制失败：" + ex.Message, "提示");
        }
    }
}
