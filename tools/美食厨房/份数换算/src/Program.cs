using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// 份数换算：按「食材 数量 单位」逐行乘以倍数换算菜谱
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
    private TextBox txtIn, txtOut;
    private NumericUpDown numOld, numNew;
    private Label lblHint;

    private static readonly Regex NumRegex = new Regex(@"^(.*?)(\d+(?:\.\d+)?)(.*)$", RegexOptions.Compiled);

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "份数换算";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 620);
        Size = new Size(780, 640);

        var l1 = new Label { Text = "菜谱（每行：食材 数量 单位，如「面粉 200 克」）：", AutoSize = true, Location = new Point(12, 12) };
        txtIn = new TextBox { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, AcceptsReturn = true };
        txtIn.SetBounds(12, 34, 380, 240);
        txtIn.Text = "面粉 200 克\r\n细砂糖 50 克\r\n鸡蛋 3 个\r\n牛奶 150 毫升\r\n黄油 60 克\r\n盐 2 克\r\n香草精 少许";
        txtIn.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

        var gb = new GroupBox { Text = "份数", Location = new Point(405, 34), Size = new Size(200, 90), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var l2 = new Label { Text = "原份数：", AutoSize = true, Location = new Point(15, 30) };
        numOld = new NumericUpDown { Location = new Point(80, 26), Width = 60, Minimum = 1, Maximum = 100, Value = 2 };
        var l3 = new Label { Text = "新份数：", AutoSize = true, Location = new Point(15, 60) };
        numNew = new NumericUpDown { Location = new Point(80, 56), Width = 60, Minimum = 1, Maximum = 100, Value = 6 };
        gb.Controls.AddRange(new Control[] { l2, numOld, l3, numNew });

        var btnRun = new Button { Text = "换 算", Location = new Point(405, 140), Size = new Size(200, 44), Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        btnRun.Click += (s, e) => Run();
        var btnSwap = new Button { Text = "⇄ 交换份数", Location = new Point(405, 196), Size = new Size(90, 34), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        btnSwap.Click += (s, e) =>
        {
            decimal t = numOld.Value;
            numOld.Value = numNew.Value;
            numNew.Value = t;
            Run();
        };
        var btnCopy = new Button { Text = "复制结果", Location = new Point(505, 196), Size = new Size(100, 34), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        var btnImport = new Button { Text = "导入菜谱文件", Location = new Point(405, 238), Size = new Size(90, 30), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        btnImport.Click += (s, e) =>
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部文件|*.*" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    try { txtIn.Text = System.IO.File.ReadAllText(dlg.FileName); }
                    catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                }
            }
        };
        var btnSave = new Button { Text = "保存结果", Location = new Point(505, 238), Size = new Size(100, 30), Anchor = AnchorStyles.Top | AnchorStyles.Left };
        btnSave.Click += (s, e) =>
        {
            if (txtOut.Text.Length == 0) { lblHint.Text = "请先换算"; return; }
            using (var dlg = new SaveFileDialog { Filter = "文本文件|*.txt", FileName = "菜谱换算.txt", AddExtension = true })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        System.IO.File.WriteAllText(dlg.FileName, txtOut.Text, System.Text.Encoding.UTF8);
                        lblHint.ForeColor = Color.Gray;
                        lblHint.Text = "已保存：" + dlg.FileName;
                    }
                    catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                }
            }
        };
        btnCopy.Click += (s, e) =>
        {
            if (txtOut.Text.Length == 0) { lblHint.Text = "没有可复制的结果"; return; }
            try { Clipboard.SetText(txtOut.Text); lblHint.ForeColor = Color.Gray; lblHint.Text = "结果已复制"; }
            catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "提示"); }
        };
        var lblTip = new Label
        {
            Text = "说明：只乘每行第一个数字；不含数字的行原样保留。",
            AutoSize = true,
            ForeColor = Color.Gray,
            Location = new Point(405, 276),
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(12, 282), Anchor = AnchorStyles.Top | AnchorStyles.Left };

        txtOut = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BackColor = Color.White,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font("Microsoft YaHei UI", 10F)
        };
        txtOut.SetBounds(12, 306, ClientSize.Width - 24, ClientSize.Height - 306 - 16);
        txtOut.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        Controls.AddRange(new Control[] { l1, txtIn, gb, btnRun, btnSwap, btnCopy, btnImport, btnSave, lblTip, lblHint, txtOut });
    }

    private static string Fmt(double v)
    {
        return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);
    }

    private void Run()
    {
        lblHint.ForeColor = Color.Firebrick;
        double ratio = (double)numNew.Value / (double)numOld.Value;
        var lines = txtIn.Lines;
        var sb = new System.Text.StringBuilder();
        int converted = 0;
        foreach (var raw in lines)
        {
            string line = raw.TrimEnd();
            if (line.Trim().Length == 0)
            {
                sb.AppendLine();
                continue;
            }
            var m = NumRegex.Match(line);
            if (!m.Success)
            {
                sb.AppendLine(line); // 不含数字的行原样保留
                continue;
            }
            double v;
            if (!double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                sb.AppendLine(line);
                continue;
            }
            string name = m.Groups[1].Value.Trim();
            string unit = m.Groups[3].Value.Trim();
            double scaled = v * ratio;
            sb.AppendLine((name.Length > 0 ? name + " " : "") + Fmt(scaled) + (unit.Length > 0 ? " " + unit : ""));
            converted++;
        }
        txtOut.Text = sb.ToString().TrimEnd('\r', '\n');
        if (converted == 0)
        {
            lblHint.Text = "未识别到含数字的行，请检查格式（食材 数量 单位）";
        }
        else
        {
            lblHint.ForeColor = Color.Gray;
            lblHint.Text = "已换算 " + converted + " 行（×" + ratio.ToString("0.##", CultureInfo.InvariantCulture) + "），" +
                (lines.Length - converted) + " 行原样保留";
        }
    }
}
