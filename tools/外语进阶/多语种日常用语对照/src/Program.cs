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
    const string Tool = "多语种日常用语对照";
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
        ClientSize = new Size(1120, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 240, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 320, 18, 780, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        Controls.Add(Kit.Label("提示：旅行应急用语对照，均按「礼貌体」给出；选中单元格可直接复制该语种句子。", 16, 46, 1080, 22));
        grid = Kit.Grid(16, 74, 1088, 548, "中文", "英语", "日语", "韩语", "法语", "西班牙语", "德语");
        grid.CellDoubleClick += CopyCell;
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
        count.Text = "共 " + n + " 句 / 内置 " + all.Count + " 句";
    }

    void CopyCell(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        object v = grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
        if (v == null) return;
        string text = v.ToString();
        if (text.Length == 0) { Kit.Info("该单元格没有内容。"); return; }
        try { Clipboard.SetText(text); Kit.Info("已复制：" + text); }
        catch (Exception ex) { Kit.Error("复制失败：" + ex.Message); }
    }

    const string Data =
"你好|Hello|こんにちは|안녕하세요|Bonjour|Hola|Guten Tag\n" +
"早上好|Good morning|おはようございます|좋은 아침입니다|Bonjour|Buenos días|Guten Morgen\n" +
"晚上好|Good evening|こんばんは|안녕하세요|Bonsoir|Buenas noches|Guten Abend\n" +
"谢谢|Thank you|ありがとうございます|감사합니다|Merci|Gracias|Danke schön\n" +
"不客气|You're welcome|どういたしまして|천만에요|Je vous en prie|De nada|Bitte schön\n" +
"对不起|Sorry|すみません|죄송합니다|Excusez-moi|Lo siento|Entschuldigung\n" +
"请|Please|お願いします|부탁합니다|S'il vous plaît|Por favor|Bitte\n" +
"再见|Goodbye|さようなら|안녕히 가세요|Au revoir|Adiós|Auf Wiedersehen\n" +
"多少钱|How much?|いくらですか|얼마입니까|Combien ça coûte ?|¿Cuánto cuesta?|Wie viel kostet das?\n" +
"我不懂|I don't understand|わかりません|이해하지 못합니다|Je ne comprends pas|No entiendo|Ich verstehe nicht\n" +
"卫生间在哪|Where is the toilet?|トイレはどこですか|화장실이 어디입니까|Où sont les toilettes ?|¿Dónde está el baño?|Wo ist die Toilette?\n" +
"救命|Help|助けて|도와주세요|Au secours|Socorro|Hilfe\n" +
"我要这个|I'd like this one|これをください|이것을 주세요|Je voudrais ceci|Quiero esto|Ich möchte das hier\n" +
"好吃|Delicious|おいしいです|맛있습니다|C'est délicieux|Está delicioso|Das schmeckt gut";
}
