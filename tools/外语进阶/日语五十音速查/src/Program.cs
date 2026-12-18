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
    const string Tool = "日语五十音速查";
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
        Controls.Add(Kit.Label("提示：支持按假名、罗马音或例词搜索；清空搜索框显示全部。", 16, 48, 848, 22));
        grid = Kit.Grid(16, 76, 848, 528, "平假名", "片假名", "罗马音", "行", "例词");
        Controls.Add(grid);
        Load();
    }

    void Load()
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
        count.Text = "共 " + n + " 条 / 内置 " + all.Count + " 条（清音、浊音、半浊音与常用拗音子集）";
    }

    const string Data =
"あ|ア|a|あ行|あい（爱）\n" +
"い|イ|i|あ行|いえ（家）\n" +
"う|ウ|u|あ行|うみ（海）\n" +
"え|エ|e|あ行|えき（车站）\n" +
"お|オ|o|あ行|おちゃ（茶）\n" +
"か|カ|ka|か行|かさ（伞）\n" +
"き|キ|ki|か行|き（树）\n" +
"く|ク|ku|か行|くも（云）\n" +
"け|ケ|ke|か行|けさ（今早）\n" +
"こ|コ|ko|か行|こえ（声音）\n" +
"さ|サ|sa|さ行|さかな（鱼）\n" +
"し|シ|shi|さ行|しお（盐）\n" +
"す|ス|su|さ行|すし（寿司）\n" +
"せ|セ|se|さ行|せかい（世界）\n" +
"そ|ソ|so|さ行|そら（天空）\n" +
"た|タ|ta|た行|たまご（鸡蛋）\n" +
"ち|チ|chi|た行|ちず（地图）\n" +
"つ|ツ|tsu|た行|つき（月亮）\n" +
"て|テ|te|た行|て（手）\n" +
"と|ト|to|た行|とり（鸟）\n" +
"な|ナ|na|な行|なつ（夏天）\n" +
"に|ニ|ni|な行|にく（肉）\n" +
"ぬ|ヌ|nu|な行|ぬの（布）\n" +
"ね|ネ|ne|な行|ねこ（猫）\n" +
"の|ノ|no|な行|のみもの（饮料）\n" +
"は|ハ|ha|は行|はな（花）\n" +
"ひ|ヒ|hi|は行|ひと（人）\n" +
"ふ|フ|fu|は行|ふね（船）\n" +
"へ|ヘ|he|は行|へや（房间）\n" +
"ほ|ホ|ho|は行|ほし（星星）\n" +
"ま|マ|ma|ま行|まど（窗户）\n" +
"み|ミ|mi|ま行|みず（水）\n" +
"む|ム|mu|ま行|むし（虫子）\n" +
"め|メ|me|ま行|め（眼睛）\n" +
"も|モ|mo|ま行|もり（森林）\n" +
"や|ヤ|ya|や行|やま（山）\n" +
"ゆ|ユ|yu|や行|ゆき（雪）\n" +
"よ|ヨ|yo|や行|よる（夜晚）\n" +
"ら|ラ|ra|ら行|らく（轻松）\n" +
"り|リ|ri|ら行|りんご（苹果）\n" +
"る|ル|ru|ら行|るす（不在家）\n" +
"れ|レ|re|ら行|れきし（历史）\n" +
"ろ|ロ|ro|ら行|ろく（六）\n" +
"わ|ワ|wa|わ行|わたし（我）\n" +
"を|ヲ|o|わ行|（助词，读 o）\n" +
"ん|ン|n|拨音|ほん（书）\n" +
"が|ガ|ga|浊音|がくせい（学生）\n" +
"ぎ|ギ|gi|浊音|ぎん（银）\n" +
"ぐ|グ|gu|浊音|ぐあい（状况）\n" +
"げ|ゲ|ge|浊音|げんき（精神）\n" +
"ご|ゴ|go|浊音|ごはん（米饭）\n" +
"ざ|ザ|za|浊音|ざっし（杂志）\n" +
"じ|ジ|ji|浊音|じかん（时间）\n" +
"ず|ズ|zu|浊音|ずつう（头痛）\n" +
"ぜ|ゼ|ze|浊音|ぜんぶ（全部）\n" +
"ぞ|ゾ|zo|浊音|ぞう（大象）\n" +
"だ|ダ|da|浊音|だいがく（大学）\n" +
"ぢ|ヂ|ji|浊音|（少用）/ ちぢむ\n" +
"づ|ヅ|zu|浊音|つづく（继续）\n" +
"で|デ|de|浊音|でんわ（电话）\n" +
"ど|ド|do|浊音|どこ（哪里）\n" +
"ば|バ|ba|浊音|ばしゃ（马车）\n" +
"び|ビ|bi|浊音|びょういん（医院）\n" +
"ぶ|ブ|bu|浊音|ぶんか（文化）\n" +
"べ|ベ|be|浊音|べんきょう（学习）\n" +
"ぼ|ボ|bo|浊音|ぼうし（帽子）\n" +
"ぱ|パ|pa|半浊音|パン（面包）\n" +
"ぴ|ピ|pi|半浊音|ピアノ（钢琴）\n" +
"ぷ|プ|pu|半浊音|プレゼント（礼物）\n" +
"ぺ|ペ|pe|半浊音|ペン（笔）\n" +
"ぽ|ポ|po|半浊音|ポスト（邮筒）\n" +
"きゃ|キャ|kya|拗音|きゃく（客人）\n" +
"きゅ|キュ|kyu|拗音|きゅう（急）\n" +
"きょ|キョ|kyo|拗音|きょう（今天）\n" +
"しゃ|シャ|sha|拗音|しゃしん（照片）\n" +
"しゅ|シュ|shu|拗音|しゅくだい（作业）\n" +
"しょ|ショ|sho|拗音|しょくじ（用餐）\n" +
"ちゃ|チャ|cha|拗音|ちゃ（茶）\n" +
"ちゅ|チュ|chu|拗音|ちゅうい（注意）\n" +
"ちょ|チョ|cho|拗音|ちょっと（一点）\n" +
"にゃ|ニャ|nya|拗音|にゃく（……）\n" +
"ひゃ|ヒャ|hya|拗音|ひゃく（百）\n" +
"みゃ|ミャ|mya|拗音|みゃく（脉搏）\n" +
"りゃ|リャ|rya|拗音|りゃく（略）\n" +
"ぎゃ|ギャ|gya|拗音|ぎゃく（逆）\n" +
"じゃ|ジャ|ja|拗音|じゃま（打扰）\n" +
"びゃ|ビャ|bya|拗音|さんびゃく（三百）\n" +
"ぴゃ|ピャ|pya|拗音|ろっぴゃく（六百）";
}
