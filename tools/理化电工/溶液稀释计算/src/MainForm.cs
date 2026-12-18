using System;
using System.Drawing;
using System.Windows.Forms;

namespace Dilution
{
    public class MainForm : Form
    {
        ComboBox cboTarget;
        TextBox txtC1, txtV1, txtC2, txtV2;
        ComboBox cboVUnit;
        Label lblErr, lblResult;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "溶液稀释计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 440);
            MinimumSize = new Size(500, 400);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 求哪一项
            var pnT = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 4) };
            pnT.Controls.Add(new Label { Text = "要求解的项：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            cboTarget = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            cboTarget.Items.AddRange(new object[] { "C1（原浓度）", "V1（原体积）", "C2（稀释后浓度）", "V2（稀释后体积）" });
            cboTarget.SelectedIndex = 2;
            pnT.Controls.Add(cboTarget);
            root.Controls.Add(pnT);

            // 四项输入
            var pnIn1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnIn1.Controls.Add(new Label { Text = "C1 = ", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtC1 = new TextBox { Width = 110 };
            pnIn1.Controls.Add(txtC1);
            pnIn1.Controls.Add(new Label { Text = "   V1 = ", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtV1 = new TextBox { Width = 110 };
            pnIn1.Controls.Add(txtV1);
            root.Controls.Add(pnIn1);

            var pnIn2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnIn2.Controls.Add(new Label { Text = "C2 = ", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtC2 = new TextBox { Width = 110 };
            pnIn2.Controls.Add(txtC2);
            pnIn2.Controls.Add(new Label { Text = "   V2 = ", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtV2 = new TextBox { Width = 110 };
            pnIn2.Controls.Add(txtV2);
            root.Controls.Add(pnIn2);

            // 体积单位 + 计算按钮
            var pnU = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnU.Controls.Add(new Label { Text = "体积单位：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            cboVUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80 };
            cboVUnit.Items.AddRange(new object[] { "mL", "L" });
            cboVUnit.SelectedIndex = 0;
            pnU.Controls.Add(cboVUnit);
            pnU.Controls.Add(new Label { Text = "  （C 单位为 mol/L 或 g/L，两浓度须同单位）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(pnU);

            var btn = new Button { Text = "计算", Width = 110, Margin = new Padding(0, 4, 0, 4) };
            btn.Click += (s, e) => Calc();
            root.Controls.Add(btn);

            // 示例：求 V2（2 mol/L 500 mL 稀到 0.5 mol/L 需多少体积）
            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例（求 V2）：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            var lbEx = new LinkLabel { Text = "C1=2, V1=500, C2=0.5", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
            lbEx.Click += (s, e) =>
            {
                cboTarget.SelectedIndex = 3;
                txtC1.Text = "2"; txtV1.Text = "500"; txtC2.Text = "0.5"; txtV2.Text = "";
                Calc();
            };
            pnEx.Controls.Add(lbEx);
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
                Text = "稀释公式：C1 × V1 = C2 × V2（稀释前后溶质的量不变）。\r\nC 用 mol/L 或 g/L 均可（两项浓度须同单位）；V 用 mL 或 L 均可（等式两端自动一致）。\r\n未填写的项即求解项，其余三项必须都有有效数值。结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            txtC1.TextChanged += (s, e) => ClearErr();
            txtV1.TextChanged += (s, e) => ClearErr();
            txtC2.TextChanged += (s, e) => ClearErr();
            txtV2.TextChanged += (s, e) => ClearErr();
            cboTarget.SelectedIndexChanged += (s, e) => ClearErr();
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

        // 读取三项已知值并解第四项；target: 0=C1 1=V1 2=C2 3=V2
        void Calc()
        {
            int target = cboTarget.SelectedIndex;
            var boxes = new[] { txtC1, txtV1, txtC2, txtV2 };
            var names = new[] { "C1", "V1", "C2", "V2" };

            // 求解项必须留空
            if (!string.IsNullOrWhiteSpace(boxes[target].Text))
            {
                ShowErr("求解项 " + names[target] + " 的输入框应留空，请清空后再计算"); return;
            }

            double[] vals = new double[4];
            for (int i = 0; i < 4; i++)
            {
                if (i == target) continue;
                if (!double.TryParse(boxes[i].Text.Trim(), out vals[i]) || vals[i] <= 0)
                {
                    ShowErr(names[i] + " 请输入大于 0 的有效数值"); return;
                }
            }

            double c1 = vals[0], v1 = vals[1], c2 = vals[2], v2 = vals[3];
            string vu = cboVUnit.Text;
            double result;
            string formula, unit;
            switch (target)
            {
                case 0: // C1 = C2*V2/V1
                    result = c2 * v2 / v1;
                    formula = "C1 = C2·V2 / V1";
                    unit = "mol/L 或 g/L（与 C2 同单位）";
                    break;
                case 1: // V1 = C2*V2/C1
                    result = c2 * v2 / c1;
                    formula = "V1 = C2·V2 / C1";
                    unit = vu;
                    break;
                case 2: // C2 = C1*V1/V2
                    result = c1 * v1 / v2;
                    formula = "C2 = C1·V1 / V2";
                    unit = "mol/L 或 g/L（与 C1 同单位）";
                    break;
                default: // V2 = C1*V1/C2
                    result = c1 * v1 / c2;
                    formula = "V2 = C1·V1 / C2";
                    unit = vu;
                    break;
            }
            lblResult.Text = string.Format("{0} = {1:0.####} {2}", formula, result, unit);
            // 求 V2 时附带提示需加水量
            if (target == 3)
            {
                double knownV1 = vals[1];
                if (result > knownV1)
                    lblResult.Text += string.Format("\r\n需加水 ≈ {0:0.####} {1}（V2 − V1）", result - knownV1, vu);
                else
                    lblResult.Text += "\r\n提示：V2 ≤ V1，这不是稀释（需浓缩），请检查输入";
            }
            lblResult.Text += "\r\n（C1V1=C2V2，结果仅供参考）";
            lblErr.Visible = false;
        }
    }
}
