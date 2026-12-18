using System;
using System.Drawing;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) =>
            MessageBox.Show("发生错误：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("发生未处理异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    TextBox txtSearch;
    ComboBox cmbCat;
    ListView lv;
    // emoji | 名称 | 分类
    static readonly string[][] Data = new string[][] {
        new[]{ "😀", "咧嘴笑", "表情" }, new[]{ "😃", "开怀大笑", "表情" }, new[]{ "😄", "眉眼带笑", "表情" },
        new[]{ "😁", "嬉皮笑脸", "表情" }, new[]{ "😆", "眯眼大笑", "表情" }, new[]{ "😅", "苦笑流汗", "表情" },
        new[]{ "🤣", "笑到打滚", "表情" }, new[]{ "😂", "笑哭", "表情" }, new[]{ "🙂", "微微一笑", "表情" },
        new[]{ "😉", "眨眼", "表情" }, new[]{ "😊", "害羞微笑", "表情" }, new[]{ "😍", "花痴", "表情" },
        new[]{ "😘", "飞吻", "表情" }, new[]{ "😜", "吐舌眨眼", "表情" }, new[]{ "🤪", "滑稽搞怪", "表情" },
        new[]{ "😎", "戴墨镜酷", "表情" }, new[]{ "🤩", "好崇拜", "表情" }, new[]{ "🥳", "庆祝派对", "表情" },
        new[]{ "😏", "得意", "表情" }, new[]{ "😌", "松了口气", "表情" }, new[]{ "😴", "睡觉", "表情" },
        new[]{ "🤤", "流口水", "表情" }, new[]{ "😪", "困倦", "表情" }, new[]{ "😷", "戴口罩", "表情" },
        new[]{ "🤒", "发烧", "表情" }, new[]{ "🥵", "热得冒汗", "表情" }, new[]{ "🥶", "冷得发抖", "表情" },
        new[]{ "😵", "晕头转向", "表情" }, new[]{ "🤯", "大脑爆炸", "表情" }, new[]{ "🤔", "思考", "表情" },
        new[]{ "🤨", "挑眉怀疑", "表情" }, new[]{ "😐", "面无表情", "表情" }, new[]{ "🙄", "翻白眼", "表情" },
        new[]{ "😋", "好吃", "表情" }, new[]{ "🤗", "拥抱", "表情" }, new[]{ "🤫", "嘘，保密", "表情" },
        new[]{ "🤭", "捂嘴偷笑", "表情" }, new[]{ "🥱", "打哈欠", "表情" }, new[]{ "😤", "哼，生气", "表情" },
        new[]{ "😡", "愤怒", "表情" }, new[]{ "🤬", "爆粗口", "表情" }, new[]{ "😭", "嚎啕大哭", "表情" },
        new[]{ "😢", "流泪", "表情" }, new[]{ "😱", "惊恐尖叫", "表情" }, new[]{ "😨", "害怕", "表情" },
        new[]{ "🥺", "恳求惹人怜", "表情" }, new[]{ "😳", "脸红", "表情" }, new[]{ "🤮", "呕吐", "表情" },
        new[]{ "👍", "点赞", "手势" }, new[]{ "👎", "差评", "手势" }, new[]{ "👌", "OK手势", "手势" },
        new[]{ "✌", "胜利手势", "手势" }, new[]{ "🤞", "祈祷手指", "手势" }, new[]{ "🤟", "爱你手势", "手势" },
        new[]{ "🤘", "摇滚手势", "手势" }, new[]{ "🤙", "打电话手势", "手势" }, new[]{ "👋", "挥手", "手势" },
        new[]{ "🤚", "举起手背", "手势" }, new[]{ "🖐", "张开手掌", "手势" }, new[]{ "✋", "举手", "手势" },
        new[]{ "🖖", "瓦肯举手礼", "手势" }, new[]{ "👏", "鼓掌", "手势" }, new[]{ "🙌", "举双手庆祝", "手势" },
        new[]{ "🤝", "握手", "手势" }, new[]{ "🙏", "合十感谢", "手势" }, new[]{ "✍", "写字", "手势" },
        new[]{ "💪", "肌肉手臂", "手势" }, new[]{ "🦾", "机械手臂", "手势" }, new[]{ "🫰", "手指比心", "手势" },
        new[]{ "👶", "婴儿", "人物" }, new[]{ "🧒", "儿童", "人物" }, new[]{ "👨", "男人", "人物" },
        new[]{ "👩", "女人", "人物" }, new[]{ "🧓", "老人", "人物" }, new[]{ "👮", "警察", "人物" },
        new[]{ "🕵", "侦探", "人物" }, new[]{ "👨‍💻", "程序员", "人物" }, new[]{ "👩‍⚕️", "女医生", "人物" },
        new[]{ "👨‍🏫", "男老师", "人物" }, new[]{ "🧑‍🍳", "厨师", "人物" }, new[]{ "🦸", "超级英雄", "人物" },
        new[]{ "🧙", "魔法师", "人物" }, new[]{ "🧛", "吸血鬼", "人物" }, new[]{ "🤖", "机器人", "人物" },
        new[]{ "👽", "外星人", "人物" }, new[]{ "👻", "幽灵", "人物" }, new[]{ "💀", "骷髅", "人物" },
        new[]{ "🐶", "狗", "动物" }, new[]{ "🐱", "猫", "动物" }, new[]{ "🐭", "老鼠", "动物" },
        new[]{ "🐰", "兔子", "动物" }, new[]{ "🦊", "狐狸", "动物" }, new[]{ "🐻", "熊", "动物" },
        new[]{ "🐼", "熊猫", "动物" }, new[]{ "🐨", "考拉", "动物" }, new[]{ "🐯", "老虎", "动物" },
        new[]{ "🦁", "狮子", "动物" }, new[]{ "🐮", "牛", "动物" }, new[]{ "🐷", "猪", "动物" },
        new[]{ "🐸", "青蛙", "动物" }, new[]{ "🐵", "猴子", "动物" }, new[]{ "🐔", "鸡", "动物" },
        new[]{ "🐧", "企鹅", "动物" }, new[]{ "🐦", "鸟", "动物" }, new[]{ "🦆", "鸭子", "动物" },
        new[]{ "🦉", "猫头鹰", "动物" }, new[]{ "🐴", "马", "动物" }, new[]{ "🦄", "独角兽", "动物" },
        new[]{ "🐝", "蜜蜂", "动物" }, new[]{ "🐛", "毛毛虫", "动物" }, new[]{ "🦋", "蝴蝶", "动物" },
        new[]{ "🐌", "蜗牛", "动物" }, new[]{ "🐙", "章鱼", "动物" }, new[]{ "🐠", "热带鱼", "动物" },
        new[]{ "🐳", "鲸鱼", "动物" }, new[]{ "🦈", "鲨鱼", "动物" }, new[]{ "🐍", "蛇", "动物" },
        new[]{ "🍎", "苹果", "食物" }, new[]{ "🍊", "橙子", "食物" }, new[]{ "🍋", "柠檬", "食物" },
        new[]{ "🍌", "香蕉", "食物" }, new[]{ "🍉", "西瓜", "食物" }, new[]{ "🍇", "葡萄", "食物" },
        new[]{ "🍓", "草莓", "食物" }, new[]{ "🍑", "桃子", "食物" }, new[]{ "🍒", "樱桃", "食物" },
        new[]{ "🥝", "奇异果", "食物" }, new[]{ "🍅", "番茄", "食物" }, new[]{ "🥑", "牛油果", "食物" },
        new[]{ "🌽", "玉米", "食物" }, new[]{ "🥕", "胡萝卜", "食物" }, new[]{ "🍞", "面包", "食物" },
        new[]{ "🥐", "牛角包", "食物" }, new[]{ "🍕", "披萨", "食物" }, new[]{ "🍔", "汉堡", "食物" },
        new[]{ "🌭", "热狗", "食物" }, new[]{ "🍟", "薯条", "食物" }, new[]{ "🌮", "塔可", "食物" },
        new[]{ "🍜", "面条", "食物" }, new[]{ "🍣", "寿司", "食物" }, new[]{ "🍚", "米饭", "食物" },
        new[]{ "🥟", "饺子", "食物" }, new[]{ "🍦", "冰淇淋", "食物" }, new[]{ "🎂", "生日蛋糕", "食物" },
        new[]{ "☕", "咖啡", "食物" }, new[]{ "🍵", "茶", "食物" }, new[]{ "🍺", "啤酒", "食物" },
        new[]{ "⚽", "足球", "活动" }, new[]{ "🏀", "篮球", "活动" }, new[]{ "🏈", "橄榄球", "活动" },
        new[]{ "⚾", "棒球", "活动" }, new[]{ "🎾", "网球", "活动" }, new[]{ "🏓", "乒乓球", "活动" },
        new[]{ "🏸", "羽毛球", "活动" }, new[]{ "🎮", "游戏手柄", "活动" }, new[]{ "🎲", "骰子", "活动" },
        new[]{ "🎯", "飞镖靶心", "活动" }, new[]{ "🎳", "保龄球", "活动" }, new[]{ "🏆", "奖杯", "活动" },
        new[]{ "🥇", "金牌", "活动" }, new[]{ "🎤", "麦克风", "活动" }, new[]{ "🎧", "耳机", "活动" },
        new[]{ "🎸", "吉他", "活动" }, new[]{ "🎬", "电影场记板", "活动" }, new[]{ "🎈", "气球", "活动" },
        new[]{ "🎁", "礼物", "活动" }, new[]{ "🎉", "礼花庆祝", "活动" }, new[]{ "🎪", "马戏团", "活动" },
        new[]{ "💻", "笔记本电脑", "物品" }, new[]{ "🖥", "台式电脑", "物品" }, new[]{ "⌨", "键盘", "物品" },
        new[]{ "🖱", "鼠标", "物品" }, new[]{ "📱", "手机", "物品" }, new[]{ "🔋", "电池", "物品" },
        new[]{ "💾", "软盘", "物品" }, new[]{ "💿", "光盘", "物品" }, new[]{ "📷", "照相机", "物品" },
        new[]{ "🔍", "放大镜", "物品" }, new[]{ "🔒", "锁", "物品" }, new[]{ "🔑", "钥匙", "物品" },
        new[]{ "🔧", "扳手", "物品" }, new[]{ "🔨", "锤子", "物品" }, new[]{ "📌", "图钉", "物品" },
        new[]{ "📎", "回形针", "物品" }, new[]{ "📚", "书本", "物品" }, new[]{ "✏", "铅笔", "物品" },
        new[]{ "💼", "公文包", "物品" }, new[]{ "💰", "钱袋", "物品" }, new[]{ "💸", "撒钱", "物品" },
        new[]{ "🚗", "汽车", "物品" }, new[]{ "✈", "飞机", "物品" }, new[]{ "🚀", "火箭", "物品" },
        new[]{ "⏰", "闹钟", "符号" }, new[]{ "❤", "红心", "符号" }, new[]{ "🧡", "橙心", "符号" },
        new[]{ "💛", "黄心", "符号" }, new[]{ "💚", "绿心", "符号" }, new[]{ "💙", "蓝心", "符号" },
        new[]{ "💜", "紫心", "符号" }, new[]{ "🖤", "黑心", "符号" }, new[]{ "💔", "心碎", "符号" },
        new[]{ "💯", "一百分", "符号" }, new[]{ "🔥", "火焰", "符号" }, new[]{ "⭐", "星星", "符号" },
        new[]{ "✨", "闪光", "符号" }, new[]{ "⚡", "闪电", "符号" }, new[]{ "❄", "雪花", "符号" },
        new[]{ "☀", "太阳", "符号" }, new[]{ "🌙", "月亮", "符号" }, new[]{ "🌈", "彩虹", "符号" },
        new[]{ "✔", "对勾", "符号" }, new[]{ "❌", "叉号", "符号" }, new[]{ "❓", "红色问号", "符号" },
        new[]{ "❗", "红色感叹号", "符号" }, new[]{ "💤", "睡眠符号", "符号" }, new[]{ "🎵", "音符", "符号" },
        new[]{ "🇨🇳", "中国国旗", "旗帜" }, new[]{ "🇺🇸", "美国国旗", "旗帜" }, new[]{ "🇬🇧", "英国国旗", "旗帜" },
        new[]{ "🇯🇵", "日本国旗", "旗帜" }, new[]{ "🇰🇷", "韩国国旗", "旗帜" }, new[]{ "🇩🇪", "德国国旗", "旗帜" },
        new[]{ "🇫🇷", "法国国旗", "旗帜" }, new[]{ "🇦🇺", "澳大利亚国旗", "旗帜" }, new[]{ "🇨🇦", "加拿大国旗", "旗帜" },
        new[]{ "🇷🇺", "俄罗斯国旗", "旗帜" }, new[]{ "🏳", "白旗", "旗帜" }, new[]{ "🏴", "黑旗", "旗帜" },
    };

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "Emoji速查";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(620, 560);
        StartPosition = FormStartPosition.CenterScreen;

        var l1 = new Label { Text = "搜索：", Left = 12, Top = 14, Width = 45, AutoSize = true };
        txtSearch = new TextBox { Left = 60, Top = 10, Width = 220 };
        var l2 = new Label { Text = "分类：", Left = 300, Top = 14, Width = 45, AutoSize = true };
        cmbCat = new ComboBox { Left = 348, Top = 10, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbCat.Items.Add("全部");
        cmbCat.Items.AddRange(new object[] { "表情", "手势", "人物", "动物", "食物", "活动", "物品", "符号", "旗帜" });
        cmbCat.SelectedIndex = 0;
        var lTip = new Label { Text = "双击行复制", Left = 510, Top = 14, Width = 90, ForeColor = Color.Gray, AutoSize = true };

        lv = new ListView { Left = 12, Top = 44, Width = 584, Height = 490, View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false, Font = new Font("Segoe UI Emoji", 9F) };
        lv.Columns.Add("Emoji", 90);
        lv.Columns.Add("名称", 300);
        lv.Columns.Add("分类", 180);
        lv.DoubleClick += (s, e) =>
        {
            if (lv.SelectedItems.Count == 0) return;
            try { Clipboard.SetText(lv.SelectedItems[0].Text); Text = "Emoji速查（已复制 " + lv.SelectedItems[0].Text + "）"; } catch { }
        };

        Controls.AddRange(new Control[] { l1, txtSearch, l2, cmbCat, lTip, lv });
        txtSearch.TextChanged += (s, e) => Fill();
        cmbCat.SelectedIndexChanged += (s, e) => Fill();
        Load += (s, e) => Fill();
    }

    void Fill()
    {
        string q = txtSearch.Text.Trim();
        string cat = cmbCat.Text;
        lv.BeginUpdate();
        lv.Items.Clear();
        foreach (var row in Data)
        {
            if (cat != "全部" && row[2] != cat) continue;
            if (q.Length > 0 && !row[0].Contains(q) && !row[1].Contains(q)) continue;
            lv.Items.Add(new ListViewItem(row));
        }
        lv.EndUpdate();
        Text = "Emoji速查（" + lv.Items.Count + " 项）";
    }
}
