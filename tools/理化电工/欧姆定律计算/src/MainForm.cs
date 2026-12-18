using System;
using System.Drawing;
using System.Windows.Forms;

namespace OhmCalc
{
    public class MainForm : Form
    {
        TextBox txtU, txtI, txtR, txtP;
        Label lblErr, lblResult;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "欧姆定律计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 470);
            MinimumSize = new Size(500, 420);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 公式圆环图提示（文本版：上 U，左 I，右 P，下 R）
            var lblRing = new Label
            {
                Text = "      U（电压 V）\r\n   ／         ＼\r\nI（A）        P（W）\r\n   ＼         ／\r\n      R（电阻 Ω）\r\n口诀：横线相除、竖线相乘（U=I·R，I=U/R；U·I=P，P/I=U，P/U=I）",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 2)
            };
            root.Controls.Add(lblRing);

            // 四项输入
            var pn1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pn1.Controls.Add(new Label { Text = "U (V)：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtU = new TextBox { Width = 110 };
            pn1.Controls.Add(txtU);
            pn1.Controls.Add(new Label { Text = "   I (A)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtI = new TextBox { Width = 110 };
            pn1.Controls.Add(txtI);
            root.Controls.Add(pn1);

            var pn2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pn2.Controls.Add(new Label { Text = "R (Ω)：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtR = new TextBox { Width = 110 };
            pn2.Controls.Add(txtR);
            pn2.Controls.Add(new Label { Text = "   P (W)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtP = new TextBox { Width = 110 };
            pn2.Controls.Add(txtP);
            root.Controls.Add(pn2);

            var btn = new Button { Text = "计算", Width = 110, Margin = new Padding(0, 4, 0, 4) };
            btn.Click += (s, e) => Calc();
            root.Controls.Add(btn);

            // 示例快捷链接
            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            var lbEx = new LinkLabel { Text = "U=220, R=44", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
            lbEx.Click += (s, e) => { txtU.Text = "220"; txtR.Text = "44"; txtI.Text = ""; txtP.Text = ""; Calc(); };
            pnEx.Controls.Add(lbEx);
            var lbEx2 = new LinkLabel { Text = "I=0.5, R=100", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
            lbEx2.Click += (s, e) => { txtI.Text = "0.5"; txtR.Text = "100"; txtU.Text = ""; txtP.Text = ""; Calc(); };
            pnEx.Controls.Add(lbEx2);
            root.Controls.Add(pnEx);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            lblResult = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult);

            var lblNote = new Label
            {
                Text = "输入任意两项（其余留空）即可求出另两项。多解情形按输入优先级 U > I > R > P 选用。\r\n常用公式：U=I·R，I=U/R，R=U/I，P=U·I=I²R=U²/R。\r\n结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            txtU.TextChanged += (s, e) => ClearErr();
            txtI.TextChanged += (s, e) => ClearErr();
            txtR.TextChanged += (s, e) => ClearErr();
            txtP.TextChanged += (s, e) => ClearErr();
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
            double? u, i, r, p;
            string bad;
            Read(txtU, out u, out bad); if (bad != null) { ShowErr(bad); return; }
            Read(txtI, out i, out bad); if (bad != null) { ShowErr(bad); return; }
            Read(txtR, out r, out bad); if (bad != null) { ShowErr(bad); return; }
            Read(txtP, out p, out bad); if (bad != null) { ShowErr(bad); return; }

            int filled = (u.HasValue ? 1 : 0) + (i.HasValue ? 1 : 0) + (r.HasValue ? 1 : 0) + (p.HasValue ? 1 : 0);
            if (filled != 2)
            {
                ShowErr(filled < 2 ? "请填入任意两项" : "只允许填两项，请清空多余的输入"); return;
            }

            // 输入优先级 U > I > R > P：先尽量定出 U、I，再补 R、P
            // U、I 都未知时由 (R,P) 求：P = I²R → I = √(P/R)，U = I·R
            if (!u.HasValue && !i.HasValue)
            {
                if (r.Value <= 0) { ShowErr("R 必须大于 0"); return; }
                i = Math.Sqrt(p.Value / r.Value);
                u = i.Value * r.Value;
                lblResult.Text = string.Format("I = √(P/R) ≈ {0:0.####} A\r\nU = I·R ≈ {1:0.####} V\r\n（R = {2:0.####} Ω，P = {3:0.####} W）", i, u, r, p);
                lblErr.Visible = false;
                return;
            }
            if (!u.HasValue)
            {
                // 已知 I，由 I 和 (R 或 P) 求 U，顺带补出另一项
                u = r.HasValue ? i.Value * r.Value : p.Value / i.Value;
                if (!r.HasValue) r = u.Value / i.Value;
            }
            if (!i.HasValue)
            {
                if (r.HasValue && r.Value > 0) i = u.Value / r.Value;
                else { i = p.Value / u.Value; if (!r.HasValue) r = u.Value / i.Value; }
            }
            if (!r.HasValue && u.HasValue && i.HasValue) r = u.Value / i.Value;
            if (!p.HasValue && u.HasValue && i.HasValue) p = u.Value * i.Value;
            if (r.HasValue && r.Value <= 0) { ShowErr("R 必须大于 0"); return; }

            lblResult.Text = string.Format("U ≈ {0:0.####} V    I ≈ {1:0.####} A\r\nR ≈ {2:0.####} Ω    P ≈ {3:0.####} W",
                u, i, r, p);
            lblErr.Visible = false;
        }

        // 解析输入框：空 → null；非法 → err 非空
        void Read(TextBox t, out double? val, out string err)
        {
            val = null;
            err = null;
            if (string.IsNullOrWhiteSpace(t.Text)) return;
            double v;
            if (!double.TryParse(t.Text.Trim(), out v))
            {
                err = "请输入有效数字（不能为负或非法字符）";
                return;
            }
            if (v < 0) { err = "数值不能为负"; return; }
            val = v;
        }
    }
}
