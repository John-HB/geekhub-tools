using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// 特殊字体转换：普通文本 → 多种 Unicode 风格字母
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
    private TextBox txtInput;
    private ListBox lstOut;
    private Label lblStatus;
    // 每种风格：普通字符 → 替换字符串（部分风格含增补平面字符，用字符串存储）
    private readonly List<KeyValuePair<string, Dictionary<char, string>>> styles = new List<KeyValuePair<string, Dictionary<char, string>>>();

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "特殊字体转换";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(660, 520);
        Size = new Size(760, 560);

        BuildStyles();

        var lbl1 = new Label { Text = "输入文本：", AutoSize = true, Location = new Point(15, 22) };
        txtInput = new TextBox { Location = new Point(90, 18), Width = 440 };
        txtInput.TextChanged += (s, e) => ConvertNow();
        var btnCopyAll = new Button { Text = "复制全部", Location = new Point(545, 16), Width = 85 };
        btnCopyAll.Click += (s, e) => CopyAll();
        var btnClear = new Button { Text = "清空", Location = new Point(640, 16), Width = 60 };
        btnClear.Click += (s, e) => { txtInput.Text = ""; txtInput.Focus(); };

        lstOut = new ListBox
        {
            IntegralHeight = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lstOut.SetBounds(15, 52, ClientSize.Width - 30, ClientSize.Height - 52 - 34);
        lstOut.DoubleClick += (s, e) => CopySelected();
        lstOut.Font = new Font("Segoe UI", 10F);

        lblStatus = new Label
        {
            Text = "输入任意文本自动转换，双击某行只复制该风格结果",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(15, ClientSize.Height - 22),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        Controls.AddRange(new Control[] { lbl1, txtInput, btnCopyAll, btnClear, lstOut, lblStatus });
    }

    // 手写各风格 A-Z a-z 0-9 映射表
    private void BuildStyles()
    {
        AddStyle("粗体", 0x1D400, 0x1D41A, 0x1D7CE, null);
        AddStyle("斜体", 0x1D434, 0x1D44E, 0, Ex("h", 0x210E));
        AddStyle("无衬线粗体", 0x1D5D4, 0x1D5EE, 0x1D7EC, null);
        AddStyle("花体", 0x1D49C, 0x1D4B6, 0,
            Ex("B", 0x212C, "E", 0x2130, "F", 0x2131, "H", 0x210B, "I", 0x2110, "L", 0x2112, "M", 0x2133, "R", 0x211B,
               "e", 0x212F, "g", 0x210A, "o", 0x2134));
        AddStyle("哥特体", 0x1D504, 0x1D51E, 0,
            Ex("C", 0x212D, "H", 0x210C, "I", 0x2111, "R", 0x211C, "Z", 0x2128));
        AddStyle("单线", 0x1D670, 0x1D68A, 0x1D7F6, null);
        AddStyle("双线", 0x1D538, 0x1D552, 0x1D7D8,
            Ex("C", 0x2102, "H", 0x210D, "N", 0x2115, "P", 0x2119, "Q", 0x211A, "R", 0x211D, "Z", 0x2124, "h", 0x210E));

        // 圆圈字母（0 用 U+24EA，1-9 从 U+2460 开始）
        var circ = NewMap(0x24B6, 0x24D0);
        circ['0'] = Ch(0x24EA);
        for (int i = 1; i <= 9; i++) circ[(char)('0' + i)] = Ch(0x2460 + i - 1);
        styles.Add(new KeyValuePair<string, Dictionary<char, string>>("圆圈字母", circ));

        // 方框字母（小写用大写方块替代，数字无对应字形保留原样）
        var sq = NewMap(0x1F130, 0x1F130);
        styles.Add(new KeyValuePair<string, Dictionary<char, string>>("方框字母", sq));

        // 全角
        var fw = new Dictionary<char, string>();
        fw[' '] = "　";
        for (int c = 0x21; c <= 0x7E; c++) fw[(char)c] = Ch(c + 0xFEE0);
        styles.Add(new KeyValuePair<string, Dictionary<char, string>>("全角", fw));
    }

    private static Dictionary<char, string> NewMap(int capBase, int lowBase)
    {
        var d = new Dictionary<char, string>();
        for (int i = 0; i < 26; i++) d[(char)('A' + i)] = Ch(capBase + i);
        for (int i = 0; i < 26; i++) d[(char)('a' + i)] = Ch(lowBase + i);
        return d;
    }

    private void AddStyle(string name, int capBase, int lowBase, int digBase, Dictionary<char, int> exceptions)
    {
        var d = NewMap(capBase, lowBase);
        if (digBase > 0)
            for (int i = 0; i < 10; i++) d[(char)('0' + i)] = Ch(digBase + i);
        if (exceptions != null)
            foreach (var kv in exceptions) d[kv.Key] = Ch(kv.Value);
        styles.Add(new KeyValuePair<string, Dictionary<char, string>>(name, d));
    }

    // 异常映射表：字符 → 码位
    private static Dictionary<char, int> Ex(params object[] pairs)
    {
        var d = new Dictionary<char, int>();
        for (int i = 0; i + 1 < pairs.Length; i += 2)
            d[((string)pairs[i])[0]] = (int)pairs[i + 1];
        return d;
    }

    private static string Ch(int codePoint) { return char.ConvertFromUtf32(codePoint); }

    private static string Convert(string text, Dictionary<char, string> map)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in text)
        {
            string v;
            sb.Append(map.TryGetValue(c, out v) ? v : c.ToString());
        }
        return sb.ToString();
    }

    private void ConvertNow()
    {
        string text = txtInput.Text;
        lstOut.BeginUpdate();
        lstOut.Items.Clear();
        if (text.Length > 0)
        {
            foreach (var st in styles)
                lstOut.Items.Add(st.Key + "：" + Convert(text, st.Value));
        }
        lstOut.EndUpdate();
        lblStatus.Text = text.Length == 0
            ? "输入任意文本自动转换，双击某行只复制该风格结果"
            : "共 " + styles.Count + " 种风格，双击某行复制该风格";
    }

    private void CopySelected()
    {
        string s = lstOut.SelectedItem as string;
        if (s == null) return;
        int idx = s.IndexOf('：');
        string body = idx >= 0 ? s.Substring(idx + 1) : s;
        try
        {
            Clipboard.SetText(body);
            lblStatus.Text = "已复制「" + (idx >= 0 ? s.Substring(0, idx) : "结果") + "」风格";
        }
        catch (Exception ex)
        {
            MessageBox.Show("复制失败：" + ex.Message, "提示");
        }
    }

    private void CopyAll()
    {
        if (lstOut.Items.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        foreach (var it in lstOut.Items) sb.AppendLine(it.ToString());
        try
        {
            Clipboard.SetText(sb.ToString());
            lblStatus.Text = "已复制全部风格";
        }
        catch (Exception ex)
        {
            MessageBox.Show("复制失败：" + ex.Message, "提示");
        }
    }
}
