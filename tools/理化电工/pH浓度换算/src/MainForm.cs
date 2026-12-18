using System;
using System.Drawing;
using System.Windows.Forms;

namespace PhCalc
{
    public class MainForm : Form
    {
        RadioButton rbPh, rbH, rbOh;
        TextBox txtInput;
        Label lblErr, lblResult;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "pH浓度换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 430);
            MinimumSize = new Size(500, 380);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 输入类型
            var pnT = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnT.Controls.Add(new Label { Text = "输入类型：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            rbPh = new RadioButton { Text = "pH 值", AutoSize = true, Checked = true };
            rbH = new RadioButton { Text = "[H+] (mol/L)", AutoSize = true };
            rbOh = new RadioButton { Text = "[OH-] (mol/L)", AutoSize = true };
            foreach (var rb in new[] { rbPh, rbH, rbOh }) pnT.Controls.Add(rb);
            root.Controls.Add(pnT);

            var pnV = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnV.Controls.Add(new Label { Text = "输入值：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtInput = new TextBox { Width = 200 };
            pnV.Controls.Add(txtInput);
            var btn = new Button { Text = "换算", Width = 90 };
            btn.Click += (s, e) => Calc();
            pnV.Controls.Add(btn);
            root.Controls.Add(pnV);

            // 示例快捷链接
            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            var exes = new[] { "7", "1e-3", "2.5" };
            var tips = new[] { "pH=7", "[H+]=1e-3", "pH=2.5" };
            for (int i = 0; i < exes.Length; i++)
            {
                int idx = i;
                var lb = new LinkLabel { Text = tips[idx], AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
                lb.Click += (s, e) =>
                {
                    rbPh.Checked = idx == 0 || idx == 2;
                    rbH.Checked = idx == 1;
                    txtInput.Text = exes[idx];
                    Calc();
                };
                pnEx.Controls.Add(lb);
            }
            root.Controls.Add(pnEx);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            lblResult = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult);

            var lblNote = new Label
            {
                Text = "换算关系（25 °C，Kw = 1×10⁻¹⁴）：\r\n  [H+] = 10^(−pH)      pH = −lg[H+]\r\n  [H+] × [OH-] = Kw = 1×10⁻¹⁴      [OH-] = Kw / [H+]\r\npH 输入范围 0~14；[H+]、[OH-] 支持 1e-7 这类科学计数法写法。\r\n结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            foreach (Control c in new Control[] { rbPh, rbH, rbOh })
                c.Click += (s, e) => ClearErr();
            txtInput.TextChanged += (s, e) => ClearErr();
        }

        void ClearErr()
        {
            lblErr.Visible = false;
            lblResult.Text = "";
        }

        void ShowErr(string msg)
        {
            lblErr.Text = msg;
            lblErr.Visible = true;
            lblResult.Text = "";
        }

        void Calc()
        {
            string s = txtInput.Text.Trim().Replace("×10^", "E").Replace("×10-", "E-");
            if (s.Length == 0)
            {
                ShowErr("请输入数值"); return;
            }

            double ph, h, oh;
            if (rbPh.Checked)
            {
                if (!double.TryParse(s, out ph) || ph < 0 || ph > 14)
                {
                    ShowErr("pH 请输入 0~14 之间的数值"); return;
                }
                h = Math.Pow(10, -ph);
                oh = 1e-14 / h;
            }
            else if (rbH.Checked)
            {
                if (!TryParseSci(s, out h) || h <= 0)
                {
                    ShowErr("[H+] 请输入大于 0 的有效数值（可写 1e-7 等科学计数法）"); return;
                }
                ph = -Math.Log10(h);
                oh = 1e-14 / h;
                if (ph < -1.5 || ph > 15.5)
                {
                    ShowErr("[H+] 超出常见范围（对应 pH 约 -1.5~15.5）"); return;
                }
            }
            else
            {
                if (!TryParseSci(s, out oh) || oh <= 0)
                {
                    ShowErr("[OH-] 请输入大于 0 的有效数值（可写 1e-7 等科学计数法）"); return;
                }
                h = 1e-14 / oh;
                ph = -Math.Log10(h);
                if (ph < -1.5 || ph > 15.5)
                {
                    ShowErr("[OH-] 超出常见范围（对应 pH 约 -1.5~15.5）"); return;
                }
            }

            string acid = ph < 6.5 ? "（酸性）" : ph > 7.5 ? "（碱性）" : "（近中性）";
            lblResult.Text = string.Format("pH ≈ {0:0.###}  {1}\r\n[H+] ≈ {2} mol/L\r\n[OH-] ≈ {3} mol/L",
                ph, acid, Sci(h), Sci(oh));
            lblErr.Visible = false;
        }

        // 支持科学计数法解析（1e-7、1E-7、1×10^-7 基本形式）
        bool TryParseSci(string s, out double v)
        {
            string t = s.Replace("×10^", "e").Replace("×10-", "e-").Replace("E", "e").Replace("Ｅ", "e");
            return double.TryParse(t, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out v);
        }

        // 科学计数法格式显示
        string Sci(double v)
        {
            if (v == 0) return "0";
            var exp = (int)Math.Floor(Math.Log10(Math.Abs(v)));
            var mant = v / Math.Pow(10, exp);
            if (exp >= -3 && exp <= 4)
                return v.ToString("0.######");
            return string.Format("{0:0.####}×10^{1}", mant, exp);
        }
    }
}
