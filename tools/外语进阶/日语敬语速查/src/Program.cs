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
    const string Tool = "日语敬语速查";
    readonly List<string[]> all = new List<string[]>();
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
        ClientSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 580, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        Controls.Add(Kit.Label("提示：尊敬语抬高对方动作，谦让语压低自己动作，郑重语（です/ます/ございます）使语气礼貌。", 16, 46, 868, 22));
        grid = Kit.Grid(16, 74, 868, 460, "普通形", "尊敬语（对方）", "谦让语（自己）", "说明");
        Controls.Add(grid);
        Label memorial = Kit.Label("常见后缀：お + 和语词 / ご + 汉语词，如 お名前、ご連絡。此处为常用动词特殊敬语，其余多可用「お/ご + ます形 + になる」构成尊敬语。", 16, 545, 868, 50);
        memorial.ForeColor = Color.DimGray;
        Controls.Add(memorial);
        LoadData();
    }

    void LoadData()
    {
        foreach (string line in Data.Split('\n'))
        {
            string t = line.Trim();
            if (t.Length == 0) continue;
            all.Add(t.Split('|'));
        }
        Filter();
    }

    void Filter()
    {
        grid.Rows.Clear();
        string key = q.Text.Trim();
        int n = 0;
        foreach (string[] r in all)
        {
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 个常用敬语动词";
    }

    const string Data =
"行く（去）|いらっしゃる|参る / 伺う|拜访、前往场合最常用\n" +
"来る（来）|いらっしゃる / お越しになる|参る|对方来 vs 自己去\n" +
"いる（在）|いらっしゃる|おる|打电话自谦用「おります」\n" +
"食べる（吃）|召し上がる|いただく|受授关系敏感\n" +
"飲む（喝）|召し上がる|いただく|同上\n" +
"見る（看）|ご覧になる|拝見する|看资料、看样品\n" +
"言う（说）|おっしゃる|申す / 申し上げる|敬语中最易出错的动词之一\n" +
"する（做）|なさる|いたす|「ご + 名词 + いたす」也常见\n" +
"知っている（知道）|ご存じです|存じております|否定形：ご存じありません\n" +
"会う（见面）|お会いになる|お目にかかる|商务信函高频\n" +
"聞く（听/问）|お聞きになる|伺う / 拝聴する|问询用「伺う」\n" +
"あげる（给）|くださる|差し上げる|对方给我用「くださる」\n" +
"もらう（收到）|お受け取りになる|いただく / 頂戴する|「頂戴いたします」更谦\n" +
"思う（认为）|お思いになる|存じます|邮件结尾常用「～と存じます」\n" +
"です（是）|でいらっしゃる|でございます|郑重语基础\n" +
"死ぬ（去世）|お亡くなりになる|—|避免直说「死ぬ」\n" +
"借りる（借入）|お借りになる|拝借する|商务场景常用\n" +
"貸す（借出）|お貸しになる|お貸しする|自谦形式较简单\n" +
"待つ（等）|お待ちになる|お待ちする / お待ちしております|接客必备\n" +
"分かる（明白）|ご理解いただく|承知する / かしこまりました|「かしこまりました」为服务用语";
}
