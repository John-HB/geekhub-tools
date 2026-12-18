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
    const string Tool = "韩语基础词库";
    readonly List<string[]> all = new List<string[]>();
    TextBox q;
    ComboBox topic;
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
        Controls.Add(Kit.Label("主题", 282, 18, 44, 23));
        topic = Kit.ComboBox(new string[] { "全部", "日常用语", "饮食", "家庭", "出行", "数字与时间", "动作" }, 326, 15, 140);
        topic.SelectedIndexChanged += (s, e) => Filter();
        Controls.Add(topic);
        count = Kit.Label("", 480, 18, 380, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        grid = Kit.Grid(16, 50, 848, 554, "韩语", "中文", "词性", "主题");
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
        string tp = topic.SelectedItem == null ? "全部" : topic.SelectedItem.ToString();
        int n = 0;
        foreach (string[] r in all)
        {
            if (tp != "全部" && Kit.Get(r, 3) != tp) continue;
            if (key.Length > 0 && string.Join(" ", r).IndexOf(key, StringComparison.OrdinalIgnoreCase) < 0) continue;
            Kit.GridRow(grid, r);
            n++;
        }
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 条（常用子集，可作入门词汇表）";
    }

    const string Data =
"안녕하세요|你好|感叹|日常用语\n" +
"감사합니다|谢谢|感叹|日常用语\n" +
"죄송합니다|对不起|感叹|日常用语\n" +
"안녕히 가세요|再见（对离开者）|感叹|日常用语\n" +
"네|是|副词|日常用语\n" +
"아니요|不是|副词|日常用语\n" +
"괜찮아요|没关系|短语|日常用语\n" +
"실례합니다|打扰一下|短语|日常用语\n" +
"밥|饭|名词|饮食\n" +
"물|水|名词|饮食\n" +
"김치|泡菜|名词|饮食\n" +
"고기|肉|名词|饮食\n" +
"국|汤|名词|饮食\n" +
"커피|咖啡|名词|饮食\n" +
"맛있다|好吃|形容词|饮食\n" +
"가족|家人|名词|家庭\n" +
"어머니|母亲|名词|家庭\n" +
"아버지|父亲|名词|家庭\n" +
"친구|朋友|名词|家庭\n" +
"아이|孩子|名词|家庭\n" +
"집|家|名词|家庭\n" +
"학교|学校|名词|出行\n" +
"회사|公司|名词|出行\n" +
"지하철|地铁|名词|出行\n" +
"버스|公交车|名词|出行\n" +
"공항|机场|名词|出行\n" +
"화장실|卫生间|名词|出行\n" +
"얼마예요|多少钱|短语|出行\n" +
"하나|一|数词|数字与时间\n" +
"둘|二|数词|数字与时间\n" +
"셋|三|数词|数字与时间\n" +
"열|十|数词|数字与时间\n" +
"오늘|今天|名词|数字与时间\n" +
"내일|明天|名词|数字与时间\n" +
"아침|早上|名词|数字与时间\n" +
"먹다|吃|动词|动作\n" +
"마시다|喝|动词|动作\n" +
"가다|去|动词|动作\n" +
"오다|来|动词|动作\n" +
"보다|看|动词|动作\n" +
"듣다|听|动词|动作\n" +
"공부하다|学习|动词|动作\n" +
"일하다|工作|动词|动作\n" +
"사다|买|动词|动作\n" +
"자다|睡|动词|动作";
}
