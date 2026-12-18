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
    const string Tool = "西班牙语基础词汇";
    readonly List<string[]> all = new List<string[]>();
    TextBox q;
    ComboBox kind;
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
        q = Kit.TextBox("", 66, 15, 200, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        Controls.Add(Kit.Label("词性", 282, 18, 44, 23));
        kind = Kit.ComboBox(new string[] { "全部", "名词", "动词", "形容词", "日常用语" }, 326, 15, 130);
        kind.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(kind);
        count = Kit.Label("", 470, 18, 390, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        Controls.Add(Kit.Label("提示：名词可直接加 el / la 记词性；动词以不定式（-ar / -er / -ir）形式给出。", 16, 46, 848, 22));
        grid = Kit.Grid(16, 74, 848, 530, "西班牙语", "中文", "词性");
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
        string kd = kind.SelectedItem == null ? "全部" : kind.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (kd != "全部" && Kit.Get(r, 2) != kd) continue;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 条常用词";
    }

    const string Data =
"hola|你好|日常用语\n" +
"buenos días|早上好|日常用语\n" +
"buenas noches|晚安|日常用语\n" +
"gracias|谢谢|日常用语\n" +
"de nada|不客气|日常用语\n" +
"adiós|再见|日常用语\n" +
"sí|是|日常用语\n" +
"no|不|日常用语\n" +
"por favor|请|日常用语\n" +
"perdón|抱歉|日常用语\n" +
"¿cuánto cuesta?|多少钱|日常用语\n" +
"no entiendo|我不懂|日常用语\n" +
"el agua|水|名词\n" +
"el pan|面包|名词\n" +
"la casa|房子|名词\n" +
"el coche|汽车|名词\n" +
"el tren|火车|名词\n" +
"el trabajo|工作|名词\n" +
"la familia|家庭|名词\n" +
"el amigo|朋友|名词\n" +
"el libro|书|名词\n" +
"el tiempo|时间 / 天气|名词\n" +
"el dinero|钱|名词\n" +
"la ciudad|城市|名词\n" +
"el médico|医生|名词\n" +
"la estación|车站|名词\n" +
"el baño|卫生间|名词\n" +
"comer|吃|动词\n" +
"beber|喝|动词\n" +
"ir|去|动词\n" +
"venir|来|动词\n" +
"hablar|说|动词\n" +
"trabajar|工作|动词\n" +
"comprar|买|动词\n" +
"querer|想要|动词\n" +
"grande|大的|形容词\n" +
"pequeño|小的|形容词\n" +
"bueno|好的|形容词\n" +
"bonito|漂亮的|形容词\n" +
"rápido|快的|形容词";
}
