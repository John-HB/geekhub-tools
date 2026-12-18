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
    const string Tool = "日语常用汉字读音";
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
        ClientSize = new Size(880, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 240, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 320, 18, 540, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        Controls.Add(Kit.Label("提示：可输入汉字、假名或中文释义检索；音读多为汉语借音，训读为日本固有读音。", 16, 48, 848, 22));
        grid = Kit.Grid(16, 76, 848, 528, "汉字", "音读", "训读", "例词");
        Controls.Add(grid);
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
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 个常用字";
    }

    const string Data =
"日|ニチ、ジツ|ひ、か|日本（にほん）一日（いちにち）\n" +
"月|ゲツ、ガツ|つき|月曜（げつよう）一月（いちがつ）\n" +
"火|カ|ひ|火曜（かよう）花火（はなび）\n" +
"水|スイ|みず|水曜（すいよう）水着（みずぎ）\n" +
"木|モク、ボク|き|木曜（もくよう）木村（きむら）\n" +
"金|キン、コン|かね|お金（おかね）金曜（きんよう）\n" +
"土|ド、ト|つち|土曜（どよう）土台（どだい）\n" +
"人|ジン、ニン|ひと|日本人（にほんじん）一人（ひとり）\n" +
"山|サン|やま|富士山（ふじさん）山道（やまみち）\n" +
"川|セン|かわ|川岸（かわぎし）河川（かせん）\n" +
"田|デン|た|田んぼ（たんぼ）水田（すいでん）\n" +
"中|チュウ|なか|中国（ちゅうごく）体中（からだじゅう）\n" +
"大|ダイ、タイ|おお|大学（だいがく）大雨（おおあめ）\n" +
"小|ショウ|ちい、こ|小学校（しょうがっこう）小さい（ちいさい）\n" +
"上|ジョウ|うえ、あ|上手（じょうず）上着（うわぎ）\n" +
"下|カ、ゲ|した、さ|下車（げしゃ）下さい（ください）\n" +
"学|ガク|まな|学生（がくせい）学ぶ（まなぶ）\n" +
"生|セイ、ショウ|い、う|先生（せんせい）生まれる（うまれる）\n" +
"出|シュツ|で、だ|出発（しゅっぱつ）出口（でぐち）\n" +
"入|ニュウ|はい、い|入学（にゅうがく）入口（いりぐち）\n" +
"気|キ、ケ|—|元気（げんき）天気（てんき）\n" +
"本|ホン|もと|日本（にほん）本屋（ほんや）\n" +
"車|シャ|くるま|自動車（じどうしゃ）車いす（くるまいす）\n" +
"電|デン|—|電車（でんしゃ）電気（でんき）\n" +
"話|ワ|はな|電話（でんわ）話す（はなす）\n" +
"見|ケン|み|見学（けんがく）見る（みる）\n" +
"食|ショク|た、く|食堂（しょくどう）食べる（たべる）\n" +
"飲|イン|の|飲料（いんりょう）飲む（のむ）\n" +
"行|コウ、ギョウ|い、ゆ|旅行（りょこう）行く（いく）\n" +
"来|ライ|く、き|来月（らいげつ）来る（くる）";
}
