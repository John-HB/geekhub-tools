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
    const string Tool = "法语基础词汇与变位";
    readonly List<string[]> words = new List<string[]>();
    TextBox q;
    DataGridView grid;
    Label count;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(900, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 580, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        grid = Kit.Grid(16, 48, 560, 420, "法语", "中文", "词性/阴阳性");
        Controls.Add(grid);
        Controls.Add(Kit.Label("动词变位表（常用三组）", 596, 48, 288, 24));
        TextBox conj = Kit.TextBox(Conj, 596, 76, 288, true);
        conj.Height = 392;
        conj.ReadOnly = true;
        conj.ScrollBars = ScrollBars.Vertical;
        Controls.Add(conj);
        Label tip = Kit.Label("提示：名词标注 le（阳性）/ la（阴性）；动词变位以直陈式现在时为例，仅供入门参考。", 16, 484, 848, 40);
        tip.ForeColor = Color.DimGray;
        Controls.Add(tip);
        LoadData();
    }

    void LoadData()
    {
        foreach (string line in Data.Split('\n'))
        {
            string t = line.Trim();
            if (t.Length == 0) continue;
            words.Add(t.Split('|'));
        }
        Filter();
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int n = 0;
        foreach (string[] r in words)
        {
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条 / 内置 " + words.Count + " 条常用词";
    }

    const string Conj =
"être（是）\n" +
"  je suis / tu es / il est\n" +
"  nous sommes / vous êtes / ils sont\n\n" +
"avoir（有）\n" +
"  j'ai / tu as / il a\n" +
"  nous avons / vous avez / ils ont\n\n" +
"aller（去）\n" +
"  je vais / tu vas / il va\n" +
"  nous allons / vous allez / ils vont\n\n" +
"parler（说，第一组 -er）\n" +
"  je parle / tu parles / il parle\n" +
"  nous parlons / vous parlez / ils parlent\n\n" +
"finir（完成，第二组 -ir）\n" +
"  je finis / tu finis / il finit\n" +
"  nous finissons / vous finissez / ils finissent\n\n" +
"prendre（拿，第三组不规则）\n" +
"  je prends / tu prends / il prend\n" +
"  nous prenons / vous prenez / ils prennent\n\n" +
"说明：第一组 -er 占法语动词约九成，规则最稳定；第二组以 -ir 且复数带 -iss-；其余归第三组，需逐词记。";

    const string Data =
"bonjour|你好 / 早上好|感叹\n" +
"bonsoir|晚上好|感叹\n" +
"merci|谢谢|感叹\n" +
"au revoir|再见|感叹\n" +
"oui|是|副词\n" +
"non|不|副词\n" +
"s'il vous plaît|请（敬语）|短语\n" +
"pardon|抱歉|感叹\n" +
"l'eau (f)|水|名词\n" +
"le pain|面包|名词\n" +
"le fromage|奶酪|名词\n" +
"le café|咖啡|名词\n" +
"la maison|房子|名词\n" +
"la voiture|汽车|名词\n" +
"le train|火车|名词\n" +
"le travail|工作|名词\n" +
"l'école (f)|学校|名词\n" +
"la famille|家庭|名词\n" +
"l'ami (m)|朋友|名词\n" +
"le livre|书|名词\n" +
"le temps|时间 / 天气|名词\n" +
"l'argent (m)|钱|名词\n" +
"la ville|城市|名词\n" +
"le médecin|医生|名词\n" +
"la gare|火车站|名词\n" +
"manger|吃|动词\n" +
"boire|喝|动词\n" +
"aller|去|动词\n" +
"venir|来|动词\n" +
"parler|说|动词\n" +
"travailler|工作|动词\n" +
"acheter|买|动词\n" +
"aimer|喜欢|动词\n" +
"grand|大的 / 高的|形容词\n" +
"petit|小的|形容词\n" +
"bon|好的|形容词\n" +
"beau|漂亮的|形容词";
}
