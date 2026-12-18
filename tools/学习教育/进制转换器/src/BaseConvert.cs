using System;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Windows.Forms;

namespace BaseConvert
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtInput;
        ComboBox _cmbBase;
        CheckBox _chkSigned;
        TextBox _txtBin, _txtOct, _txtDec, _txtHex;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "进制转换器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(680, 480);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 8, 0, 0) };
            top.Controls.Add(new Label { Text = "输入：", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _txtInput = new TextBox { Width = 300, Font = new Font("Consolas", 11F), Text = "255" };
            top.Controls.Add(_txtInput);
            top.Controls.Add(new Label { Text = " 源进制：", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _cmbBase = new ComboBox { Width = 70, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbBase.Items.AddRange(new object[] { "2", "8", "10", "16" });
            _cmbBase.SelectedIndex = 2;
            top.Controls.Add(_cmbBase);
            _chkSigned = new CheckBox { Text = "十进制输入按有符号(long)解释", AutoSize = true, Padding = new Padding(8, 8, 0, 0), Checked = true };
            top.Controls.Add(_chkSigned);

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(10, 4, 10, 4) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 4; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            _txtBin = AddRow(grid, 0, "二进制 (2)");
            _txtOct = AddRow(grid, 1, "八进制 (8)");
            _txtDec = AddRow(grid, 2, "十进制 (10)");
            _txtHex = AddRow(grid, 3, "十六进制 (16)");

            var bitPanel = new Panel { Dock = DockStyle.Bottom, Height = 88 };
            var lblTitle = new Label { Dock = DockStyle.Top, Height = 20, Text = "位运算小工具（整数）：", ForeColor = Color.Gray, Padding = new Padding(10, 0, 0, 0) };
            var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(10, 2, 0, 0) };
            var txtA = NumBox("12");
            var txtB = NumBox("10");
            var lblAnd = ResBox();
            var lblOr = ResBox();
            var lblXor = ResBox();
            row1.Controls.Add(new Label { Text = "A", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row1.Controls.Add(txtA);
            row1.Controls.Add(new Label { Text = "B", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row1.Controls.Add(txtB);
            row1.Controls.Add(new Label { Text = "与", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row1.Controls.Add(lblAnd);
            row1.Controls.Add(new Label { Text = "或", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row1.Controls.Add(lblOr);
            row1.Controls.Add(new Label { Text = "异或", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row1.Controls.Add(lblXor);

            var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 30, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(10, 0, 0, 0) };
            var numShift = NumBox("2");
            var lblShift = new Label { Width = 320, AutoSize = false, Height = 26, Padding = new Padding(0, 6, 0, 0), Font = new Font("Consolas", 9.5F), ForeColor = Color.FromArgb(40, 90, 160) };
            row2.Controls.Add(new Label { Text = "移位", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            row2.Controls.Add(numShift);
            row2.Controls.Add(lblShift);

            bitPanel.Controls.Add(row2);
            bitPanel.Controls.Add(row1);
            bitPanel.Controls.Add(lblTitle);

            EventHandler recalcBit = (s, e) =>
            {
                long a, b, sh;
                if (!long.TryParse(txtA.Text.Trim(), out a) || !long.TryParse(txtB.Text.Trim(), out b) || !long.TryParse(numShift.Text.Trim(), out sh) || sh < 0 || sh > 63)
                {
                    lblAnd.Text = lblOr.Text = lblXor.Text = "?";
                    lblShift.Text = "移位数需在 0-63";
                    return;
                }
                lblAnd.Text = (a & b).ToString();
                lblOr.Text = (a | b).ToString();
                lblXor.Text = (a ^ b).ToString();
                long shl, shr;
                try { shl = checked(a << (int)sh); } catch { shl = a; }
                shr = a >> (int)sh;
                lblShift.Text = string.Format("A << {0} = {1}    A >> {0} = {2}", sh, shl, shr);
            };
            txtA.TextChanged += recalcBit;
            txtB.TextChanged += recalcBit;
            numShift.TextChanged += recalcBit;
            recalcBit(null, null);

            Controls.Add(grid);
            Controls.Add(bitPanel);
            Controls.Add(top);

            _txtInput.TextChanged += (s, e) => Convert();
            _cmbBase.SelectedIndexChanged += (s, e) => Convert();
            _chkSigned.CheckedChanged += (s, e) => Convert();
            Convert();
        }

        static TextBox NumBox(string v) { return new TextBox { Width = 70, Text = v, Font = new Font("Consolas", 9.5F) }; }

        static Label ResBox() { return new Label { Width = 90, AutoSize = false, Height = 26, Padding = new Padding(2, 6, 0, 0), Font = new Font("Consolas", 9.5F), BackColor = Color.WhiteSmoke }; }

        static TextBox AddRow(TableLayoutPanel g, int r, string label)
        {
            g.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(2, 12, 0, 0) }, 0, r);
            var txt = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Font = new Font("Consolas", 11F), BackColor = Color.White, Margin = new Padding(4, 6, 4, 6) };
            g.Controls.Add(txt, 1, r);
            return txt;
        }

        void Convert()
        {
            string input = _txtInput.Text.Trim();
            if (input.Length == 0) { SetAll("", "", "", ""); return; }
            int b = int.Parse(_cmbBase.SelectedItem.ToString());

            try
            {
                if (b == 10)
                {
                    if (_chkSigned.Checked)
                    {
                        long v = long.Parse(input, NumberStyles.Integer, CultureInfo.InvariantCulture);
                        SetAll(ToBase(v, 2), ToBase(v, 8), v.ToString(), ToBase(v, 16).ToUpper());
                    }
                    else
                    {
                        ulong v = ulong.Parse(input, CultureInfo.InvariantCulture);
                        SetAll(ToBaseU(v, 2), ToBaseU(v, 8), v.ToString(), ToBaseU(v, 16).ToUpper());
                    }
                }
                else
                {
                    // 非 10 进制：整数部分 BigInteger 精确转换，小数部分乘基取整（12 位）
                    bool neg = input.StartsWith("-");
                    string body = neg ? input.Substring(1) : input;
                    string[] seg = body.Split('.');
                    if (seg.Length > 2) throw new FormatException("小数点过多");
                    if (seg[0].Length == 0 && (seg.Length == 1 || seg[1].Length == 0)) throw new FormatException("缺少数字");
                    BigInteger intPart = ParseBig(seg.Length > 0 ? seg[0] : "", b);
                    BigInteger frac = 0, scale = 1;
                    string fracStr = seg.Length == 2 ? seg[1] : "";
                    if (fracStr.Length > 12) { fracStr = fracStr.Substring(0, 12); }
                    foreach (char c in fracStr)
                    {
                        int d = DigitVal(c);
                        if (d < 0 || d >= b) throw new FormatException("进制 " + b + " 下无效字符 \"" + c + "\"");
                        frac = frac * b + d;
                        scale *= b;
                    }
                    double f = scale > 1 ? (double)frac / (double)scale : 0.0;
                    string bin = ToBaseBig(intPart, 2) + FracInBase(f, 2);
                    string oct = ToBaseBig(intPart, 8) + FracInBase(f, 8);
                    string hex = ToBaseBig(intPart, 16).ToUpper() + FracInBase(f, 16).ToUpper();
                    string dec = (neg ? "-" : "") + intPart.ToString() + (f > 0 ? f.ToString("+0.############", CultureInfo.InvariantCulture) : "");
                    string prefix = neg ? "-" : "";
                    SetAll(prefix + bin, prefix + oct, dec, prefix + hex);
                }
            }
            catch (Exception ex)
            {
                SetAll("✗ " + ex.Message, "", "", "");
            }
        }

        static BigInteger ParseBig(string s, int b)
        {
            var v = new BigInteger(0);
            foreach (char c in s)
            {
                int d = DigitVal(c);
                if (d < 0 || d >= b) throw new FormatException("进制 " + b + " 下无效字符 \"" + c + "\"");
                v = v * b + d;
            }
            return v;
        }

        static int DigitVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        static string ToBaseBig(BigInteger v, int b)
        {
            if (v.IsZero) return "0";
            var sb = new StringBuilder();
            var bb = new BigInteger(b);
            while (v > 0)
            {
                BigInteger rem;
                v = BigInteger.DivRem(v, bb, out rem);
                sb.Insert(0, "0123456789abcdef"[(int)rem]);
            }
            return sb.ToString();
        }

        static string ToBase(long v, int b)
        {
            if (v == 0) return "0";
            bool neg = v < 0;
            ulong u = neg ? (ulong)(-(v + 1)) + 1 : (ulong)v;
            var sb = new StringBuilder();
            while (u > 0) { sb.Insert(0, "0123456789abcdef"[(int)(u % (ulong)b)]); u /= (ulong)b; }
            if (neg) sb.Insert(0, "-");
            return sb.ToString();
        }

        static string ToBaseU(ulong u, int b)
        {
            if (u == 0) return "0";
            var sb = new StringBuilder();
            while (u > 0) { sb.Insert(0, "0123456789abcdef"[(int)(u % (ulong)b)]); u /= (ulong)b; }
            return sb.ToString();
        }

        static string FracInBase(double f, int b)
        {
            if (f <= 0) return "";
            var sb = new StringBuilder(".");
            for (int i = 0; i < 12 && f > 1e-12; i++)
            {
                f *= b;
                int d = (int)f;
                if (d >= b) d = b - 1;
                sb.Append("0123456789abcdef"[d]);
                f -= d;
            }
            return sb.Length > 1 ? sb.ToString() : "";
        }

        void SetAll(string bin, string oct, string dec, string hex)
        {
            _txtBin.Text = bin;
            _txtOct.Text = oct;
            _txtDec.Text = dec;
            _txtHex.Text = hex;
        }
    }
}
