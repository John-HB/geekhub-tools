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
    const string Tool = "德语名词性与格速查";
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
        ClientSize = new Size(900, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 580, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        grid = Kit.Grid(16, 48, 540, 500, "名词", "冠词", "复数", "中文");
        Controls.Add(grid);
        Controls.Add(Kit.Label("定冠词变格（der/die/das）", 576, 48, 308, 24));
        TextBox rules = Kit.TextBox(Rules, 576, 76, 308, true);
        rules.Height = 472;
        rules.ReadOnly = true;
        rules.ScrollBars = ScrollBars.Vertical;
        Controls.Add(rules);
        Label tip = Kit.Label("提示：德语名词首字母必须大写；词性记忆建议「冠词 + 名词」一起背。据此表可判断名词词尾的常见性别倾向。", 16, 560, 848, 40);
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
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 个常用名词";
    }

    const string Rules =
"一、四格变化（以阳性 der 为例）\n" +
"  Nominativ 主格  der Mann\n" +
"  Akkusativ 宾格  den Mann\n" +
"  Dativ 与格      dem Mann\n" +
"  Genitiv 属格    des Mannes\n\n" +
"二、阴性与中性\n" +
"  die Frau：N die / A die / D der / G der\n" +
"  das Kind：N das / A das / D dem / G des\n\n" +
"三、复数定冠词一律 die\n" +
"  N die / A die / D den (+n) / G der\n\n" +
"四、ein/kein 类（无冠词变化）\n" +
"  阳性：ein / einen / einem / eines\n" +
"  中性：ein / ein / einem / eines\n" +
"  阴性：eine / eine / einer / einer\n\n" +
"五、词尾性别倾向（非绝对）\n" +
"  阳性：-er, -en, -el, -ling, -ismus\n" +
"  阴性：-ung, -heit, -keit, -schaft, -tion, -tät\n" +
"  中性：-chen, -lein, -ment, -um, -nis\n\n" +
"六、常见例外\n" +
"  das Mädchen（-chen 中性）、die Wohnung（-ung 阴性）\n" +
"  der Lehrer（-er 阳性，但 die Mutter 例外）";

    const string Data =
"Mann|der|Männer|男人\n" +
"Frau|die|Frauen|女人\n" +
"Kind|das|Kinder|孩子\n" +
"Tag|der|Tage|天 / 白天\n" +
"Nacht|die|Nächte|夜晚\n" +
"Haus|das|Häuser|房子\n" +
"Stadt|die|Städte|城市\n" +
"Baum|der|Bäume|树\n" +
"Wasser|das|—|水\n" +
"Tisch|der|Tische|桌子\n" +
"Tür|die|Türen|门\n" +
"Buch|das|Bücher|书\n" +
"Freund|der|Freunde|朋友\n" +
"Schule|die|Schulen|学校\n" +
"Auto|das|Autos|汽车\n" +
"Zug|der|Züge|火车\n" +
"Zeit|die|Zeiten|时间\n" +
"Geld|das|—|钱\n" +
"Kopf|der|Köpfe|头\n" +
"Hand|die|Hände|手\n" +
"Jahr|das|Jahre|年\n" +
"Monat|der|Monate|月\n" +
"Woche|die|Wochen|周\n" +
"Brot|das|Brote|面包\n" +
"Apfel|der|Äpfel|苹果\n" +
"Wohnung|die|Wohnungen|住宅\n" +
"Mädchen|das|Mädchen|女孩\n" +
"Lehrer|der|Lehrer|教师\n" +
"Arbeit|die|Arbeiten|工作\n" +
"Land|das|Länder|国家";
}
