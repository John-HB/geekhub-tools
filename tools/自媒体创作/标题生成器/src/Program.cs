using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// 标题生成器：关键词 + 平台 → 20 个候选标题，双击复制
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private readonly Random rnd = new Random();
    private TextBox txtKeyword;
    private ComboBox cboPlatform;
    private Button btnGen;
    private ListBox lstTitles;
    private Label lblHint;
    private Label lblStatus;
    private readonly Dictionary<string, string[]> templates = new Dictionary<string, string[]>();

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "标题生成器";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(640, 500);
        Size = new Size(740, 560);

        templates["小红书"] = new string[]
        {
            "{n}个方法让你{kw}不踩坑", "谁懂啊！{kw}竟然还可以这样",
            "别再乱{kw}了，看这一篇就够了", "{kw}天花板！{n}张图看懂",
            "普通人靠{kw}逆袭的{n}个瞬间", "救命！这才是{kw}的正确打开方式",
            "{kw}新手必看｜{n}条超实用建议", "被问爆的{kw}教程终于来了",
            "一年后的我，终于搞懂了{kw}", "劝退还是真香？{kw}实测{n}天"
        };
        templates["公众号"] = new string[]
        {
            "深度长文：关于{kw}的{n}个真相", "为什么你一直做不好{kw}？",
            "{kw}避坑指南（{n}年版）", "从0到1玩转{kw}，我只用了{n}步",
            "看完这篇，你的{kw}少走{n}年弯路", "{kw}的底层逻辑，一篇讲透",
            "那些年，我在{kw}上踩过的坑", "重磅｜{kw}最新趋势解读",
            "{kw}进阶：{n}个高手才知道的细节", "写给{kw}初学者的{n}个建议"
        };
        templates["短视频"] = new string[]
        {
            "{kw}教学，{n}秒学会", "挑战用{n}块钱搞定{kw}",
            "{kw}翻车现场，笑不活了", "第{n}集：{kw}的隐藏玩法",
            "不会吧？还有人不会{kw}？", "{kw}，看完这条视频就够了",
            "学生党/宝妈/上班族都在用的{kw}技巧", "{kw}速成班，今天开课",
            "实测{n}种{kw}方法，最后一种绝了", "如果{kw}有段位，你是什么水平？"
        };

        var lblKw = new Label { Text = "关键词：", AutoSize = true, Location = new Point(15, 24) };
        txtKeyword = new TextBox { Location = new Point(80, 20), Width = 250 };
        var lblPlat = new Label { Text = "平台：", AutoSize = true, Location = new Point(345, 24) };
        cboPlatform = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(395, 20), Width = 110 };
        cboPlatform.Items.AddRange(new object[] { "小红书", "公众号", "短视频" });
        cboPlatform.SelectedIndex = 0;
        btnGen = new Button { Text = "生成 20 个标题", Location = new Point(525, 18), Width = 120 };
        btnGen.Click += (s, e) => Generate();
        var btnCopyAll = new Button { Text = "复制全部", Location = new Point(651, 18), Width = 76 };
        btnCopyAll.Click += (s, e) =>
        {
            if (lstTitles.Items.Count == 0) { lblHint.Text = "请先生成标题"; return; }
            var sb = new System.Text.StringBuilder();
            foreach (var it in lstTitles.Items) sb.AppendLine(it.ToString());
            try
            {
                Clipboard.SetText(sb.ToString());
                lblStatus.Text = "已复制全部 " + lstTitles.Items.Count + " 个标题";
            }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };
        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(80, 50) };

        lstTitles = new ListBox
        {
            Location = new Point(15, 78),
            IntegralHeight = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lstTitles.SetBounds(15, 78, ClientSize.Width - 30, ClientSize.Height - 78 - 38);
        lstTitles.DoubleClick += (s, e) => CopySelected();

        lblStatus = new Label
        {
            Text = "输入关键词后点击生成，双击某行可复制该标题",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(15, ClientSize.Height - 24),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        AcceptButton = btnGen;
        Controls.AddRange(new Control[] { lblKw, txtKeyword, lblPlat, cboPlatform, btnGen, lblHint, lstTitles, lblStatus });
    }

    private void Generate()
    {
        string kw = txtKeyword.Text.Trim();
        if (kw.Length == 0)
        {
            lblHint.Text = "请先输入关键词，例如：减脂餐";
            lstTitles.Items.Clear();
            return;
        }
        lblHint.Text = "";
        string[] tpls = templates[cboPlatform.Text];
        var list = new List<string>();
        int guard = 0;
        while (list.Count < 20 && guard < 600)
        {
            guard++;
            string t = tpls[rnd.Next(tpls.Length)];
            int n = rnd.Next(3, 11);
            string s = t.Replace("{kw}", kw).Replace("{n}", n.ToString());
            if (!list.Contains(s)) list.Add(s);
        }
        lstTitles.BeginUpdate();
        lstTitles.Items.Clear();
        foreach (var s in list) lstTitles.Items.Add(s);
        lstTitles.EndUpdate();
        lblStatus.Text = "已生成 " + list.Count + " 个标题（" + cboPlatform.Text + "），双击复制，可再次生成换一批";
    }

    private void CopySelected()
    {
        if (lstTitles.SelectedItem == null) return;
        try
        {
            Clipboard.SetText(lstTitles.SelectedItem.ToString());
            lblStatus.Text = "已复制：" + lstTitles.SelectedItem;
        }
        catch (Exception ex)
        {
            MessageBox.Show("复制失败：" + ex.Message, "提示");
        }
    }
}
