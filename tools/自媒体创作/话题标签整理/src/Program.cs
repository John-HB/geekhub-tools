using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// 话题标签整理：去重 / 计数 / 排序 + 大中小流量槽位混排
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
    private TextBox txtInput, txtOutput;
    private TextBox txtBig, txtMid, txtSmall;
    private NumericUpDown numN;
    private RadioButton rdoSpace, rdoLine, rdoCount;
    private RadioButton rdoKeep, rdoAlpha, rdoFreq;
    private Label lblHint;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "话题标签整理";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(820, 640);
        Size = new Size(880, 680);

        var lblIn = new Label { Text = "粘贴标签（空格 / 逗号 / 换行分隔，# 可留可去）：", AutoSize = true, Location = new Point(12, 12) };
        txtInput = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical };
        txtInput.SetBounds(12, 34, 400, 150);

        var gbFmt = new GroupBox { Text = "输出格式", Location = new Point(425, 20), Size = new Size(150, 84) };
        rdoSpace = new RadioButton { Text = "#标签 空格串", Location = new Point(12, 20), AutoSize = true, Checked = true };
        rdoLine = new RadioButton { Text = "一行一个", Location = new Point(12, 42), AutoSize = true };
        rdoCount = new RadioButton { Text = "标签×出现次数", Location = new Point(12, 64), AutoSize = true };
        gbFmt.Controls.AddRange(new Control[] { rdoSpace, rdoLine, rdoCount });

        var gbSort = new GroupBox { Text = "排序方式", Location = new Point(585, 20), Size = new Size(150, 84) };
        rdoKeep = new RadioButton { Text = "原顺序", Location = new Point(12, 20), AutoSize = true, Checked = true };
        rdoAlpha = new RadioButton { Text = "按字母", Location = new Point(12, 42), AutoSize = true };
        rdoFreq = new RadioButton { Text = "按次数降序", Location = new Point(12, 64), AutoSize = true };
        gbSort.Controls.AddRange(new Control[] { rdoKeep, rdoAlpha, rdoFreq });

        var btnGo = new Button { Text = "整 理", Location = new Point(745, 20), Size = new Size(110, 84) };
        btnGo.Click += (s, e) => Tidy();

        // 流量槽位混排
        var gbSlot = new GroupBox { Text = "大中小流量槽位混排（每组各取 N 个打乱输出）", Location = new Point(12, 196), Size = new Size(843, 88) };
        var l1 = new Label { Text = "大流量：", AutoSize = true, Location = new Point(12, 30) };
        txtBig = new TextBox { Location = new Point(72, 26), Width = 220 };
        var l2 = new Label { Text = "中流量：", AutoSize = true, Location = new Point(12, 58) };
        txtMid = new TextBox { Location = new Point(72, 54), Width = 220 };
        var l3 = new Label { Text = "小流量：", AutoSize = true, Location = new Point(305, 30) };
        txtSmall = new TextBox { Location = new Point(365, 26), Width = 220 };
        var lN = new Label { Text = "各取", AutoSize = true, Location = new Point(305, 58) };
        numN = new NumericUpDown { Location = new Point(365, 54), Width = 50, Minimum = 1, Maximum = 10, Value = 3 };
        var lN2 = new Label { Text = "个", AutoSize = true, Location = new Point(420, 58) };
        var btnMix = new Button { Text = "混排输出", Location = new Point(735, 46), Size = new Size(90, 30) };
        btnMix.Click += (s, e) => Mix();
        gbSlot.Controls.AddRange(new Control[] { l1, txtBig, l2, txtMid, l3, txtSmall, lN, numN, lN2, btnMix });

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(12, 292) };

        txtOutput = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Both,
            WordWrap = false
        };
        txtOutput.SetBounds(12, 314, 720, ClientSize.Height - 314 - 50);
        txtOutput.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        var btnCopy = new Button { Text = "复制输出", Location = new Point(745, 314), Anchor = AnchorStyles.Top | AnchorStyles.Right, Size = new Size(110, 34) };
        btnCopy.Click += (s, e) =>
        {
            if (txtOutput.Text.Length == 0) { lblHint.Text = "输出为空"; return; }
            try { Clipboard.SetText(txtOutput.Text); lblHint.ForeColor = Color.Gray; lblHint.Text = "已复制输出内容"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };

        Controls.AddRange(new Control[] { lblIn, txtInput, gbFmt, gbSort, btnGo, gbSlot, lblHint, txtOutput, btnCopy });
    }

    // 拆分标签：按空白、中英文逗号、顿号、分号分隔，再去掉首尾 #
    private static List<string> ParseTags(string text)
    {
        var raw = text.Split(new[] { ' ', '\t', '\r', '\n', ',', '，', '、', ';', '；' }, StringSplitOptions.RemoveEmptyEntries);
        var list = new List<string>();
        foreach (var r in raw)
        {
            var t = r.Trim().TrimStart('#').TrimEnd('#').Trim();
            if (t.Length > 0) list.Add(t);
        }
        return list;
    }

    private void Tidy()
    {
        lblHint.ForeColor = Color.Firebrick;
        var tags = ParseTags(txtInput.Text);
        if (tags.Count == 0)
        {
            lblHint.Text = "未识别到任何标签，请粘贴标签列表";
            txtOutput.Text = "";
            return;
        }
        lblHint.Text = "";

        // 保持首次出现顺序的去重 + 计数
        var order = new List<string>();
        var count = new Dictionary<string, int>();
        foreach (var t in tags)
        {
            if (!count.ContainsKey(t)) { count[t] = 0; order.Add(t); }
            count[t]++;
        }

        var items = new List<string>(order);
        if (rdoAlpha.Checked) items.Sort(StringComparer.Ordinal);
        else if (rdoFreq.Checked)
        {
            items.Sort((a, b) =>
            {
                int c = count[b].CompareTo(count[a]);
                return c != 0 ? c : order.IndexOf(a).CompareTo(order.IndexOf(b));
            });
        }

        var sb = new System.Text.StringBuilder();
        if (rdoCount.Checked)
        {
            foreach (var t in items) sb.AppendLine("#" + t + " ×" + count[t]);
        }
        else if (rdoLine.Checked)
        {
            foreach (var t in items) sb.AppendLine("#" + t);
        }
        else
        {
            for (int i = 0; i < items.Count; i++) sb.Append("#" + items[i] + (i < items.Count - 1 ? " " : ""));
            sb.AppendLine();
        }
        txtOutput.Text = sb.ToString();
        lblHint.ForeColor = Color.Gray;
        lblHint.Text = "共 " + tags.Count + " 个标签，去重后 " + items.Count + " 个";
    }

    private void Mix()
    {
        lblHint.ForeColor = Color.Firebrick;
        int n = (int)numN.Value;
        var big = ParseTags(txtBig.Text);
        var mid = ParseTags(txtMid.Text);
        var small = ParseTags(txtSmall.Text);
        if (big.Count < n || mid.Count < n || small.Count < n)
        {
            lblHint.Text = "三组标签去重后均需至少 " + n + " 个（当前 大:" + Dedup(big).Count + " 中:" + Dedup(mid).Count + " 小:" + Dedup(small).Count + "）";
            return;
        }
        lblHint.Text = "";
        var rnd = new Random();
        var picked = new List<string>();
        picked.AddRange(TakeRandom(Dedup(big), n, rnd));
        picked.AddRange(TakeRandom(Dedup(mid), n, rnd));
        picked.AddRange(TakeRandom(Dedup(small), n, rnd));
        // 打乱混排
        for (int i = picked.Count - 1; i > 0; i--)
        {
            int j = rnd.Next(i + 1);
            var tmp = picked[i]; picked[i] = picked[j]; picked[j] = tmp;
        }
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("【混排串】");
        for (int i = 0; i < picked.Count; i++) sb.Append("#" + picked[i] + (i < picked.Count - 1 ? " " : ""));
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine("【一行一个】");
        foreach (var t in picked) sb.AppendLine("#" + t);
        txtOutput.Text = sb.ToString();
        lblHint.ForeColor = Color.Gray;
        lblHint.Text = "混排完成，共取 " + picked.Count + " 个标签";
    }

    private static List<string> Dedup(List<string> src)
    {
        var seen = new HashSet<string>();
        var res = new List<string>();
        foreach (var t in src) if (seen.Add(t)) res.Add(t);
        return res;
    }

    private static List<string> TakeRandom(List<string> pool, int n, Random rnd)
    {
        var copy = new List<string>(pool);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = rnd.Next(i + 1);
            var tmp = copy[i]; copy[i] = copy[j]; copy[j] = tmp;
        }
        return copy.GetRange(0, n);
    }
}
