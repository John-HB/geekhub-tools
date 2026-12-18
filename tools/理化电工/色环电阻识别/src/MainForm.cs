using System;
using System.Drawing;
using System.Windows.Forms;

namespace ResistorColor
{
    public class MainForm : Form
    {
        TabControl tabs;
        // 正向页控件
        Label lblResult1, lblErr1;
        // 反向页控件
        ComboBox cboCount2;
        TextBox txtRes;
        ComboBox cboTol2;
        Label lblResult2, lblErr2;
        Panel pv2a, pv2b, pv2c, pv2d, pv2e;

        // 色码表：名称 → (数字, 倍率, 误差%)，倍率 = 10^x
        static readonly string[] ColorNames = { "黑", "棕", "红", "橙", "黄", "绿", "蓝", "紫", "灰", "白", "金", "银", "无色" };
        static readonly int[] Digit = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, -1, -1, -1 };
        static readonly int[] Exp = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, -1, -2, -1 };
        static readonly double[] Tol = { -1, 1, -1, -1, -1, 0.5, 0.25, 0.1, -1, -1, 5, 10, 20 };
        static readonly Color[] UiColor =
        {
            Color.Black, Color.Brown, Color.Red, Color.Orange, Color.Gold, Color.Green,
            Color.Blue, Color.Purple, Color.Gray, Color.White, Color.Goldenrod, Color.Silver, Color.FromArgb(240,240,240)
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "色环电阻识别";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(640, 500);
            MinimumSize = new Size(560, 440);
            StartPosition = FormStartPosition.CenterScreen;

            tabs = new TabControl { Dock = DockStyle.Fill };
            var tab1 = new TabPage("色环 → 阻值");
            var tab2 = new TabPage("阻值 → 色环");
            tabs.TabPages.Add(tab1);
            tabs.TabPages.Add(tab2);
            Controls.Add(tabs);

            BuildForwardTab(tab1);
            BuildReverseTab(tab2);
        }

        // 正向：色环下拉 → 阻值
        void BuildForwardTab(TabPage page)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            page.Controls.Add(root);

            var pnMode = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 6) };
            pnMode.Controls.Add(new Label { Text = "环数：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            var cboCount = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            cboCount.Items.AddRange(new object[] { "4 环电阻", "5 环电阻" });
            cboCount.SelectedIndex = 0;
            pnMode.Controls.Add(cboCount);
            root.Controls.Add(pnMode);

            var pnBands = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            var combos = new ComboBox[5];
            var swatches = new Panel[5];
            var titles = new[] { "第1位数字", "第2位数字", "第3位数字(5环)", "倍率", "误差" };
            for (int k = 0; k < 5; k++)
            {
                var holder = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(4, 0, 4, 0) };
                holder.Controls.Add(new Label { Text = titles[k], AutoSize = true, Margin = new Padding(0, 0, 0, 2) });
                swatches[k] = new Panel { Size = new Size(110, 14), BackColor = Color.Black };
                holder.Controls.Add(swatches[k]);
                combos[k] = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
                foreach (var cn in ColorNames)
                    combos[k].Items.Add(cn + DigitSuffix(k, cn));
                combos[k].SelectedIndexChanged += (s, e) => RefreshForward(combos, swatches, cboCount, lblResult1, lblErr1);
                holder.Controls.Add(combos[k]);
                pnBands.Controls.Add(holder);
            }
            // 默认值：4环 = 棕黑红金 → 1kΩ ±5%
            combos[0].SelectedIndex = 1;
            combos[1].SelectedIndex = 0;
            combos[2].SelectedIndex = 0;
            combos[3].SelectedIndex = 2;
            combos[4].SelectedIndex = 10;
            root.Controls.Add(pnBands);

            lblErr1 = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr1);

            lblResult1 = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult1);

            var lblTbl = new Label
            {
                Text = "色码表：黑0 棕1 红2 橙3 黄4 绿5 蓝6 紫7 灰8 白9；倍率：黑×1 棕×10 红×100 橙×1k 黄×10k 绿×100k 蓝×1M 紫×10M 灰×100M 白×1G 金×0.1 银×0.01；误差：棕±1% 红±2% 绿±0.5% 蓝±0.25% 紫±0.1% 金±5% 银±10% 无色±20%",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };
            root.Controls.Add(lblTbl);

            cboCount.SelectedIndexChanged += (s, e) => RefreshForward(combos, swatches, cboCount, lblResult1, lblErr1);
            RefreshForward(combos, swatches, cboCount, lblResult1, lblErr1);
        }

        // 数字位下拉项附注可用性
        string DigitSuffix(int band, string cn)
        {
            if (band == 3) // 倍率
            {
                int idx = Array.IndexOf(ColorNames, cn);
                if (Exp[idx] == -1) return "（无倍率）";
                return Exp[idx] >= 0 ? string.Format("（×1e{0}）", Exp[idx]) : string.Format("（×1e{0}）", Exp[idx]);
            }
            if (band == 4) // 误差
            {
                int idx = Array.IndexOf(ColorNames, cn);
                if (Tol[idx] < 0) return "（无误差）";
                return string.Format("（±{0}%）", Tol[idx]);
            }
            if (band == 2) // 第三位仅 5 环有效
            {
                return "";
            }
            int d = Digit[Array.IndexOf(ColorNames, cn)];
            return d < 0 ? "（无效）" : "";
        }

        // 反向：阻值 → 色环
        void BuildReverseTab(TabPage page)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.Controls.Add(root);

            var pn1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pn1.Controls.Add(new Label { Text = "环数：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            cboCount2 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            cboCount2.Items.AddRange(new object[] { "4 环", "5 环" });
            cboCount2.SelectedIndex = 0;
            pn1.Controls.Add(cboCount2);
            pn1.Controls.Add(new Label { Text = "   阻值 (Ω)：", AutoSize = true, Margin = new Padding(10, 6, 3, 0) });
            txtRes = new TextBox { Width = 140 };
            pn1.Controls.Add(txtRes);
            pn1.Controls.Add(new Label { Text = "   误差等级：", AutoSize = true, Margin = new Padding(10, 6, 3, 0) });
            cboTol2 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            cboTol2.Items.AddRange(new object[] { "±0.1%（紫）", "±0.25%（蓝）", "±0.5%（绿）", "±1%（棕）", "±2%（红）", "±5%（金）", "±10%（银）", "±20%（无色）" });
            cboTol2.SelectedIndex = 5;
            pn1.Controls.Add(cboTol2);
            root.Controls.Add(pn1);

            var btn = new Button { Text = "给出色环", Width = 110, Margin = new Padding(0, 4, 0, 4) };
            btn.Click += (s, e) => Reverse();
            root.Controls.Add(btn);

            lblErr2 = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr2);

            // 色条预览
            var pnSw = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 6, 0, 6) };
            pv2a = new Panel { Size = new Size(80, 18), BackColor = Color.Black };
            pv2b = new Panel { Size = new Size(80, 18), BackColor = Color.Black };
            pv2c = new Panel { Size = new Size(80, 18), BackColor = Color.Black, Visible = false };
            pv2d = new Panel { Size = new Size(80, 18), BackColor = Color.Black };
            pv2e = new Panel { Size = new Size(80, 18), BackColor = Color.Black };
            pnSw.Controls.Add(pv2a); pnSw.Controls.Add(pv2b); pnSw.Controls.Add(pv2c); pnSw.Controls.Add(pv2d); pnSw.Controls.Add(pv2e);
            root.Controls.Add(pnSw);

            lblResult2 = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult2);

            var lblNote = new Label
            {
                Text = "阻值输入支持小数，如 4700、4.7k 写作 4700；工具自动选择合适倍率并给出各环颜色。\r\n从左向右依次为：第1位、第2位、（5环第3位）、倍率、误差。结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 0)
            };
            root.Controls.Add(lblNote);
        }

        void RefreshForward(ComboBox[] combos, Panel[] swatches, ComboBox cboCount, Label result, Label err)
        {
            bool five = cboCount.SelectedIndex == 1;
            combos[2].Visible = five;
            swatches[2].Visible = five;
            err.Visible = false;

            // 各下拉颜色预览
            for (int k = 0; k < 5; k++)
                swatches[k].BackColor = UiColor[combos[k].SelectedIndex];

            int d1 = Digit[combos[0].SelectedIndex];
            int d2 = Digit[combos[1].SelectedIndex];
            if (d1 < 0) { err.Text = "第1位不能选 " + ColorNames[combos[0].SelectedIndex]; err.Visible = true; result.Text = ""; return; }
            if (d2 < 0) { err.Text = "第2位不能选 " + ColorNames[combos[1].SelectedIndex]; err.Visible = true; result.Text = ""; return; }

            double mant = d1 * 10 + d2;
            if (five)
            {
                int d3 = Digit[combos[2].SelectedIndex];
                if (d3 < 0) { err.Text = "第3位不能选 " + ColorNames[combos[2].SelectedIndex]; err.Visible = true; result.Text = ""; return; }
                mant = mant * 10 + d3;
            }

            int eIdx = combos[3].SelectedIndex;
            if (Exp[eIdx] < 0) { err.Text = "倍率位请选黑~白或金、银"; err.Visible = true; result.Text = ""; return; }
            double val = mant * Math.Pow(10, Exp[eIdx]);

            int tIdx = combos[4].SelectedIndex;
            if (Tol[tIdx] < 0) { err.Text = "误差位请选有效色（金/银/无色等）"; err.Visible = true; result.Text = ""; return; }

            result.Text = string.Format("阻值 ≈ {0}   误差 ±{1}%", FmtRes(val), Tol[tIdx]);
        }

        void Reverse()
        {
            lblErr2.Visible = false;
            lblResult2.Text = "";
            double val;
            if (!double.TryParse(txtRes.Text.Trim(), out val) || val <= 0)
            {
                ShowErr2("请输入大于 0 的阻值（单位 Ω）"); return;
            }
            bool five = cboCount2.SelectedIndex == 1;

            // 拆尾数：5 环 3 位有效数字，4 环 2 位
            int sig = five ? 3 : 2;
            int exp = (int)Math.Floor(Math.Log10(val)) - (sig - 1);
            double mant = val / Math.Pow(10, exp);
            long m = (long)Math.Round(mant);
            // 处理进位（如 999.5 → 100）
            if (m >= (long)Math.Pow(10, sig)) { m /= 10; exp++; }

            if (exp < -2 || exp > 9)
            {
                ShowErr2("阻值超出色码倍率可表示范围（1×10⁻² ~ 9.9×10⁹ Ω）"); return;
            }

            // 有效数字拆位
            int[] digits = new int[sig];
            long tmp = m;
            for (int k = sig - 1; k >= 0; k--) { digits[k] = (int)(tmp % 10); tmp /= 10; }

            // 倍率色
            int multIdx = IndexOfExp(exp);
            if (multIdx < 0)
            {
                ShowErr2("该阻值无法用标准色码表示（倍率色缺失），请换用相近标称值"); return;
            }

            // 误差色
            double tol = new[] { 0.1, 0.25, 0.5, 1, 2, 5, 10, 20 }[cboTol2.SelectedIndex];
            int tolIdx = Array.FindIndex(Tol, t => Math.Abs(t - tol) < 0.001);

            int[] bandIdx = five
                ? new[] { digits[0], digits[1], digits[2], multIdx, tolIdx }
                : new[] { digits[0], digits[1], multIdx, tolIdx };

            var names = new System.Text.StringBuilder();
            for (int k = 0; k < bandIdx.Length; k++)
            {
                names.Append(ColorNames[bandIdx[k]]);
                if (k < bandIdx.Length - 1) names.Append(" - ");
            }

            // 预览色条：a=第1位 b=第2位 c=第3位(5环) d=倍率 e=误差
            pv2a.BackColor = UiColor[bandIdx[0]];
            pv2b.BackColor = UiColor[bandIdx[1]];
            pv2c.Visible = five;
            if (five) pv2c.BackColor = UiColor[bandIdx[2]];
            pv2d.BackColor = UiColor[bandIdx[five ? 3 : 2]];
            pv2e.BackColor = UiColor[bandIdx[five ? 4 : 3]];

            lblResult2.Text = string.Format("{0} 环：{1}   （阻值 {2} ±{3}%）",
                five ? 5 : 4, names, FmtRes(m * Math.Pow(10, exp)), tol);
        }

        void ShowErr2(string msg)
        {
            lblErr2.Text = msg;
            lblErr2.Visible = true;
            lblResult2.Text = "";
        }

        int IndexOfExp(int e)
        {
            for (int i = 0; i < Exp.Length; i++)
                if (Exp[i] == e && Digit[i] < 0) return i; // 金/银只有负指数
            for (int i = 0; i < Exp.Length; i++)
                if (Exp[i] == e && Digit[i] >= 0) return i;
            return -1;
        }

        // 阻值格式化
        string FmtRes(double v)
        {
            if (v >= 1e9) return (v / 1e9).ToString("0.###") + " GΩ";
            if (v >= 1e6) return (v / 1e6).ToString("0.###") + " MΩ";
            if (v >= 1e3) return (v / 1e3).ToString("0.###") + " kΩ";
            return v.ToString("0.###") + " Ω";
        }
    }
}
