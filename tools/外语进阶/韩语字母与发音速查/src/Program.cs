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
    const string Tool = "韩语字母与发音速查";
    readonly List<string[]> all = new List<string[]>();
    TextBox q;
    DataGridView grid;
    Label count, note;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = Tool;
        Font = Kit.UiFont;
        ClientSize = new Size(880, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(Kit.Label("搜索", 16, 18, 50, 23));
        q = Kit.TextBox("", 66, 15, 220, false);
        q.TextChanged += (s, e) => Filter();
        Controls.Add(q);
        count = Kit.Label("", 300, 18, 560, 23);
        count.ForeColor = Color.DimGray;
        Controls.Add(count);
        grid = Kit.Grid(16, 50, 500, 470, "字母", "类别", "罗马音", "例词");
        Controls.Add(grid);
        note = Kit.Label("音变要点", 534, 50, 330, 24);
        note.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        Controls.Add(note);
        TextBox rule = Kit.TextBox(Rules, 534, 80, 330, true);
        rule.Height = 440;
        rule.ReadOnly = true;
        rule.ScrollBars = ScrollBars.Vertical;
        Controls.Add(rule);
        Label tip = Kit.Label("提示：韩语字母本身不表意，音节由「初声辅音 + 元音 + 收音」拼合；表中例词用于感受发音位置。", 16, 530, 848, 40);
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
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 条（基本辅音、元音与常用收音子集）";
    }

    const string Rules =
"1. 连音（연음）：收音后接元音开头的助词或词尾时，收音移到下一音节发音。\n" +
"   例：밥이 → [바비]、한국어 → [한구거]\n\n" +
"2. 紧音化（경음화）：收音 ㄱ/ㄷ/ㅂ 后接 ㄱ/ㄷ/ㅂ/ㅅ/ㅈ 时，后字读紧音。\n" +
"   例：학교 → [학꾜]、잡다 → [잡따]\n\n" +
"3. 鼻音化（비음화）：收音 ㄱ/ㄷ/ㅂ 后接 ㄴ/ㅁ 时，分别读 ㅇ/ㄴ/ㅁ。\n" +
"   例：국물 → [궁물]、받는 → [반는]\n\n" +
"4. 流音化（유음화）：ㄴ 与 ㄹ 相邻时，ㄴ 读作 ㄹ。\n" +
"   例：연락 → [열락]、신라 → [실라]\n\n" +
"5. 送气化（격음화）：收音 ㄱ/ㄷ/ㅂ/ㅈ 后接 ㅎ 时合并为送气音。\n" +
"   例：축하 → [추카]、좋다 → [조타]\n\n" +
"说明：以上为最常见五类音变，实际发音还受语速与方言影响，学习时以听力材料为准。";

    const string Data =
"ㄱ|基本辅音|g/k|가（走）고기（肉）\n" +
"ㄴ|基本辅音|n|나（我）눈（眼睛）\n" +
"ㄷ|基本辅音|d/t|다（全部）도（道）\n" +
"ㄹ|基本辅音|r/l|라면（方便面）물（水）\n" +
"ㅁ|基本辅音|m|머리（头）밤（夜）\n" +
"ㅂ|基本辅音|b/p|바다（海）밥（饭）\n" +
"ㅅ|基本辅音|s|사람（人）손（手）\n" +
"ㅇ|基本辅音|不发音/ng|아이（孩子）강（江）\n" +
"ㅈ|基本辅音|j|집（家）자다（睡）\n" +
"ㅊ|送气辅音|ch|차（茶）친구（朋友）\n" +
"ㅋ|送气辅音|k|커피（咖啡）코（鼻子）\n" +
"ㅌ|送气辅音|t|토마토（西红柿）터（地基）\n" +
"ㅍ|送气辅音|p|피（血）팔（胳膊）\n" +
"ㅎ|送气辅音|h|하늘（天空）해（太阳）\n" +
"ㄲ|紧音|kk|까치（喜鹊）꽃（花）\n" +
"ㄸ|紧音|tt|딸（女儿）땅（地）\n" +
"ㅃ|紧音|pp|빵（面包）뼈（骨）\n" +
"ㅆ|紧音|ss|쌀（米）씨（种子）\n" +
"ㅉ|紧音|jj|짜다（咸）쪽（边）\n" +
"ㅏ|单元音|a|아버지（父亲）\n" +
"ㅑ|单元音|ya|야구（棒球）\n" +
"ㅓ|单元音|eo|어머니（母亲）\n" +
"ㅕ|单元音|yeo|여자（女子）\n" +
"ㅗ|单元音|o|오이（黄瓜）\n" +
"ㅛ|单元音|yo|요리（料理）\n" +
"ㅜ|单元音|u|우유（牛奶）\n" +
"ㅠ|单元音|yu|유리（玻璃）\n" +
"ㅡ|单元音|eu|그림（画）\n" +
"ㅣ|单元音|i|이름（名字）\n" +
"ㅐ|单元音|ae|개（狗）\n" +
"ㅔ|单元音|e|세수（洗脸）\n" +
"ㅚ|单元音|oe|회사（公司）\n" +
"ㅟ|单元音|wi|귀（耳朵）\n" +
"ㅘ|复合元音|wa|과자（饼干）\n" +
"ㅝ|复合元音|wo|원（韩元）\n" +
"ㅢ|复合元音|ui|의사（医生）\n" +
"ㄳ|收音|k|삯（工钱）\n" +
"ㄵ|收音|n|앉다（坐）\n" +
"ㄶ|收音|n|많다（多）\n" +
"ㄺ|收音|k|닭（鸡）\n" +
"ㄻ|收音|m|삶（生活）\n" +
"ㄼ|收音|p|여덟（八）\n" +
"ㄽ|收音|t|곬（沟）\n" +
"ㄾ|收音|l|핥다（舔）\n" +
"ㅀ|收音|l|잃다（失去）\n" +
"ㅄ|收音|p|없다（没有）";
}
