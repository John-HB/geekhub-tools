using System;

// 列定义与随机值生成
static class NamePool
{
    // 常见姓氏 100 个（单字）
    public const string Surnames =
        "王李张刘陈杨黄赵吴周徐孙马朱胡郭何林罗高郑梁谢宋唐许韩冯邓曹彭曾肖田董潘袁蔡蒋余于杜叶程魏苏吕丁任卢姚沈钟姜崔谭陆范汪廖石金韦贾夏付方邹熊白孟秦邱侯江尹薛闫段雷龙黎史陶贺顾毛郝龚邵万钱严覃武戴莫孔向汤";
    // 名字常用字约 200 个
    public const string Given =
        "伟芳娜敏静丽强磊军洋勇艳杰娟涛明超霞平刚" +
        "英华玉兰梅晓东文博浩宇欣怡俊杰婷雪慧颖" +
        "薇晴蕾鹏飞鑫辰佳琪瑶轩然妍雨泽涵梓萱思远" +
        "国建永小龙云峰春生林海金红玉凤洁兰桂秀英" +
        "珍淑华敏悦安紫嘉懿星皓天翊岩昊翔旭晨曦月" +
        "朗乐彤坤浩然子墨轩夜白俊杰逸尘静姝婉清雅" +
        "淑仪晓萱书兰香梅秋月冬夏荷银诗涵梦琪若" +
        "佳音嘉树文彦博学致远明志浩然正豪建辉国栋" +
        "天佑子安若曦晨曦星辰大海长风万里鹏程万里" +
        "平安喜乐安康顺遂如意吉祥福禄寿喜财旺多福";
}

enum ColType { Int, Double, Sequence, Date, Choice, Name, Phone }

class GenColumn
{
    public string Name = "列1";
    public ColType Type = ColType.Int;
    public int Min, Max = 100;          // 整数范围
    public double DMin, DMax = 100;     // 小数范围
    public int Digits = 2;              // 小数位数
    public double SeqStart = 1, SeqStep = 1;
    public DateTime DateMin = DateTime.Today.AddYears(-1);
    public DateTime DateMax = DateTime.Today;
    public string[] Choices = new string[0];

    public string TypeText()
    {
        switch (Type)
        {
            case ColType.Int: return "随机整数";
            case ColType.Double: return "随机小数";
            case ColType.Sequence: return "递增序号";
            case ColType.Date: return "随机日期";
            case ColType.Choice: return "随机选择";
            case ColType.Name: return "随机中文姓名";
            default: return "随机手机号";
        }
    }

    public string ParamText()
    {
        switch (Type)
        {
            case ColType.Int: return Min + " ~ " + Max;
            case ColType.Double: return DMin + " ~ " + DMax + "，" + Digits + " 位";
            case ColType.Sequence: return "起始 " + SeqStart + " 步长 " + SeqStep;
            case ColType.Date: return DateMin.ToString("yyyy-MM-dd") + " ~ " + DateMax.ToString("yyyy-MM-dd");
            case ColType.Choice: return string.Join("/", Choices);
            default: return "内置随机池";
        }
    }

    static readonly string[] PhonePrefixes =
    {
        "130","131","132","133","134","135","136","137","138","139",
        "145","147","150","151","152","153","155","156","157","158","159",
        "166","167","170","171","172","173","175","176","177","178",
        "180","181","182","183","184","185","186","187","188","189",
        "191","193","195","198","199"
    };

    public string Sample(Random rnd, int rowIdx)
    {
        switch (Type)
        {
            case ColType.Int:
                return rnd.Next(Min, Max + 1).ToString();
            case ColType.Double:
                return (DMin + rnd.NextDouble() * (DMax - DMin)).ToString("F" + Digits);
            case ColType.Sequence:
                return (SeqStart + rowIdx * SeqStep).ToString("0.###");
            case ColType.Date:
                {
                    int days = (int)(DateMax.Date - DateMin.Date).TotalDays;
                    if (days < 0) days = 0;
                    return DateMin.Date.AddDays(rnd.Next(days + 1)).ToString("yyyy-MM-dd");
                }
            case ColType.Choice:
                return Choices.Length > 0 ? Choices[rnd.Next(Choices.Length)] : "";
            case ColType.Name:
                {
                    string sn = NamePool.Surnames;
                    string gn = NamePool.Given;
                    string name = sn[rnd.Next(sn.Length)].ToString();
                    int extra = rnd.Next(10) < 3 ? 1 : 2; // 30% 单字名
                    for (int i = 0; i < extra; i++) name += gn[rnd.Next(gn.Length)];
                    return name;
                }
            default:
                return PhonePrefixes[rnd.Next(PhonePrefixes.Length)] + rnd.Next(100000000).ToString("D8");
        }
    }
}
