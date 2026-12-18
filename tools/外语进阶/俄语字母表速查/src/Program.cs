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
    const string Tool = "俄语字母表速查";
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
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 580, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        Controls.Add(Kit.Label("提示：近似读音用汉语拼音式提示，仅帮助入门；复辅音与软硬音需跟读音频校正。", 16, 46, 848, 22));
        grid = Kit.Grid(16, 74, 848, 530, "大写", "小写", "字母名", "近似读音", "说明");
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
        count.Text = "共 " + n + " 条 / 俄语字母表共 33 个";
    }

    const string Data =
"А|а|a|a|元音\n" +
"Б|б|бэ|b|浊辅音\n" +
"В|в|вэ|v|浊辅音\n" +
"Г|г|гэ|g|浊辅音\n" +
"Д|д|дэ|d|浊辅音\n" +
"Е|е|е|ye|元音（软）\n" +
"Ё|ё|ё|yo|元音，永远重读\n" +
"Ж|ж|жэ|zh（如“日”）|浊辅音，无对应汉语声母\n" +
"З|з|зэ|z|浊辅音\n" +
"И|и|и|i|元音\n" +
"Й|й|и краткое|y|半元音，不单独成音节\n" +
"К|к|ка|k|清辅音\n" +
"Л|л|l|硬 l|浊辅音\n" +
"М|м|эм|m|浊辅音\n" +
"Н|н|эн|n|浊辅音\n" +
"О|о|о|o|非重读时弱化为 a\n" +
"П|п|пэ|p|清辅音\n" +
"Р|р|эр|r（颤音）|舌尖颤音\n" +
"С|с|эс|s|清辅音\n" +
"Т|т|тэ|t|清辅音\n" +
"У|у|у|u|元音\n" +
"Ф|ф|эф|f|清辅音\n" +
"Х|х|ха|kh（如“喝”）|清辅音\n" +
"Ц|ц|цэ|ts|清辅音\n" +
"Ч|ч|че|ch|清辅音，永远软\n" +
"Ш|ш|ша|sh|硬音，永远硬\n" +
"Щ|щ|ща|shch|软音，永远软\n" +
"Ъ|ъ|твёрдый знак|—|硬音符号，本身不发音\n" +
"Ы|ы|ы|y（如“衣”后缩）|元音，舌位靠后\n" +
"Ь|ь|мягкий знак|—|软音符号，使前一辅音软化\n" +
"Э|э|э|e|元音\n" +
"Ю|ю|ю|yu|元音（软）\n" +
"Я|я|я|ya|元音（软）\n" +
"说明|—|重音符号|—|重音影响元音弱化，词典中一般标注 ´";
}
