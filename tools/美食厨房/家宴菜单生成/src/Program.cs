using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// 家宴菜单生成：人数 + 忌口 → 按 荤:素:汤 比例从内置菜池随机生成，可锁定重抽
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

public class Dish
{
    public string Name;
    public char Cat;     // 荤 / 素 / 汤
    public bool Spicy;
    public bool Seafood;
}

public class MainForm : Form
{
    private NumericUpDown numPeople;
    private CheckBox chkNoSpicy, chkNoSea, chkVegFirst;
    private CheckedListBox lstMenu;
    private Label lblHint, lblCount;
    private List<Dish> pool = new List<Dish>();
    private List<Dish> current = new List<Dish>();
    private readonly Random rnd = new Random();

    // 内置菜池：名称,类型(荤/素/汤),辣,海鲜
    private static readonly string[] PoolData =
    {
        "红烧肉,荤,0,0", "糖醋排骨,荤,0,0", "可乐鸡翅,荤,0,0", "红烧狮子头,荤,0,0",
        "清蒸鲈鱼,荤,0,1", "白灼虾,荤,0,1", "红烧带鱼,荤,0,1", "蒜蓉粉丝蒸扇贝,荤,0,1",
        "清蒸大闸蟹,荤,0,1", "酸菜鱼,荤,1,1", "水煮牛肉,荤,1,0", "辣子鸡,荤,1,0",
        "宫保鸡丁,荤,1,0", "麻辣香锅,荤,1,0", "鱼香肉丝,荤,1,0", "回锅肉,荤,1,0",
        "孜然羊肉,荤,1,0", "啤酒鸭,荤,0,0", "土豆炖牛肉,荤,0,0", "白切鸡,荤,0,0",
        "糖醋里脊,荤,0,0", "葱爆羊肉,荤,0,0", "板栗烧鸡,荤,0,0", "虾仁滑蛋,荤,0,1",
        "清炒时蔬,素,0,0", "蒜蓉西兰花,素,0,0", "醋溜土豆丝,素,0,0", "酸辣土豆丝,素,1,0",
        "麻婆豆腐,素,1,0", "干煸四季豆,素,1,0", "手撕包菜,素,1,0", "虎皮青椒,素,1,0",
        "地三鲜,素,0,0", "番茄炒蛋,素,0,0", "凉拌黄瓜,素,0,0", "凉拌木耳,素,0,0",
        "香菇青菜,素,0,0", "白灼菜心,素,0,0", "油焖春笋,素,0,0", "蜜汁南瓜,素,0,0",
        "蒜蓉茄子,素,0,0", "红烧豆腐,素,0,0", "香干芹菜,素,0,0", "韭菜炒蛋,素,0,0",
        "荷塘小炒,素,0,0", "凉拌豆腐丝,素,0,0",
        "番茄蛋花汤,汤,0,0", "紫菜虾皮汤,汤,0,1", "冬瓜排骨汤,汤,0,0", "莲藕排骨汤,汤,0,0",
        "玉米排骨汤,汤,0,0", "菌菇鸡汤,汤,0,0", "海带豆腐汤,汤,0,0", "酸辣汤,汤,1,0",
        "鲫鱼豆腐汤,汤,0,1", "冬瓜丸子汤,汤,0,0", "山药炖鸡汤,汤,0,0", "罗宋汤,汤,0,0"
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "家宴菜单生成";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(700, 620);
        Size = new Size(720, 640);

        foreach (var line in PoolData)
        {
            var f = line.Split(',');
            pool.Add(new Dish
            {
                Name = f[0],
                Cat = f[1][0],
                Spicy = f[2] == "1",
                Seafood = f[3] == "1"
            });
        }

        var l1 = new Label { Text = "用餐人数：", AutoSize = true, Location = new Point(18, 28) };
        numPeople = new NumericUpDown { Location = new Point(90, 24), Width = 60, Minimum = 1, Maximum = 30, Value = 6 };
        chkNoSpicy = new CheckBox { Text = "不吃辣", AutoSize = true, Location = new Point(170, 26) };
        chkNoSea = new CheckBox { Text = "不吃海鲜", AutoSize = true, Location = new Point(255, 26) };
        chkVegFirst = new CheckBox { Text = "素食为主", AutoSize = true, Location = new Point(355, 26) };
        var btnGen = new Button { Text = "生成 / 重抽未锁定", Location = new Point(465, 22), Size = new Size(150, 32) };
        btnGen.Click += (s, e) => Generate();
        var btnCopy = new Button { Text = "复制菜单", Location = new Point(18, 62), Size = new Size(110, 32) };
        btnCopy.Click += (s, e) => Copy();
        lblCount = new Label { Text = "", AutoSize = true, Location = new Point(145, 70), ForeColor = Color.Gray };

        lblHint = new Label { Text = "勾选 = 锁定该菜，重抽时保留；未勾选的菜会重新随机", AutoSize = true, ForeColor = Color.Gray, Location = new Point(270, 70) };

        lstMenu = new CheckedListBox
        {
            CheckOnClick = true,
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Microsoft YaHei UI", 11F),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lstMenu.SetBounds(18, 104, ClientSize.Width - 36, ClientSize.Height - 104 - 16);

        Controls.AddRange(new Control[] { l1, numPeople, chkNoSpicy, chkNoSea, chkVegFirst, btnGen, btnCopy, lblCount, lblHint, lstMenu });
        Generate();
    }

    private bool OK(Dish d)
    {
        if (chkNoSpicy.Checked && d.Spicy) return false;
        if (chkNoSea.Checked && d.Seafood) return false;
        return true;
    }

    private void Generate()
    {
        lblHint.ForeColor = Color.Firebrick;
        int n = (int)numPeople.Value;
        bool vegFirst = chkVegFirst.Checked;
        int h, s, t;
        if (vegFirst)
        {
            t = Math.Max(1, n / 4);
            h = Math.Max(1, n / 6);
            s = Math.Max(1, n - h - t);
        }
        else
        {
            h = Math.Max(1, (int)Math.Round(n * 0.45));
            t = Math.Max(1, (int)Math.Round(n * 0.20));
            s = Math.Max(1, n - h - t);
        }

        // 锁定项（勾选）
        var locked = new List<Dish>();
        foreach (var d in current)
        {
            int idx = current.IndexOf(d);
            if (idx < lstMenu.Items.Count && lstMenu.GetItemChecked(idx)) locked.Add(d);
        }

        var chosen = new List<Dish>();
        int shortage = 0;
        Pick('荤', h, locked, chosen, ref shortage);
        Pick('素', s, locked, chosen, ref shortage);
        Pick('汤', t, locked, chosen, ref shortage);

        current = chosen;
        lstMenu.Items.Clear();
        foreach (var d in chosen)
        {
            string tag = (d.Cat == '荤' ? "【荤】" : d.Cat == '素' ? "【素】" : "【汤】") + d.Name;
            if (d.Spicy) tag += "（辣）";
            if (d.Seafood) tag += "（海鲜）";
            lstMenu.Items.Add(tag, locked.Exists(x => x.Name == d.Name));
        }
        lblCount.Text = "荤 " + h + " / 素 " + s + " / 汤 " + t + "，共 " + chosen.Count + " 道菜";
        if (shortage > 0)
        {
            lblHint.ForeColor = Color.Firebrick;
            lblHint.Text = "菜池受忌口限制，有 " + shortage + " 道菜未能凑齐";
        }
        else
        {
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "勾选 = 锁定该菜，重抽时保留；未勾选的菜会重新随机";
        }
    }

    private void Pick(char cat, int need, List<Dish> locked, List<Dish> chosen, ref int shortage)
    {
        var lockedCat = locked.FindAll(x => x.Cat == cat);
        foreach (var d in lockedCat) chosen.Add(d);
        int rest = need - lockedCat.Count;
        if (rest <= 0) return;

        var used = new HashSet<string>();
        foreach (var d in chosen) used.Add(d.Name);
        var candidates = pool.FindAll(x => x.Cat == cat && OK(x) && !used.Contains(x.Name));
        while (rest > 0 && candidates.Count > 0)
        {
            int i = rnd.Next(candidates.Count);
            chosen.Add(candidates[i]);
            used.Add(candidates[i].Name);
            candidates.RemoveAt(i);
            rest--;
        }
        shortage += rest;
    }

    private void Copy()
    {
        if (current.Count == 0) { lblHint.Text = "菜单为空"; return; }
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("── 家宴菜单（" + (int)numPeople.Value + " 人，共 " + current.Count + " 道菜）──");
        foreach (char cat in new[] { '荤', '素', '汤' })
        {
            sb.Append((cat == '荤' ? "荤菜：" : cat == '素' ? "素菜：" : "汤品："));
            var names = current.FindAll(x => x.Cat == cat).ConvertAll(x => x.Name);
            sb.AppendLine(string.Join("、", names.ToArray()));
        }
        try
        {
            Clipboard.SetText(sb.ToString());
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "菜单已复制";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
    }
}
