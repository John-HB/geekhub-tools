using System;
using System.Drawing;
using System.Windows.Forms;

namespace PlateWeight
{
    public class MainForm : Form
    {
        ComboBox cboMaterial;
        TextBox txtDensity, txtLength, txtWidth, txtThick, txtQty;
        Label lblErr, lblResult;
        Button btnCalc;

        // 材质预设密度 g/cm³
        static readonly string[] MatNames = { "钢 (7.85)", "不锈钢 (7.93)", "铝 (2.70)", "铜 (8.90)", "黄铜 (8.50)", "钛 (4.51)", "自定义密度" };
        static readonly double[] MatDensity = { 7.85, 7.93, 2.70, 8.90, 8.50, 4.51, 0 };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "板材重量计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 430);
            MinimumSize = new Size(500, 380);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 材质行
            var pnMat = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnMat.Controls.Add(new Label { Text = "材质：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            cboMaterial = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            cboMaterial.Items.AddRange(MatNames);
            cboMaterial.SelectedIndex = 0;
            cboMaterial.SelectedIndexChanged += (s, e) =>
            {
                int i = cboMaterial.SelectedIndex;
                txtDensity.Text = i < MatDensity.Length - 1 ? MatDensity[i].ToString("0.00") : "";
                txtDensity.Enabled = i == MatDensity.Length - 1;
                ClearErr();
            };
            pnMat.Controls.Add(cboMaterial);
            pnMat.Controls.Add(new Label { Text = "  密度 g/cm³：", AutoSize = true, Margin = new Padding(8, 6, 3, 0) });
            txtDensity = new TextBox { Width = 80, Text = "7.85" };
            pnMat.Controls.Add(txtDensity);
            root.Controls.Add(pnMat);

            // 尺寸行
            var pnDim = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnDim.Controls.Add(new Label { Text = "长度 mm：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtLength = new TextBox { Width = 90, Text = "1000" };
            pnDim.Controls.Add(txtLength);
            pnDim.Controls.Add(new Label { Text = "  宽度 mm：", AutoSize = true, Margin = new Padding(8, 6, 3, 0) });
            txtWidth = new TextBox { Width = 90, Text = "500" };
            pnDim.Controls.Add(txtWidth);
            pnDim.Controls.Add(new Label { Text = "  厚度 mm：", AutoSize = true, Margin = new Padding(8, 6, 3, 0) });
            txtThick = new TextBox { Width = 90, Text = "3" };
            pnDim.Controls.Add(txtThick);
            root.Controls.Add(pnDim);

            // 数量行
            var pnQty = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnQty.Controls.Add(new Label { Text = "数量（块）：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtQty = new TextBox { Width = 90, Text = "1" };
            pnQty.Controls.Add(txtQty);
            btnCalc = new Button { Text = "计算重量", Width = 100 };
            btnCalc.Click += (s, e) => Calc();
            pnQty.Controls.Add(btnCalc);
            root.Controls.Add(pnQty);

            // 示例快捷链接
            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            var lbEx1 = new LinkLabel { Text = "钢板 1000×500×3 ×5块", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
            lbEx1.Click += (s, e) =>
            {
                cboMaterial.SelectedIndex = 0;
                txtLength.Text = "1000"; txtWidth.Text = "500"; txtThick.Text = "3"; txtQty.Text = "5";
                Calc();
            };
            pnEx.Controls.Add(lbEx1);
            var lbEx2 = new LinkLabel { Text = "铝板 500×400×2", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(8, 4, 4, 0) };
            lbEx2.Click += (s, e) =>
            {
                cboMaterial.SelectedIndex = 2;
                txtLength.Text = "500"; txtWidth.Text = "400"; txtThick.Text = "2"; txtQty.Text = "1";
                Calc();
            };
            pnEx.Controls.Add(lbEx2);
            root.Controls.Add(pnEx);

            // 错误提示
            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            // 结果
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
                Text = "公式：重量 kg = 长×宽×厚 (cm³) × 密度 (g/cm³) ÷ 1000。\r\n结果仅供参考，实际以称重为准。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            foreach (TextBox t in new[] { txtLength, txtWidth, txtThick, txtQty })
                t.TextChanged += (s, e) => ClearErr();
            txtDensity.TextChanged += (s, e) => ClearErr();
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
            double density, len, wid, thick;
            if (!double.TryParse(txtDensity.Text.Trim(), out density) || density <= 0)
            {
                ShowErr("请输入有效的密度（大于 0 的数字）"); return;
            }
            if (!double.TryParse(txtLength.Text.Trim(), out len) || len <= 0)
            {
                ShowErr("请输入有效的长度（大于 0 的数字）"); return;
            }
            if (!double.TryParse(txtWidth.Text.Trim(), out wid) || wid <= 0)
            {
                ShowErr("请输入有效的宽度（大于 0 的数字）"); return;
            }
            if (!double.TryParse(txtThick.Text.Trim(), out thick) || thick <= 0)
            {
                ShowErr("请输入有效的厚度（大于 0 的数字）"); return;
            }
            double qty;
            if (!double.TryParse(txtQty.Text.Trim(), out qty) || qty < 0)
            {
                ShowErr("请输入有效的数量（不小于 0 的数字，可有小数）"); return;
            }

            // 体积 cm³ = mm³ / 1000；重量 kg = cm³ × g/cm³ / 1000
            double volCm3 = len * wid * thick / 1000.0;
            double one = volCm3 * density / 1000.0;
            double total = one * qty;

            string matName = MatNames[cboMaterial.SelectedIndex].Split(' ')[0];
            lblResult.Text = string.Format("单块重量：{0:0.###} kg   （{1}，体积 {2:0.###} cm³）\r\n数量 {3:0.##} 块合计：{4:0.###} kg",
                one, matName, volCm3, qty, total);
            lblErr.Visible = false;
        }
    }
}
