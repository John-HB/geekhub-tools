using System;
using System.Drawing;
using System.Windows.Forms;

namespace TubeWeight
{
    public class MainForm : Form
    {
        ComboBox cboMaterial;
        TextBox txtDensity, txtOD, txtWall, txtLen;
        Label lblErr, lblResult;

        // 材质预设密度 g/cm³
        static readonly string[] MatNames = { "钢 (7.85)", "不锈钢 (7.93)", "铝 (2.70)", "铜 (8.90)", "黄铜 (8.50)", "钛 (4.51)", "自定义密度" };
        static readonly double[] MatDensity = { 7.85, 7.93, 2.70, 8.90, 8.50, 4.51, 0 };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "管材重量计算";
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
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // 材质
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

            // 规格
            var pnDim = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnDim.Controls.Add(new Label { Text = "外径 mm：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtOD = new TextBox { Width = 90, Text = "57" };
            pnDim.Controls.Add(txtOD);
            pnDim.Controls.Add(new Label { Text = "  壁厚 mm：", AutoSize = true, Margin = new Padding(8, 6, 3, 0) });
            txtWall = new TextBox { Width = 90, Text = "3.5" };
            pnDim.Controls.Add(txtWall);
            pnDim.Controls.Add(new Label { Text = "  长度 mm：", AutoSize = true, Margin = new Padding(8, 6, 3, 0) });
            txtLen = new TextBox { Width = 100, Text = "6000" };
            pnDim.Controls.Add(txtLen);
            root.Controls.Add(pnDim);

            var btn = new Button { Text = "计算重量", Width = 110, Margin = new Padding(0, 6, 0, 6) };
            btn.Click += (s, e) => Calc();
            root.Controls.Add(btn);

            // 示例快捷链接
            var pnEx = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 2) };
            pnEx.Controls.Add(new Label { Text = "示例：", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(3, 4, 3, 0) });
            var lbEx1 = new LinkLabel { Text = "钢管 57×3.5×6000", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(4, 4, 4, 0) };
            lbEx1.Click += (s, e) =>
            {
                cboMaterial.SelectedIndex = 0;
                txtOD.Text = "57"; txtWall.Text = "3.5"; txtLen.Text = "6000";
                Calc();
            };
            pnEx.Controls.Add(lbEx1);
            var lbEx2 = new LinkLabel { Text = "铝管 25×2×1000", AutoSize = true, LinkColor = Color.RoyalBlue, Margin = new Padding(8, 4, 4, 0) };
            lbEx2.Click += (s, e) =>
            {
                cboMaterial.SelectedIndex = 2;
                txtOD.Text = "25"; txtWall.Text = "2"; txtLen.Text = "1000";
                Calc();
            };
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
                Text = "公式：每米重量 kg/m = π/4 × (D²−d²) × ρ，D、d 为外内径(m)，ρ 为密度(g/cm³) ×0.001。\r\n内径 d = 外径 − 2×壁厚。结果仅供参考，实际以称重为准。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 0)
            };
            root.Controls.Add(lblNote);

            foreach (TextBox t in new[] { txtOD, txtWall, txtLen, txtDensity })
                t.TextChanged += (s, e) => ClearErr();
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
            double density, od, wall, len;
            if (!double.TryParse(txtDensity.Text.Trim(), out density) || density <= 0)
            {
                ShowErr("请输入有效的密度（大于 0 的数字）"); return;
            }
            if (!double.TryParse(txtOD.Text.Trim(), out od) || od <= 0)
            {
                ShowErr("请输入有效的外径（大于 0 的数字）"); return;
            }
            if (!double.TryParse(txtWall.Text.Trim(), out wall) || wall <= 0)
            {
                ShowErr("请输入有效的壁厚（大于 0 的数字）"); return;
            }
            if (wall * 2 >= od)
            {
                ShowErr("壁厚过大：2×壁厚必须小于外径"); return;
            }
            if (!double.TryParse(txtLen.Text.Trim(), out len) || len <= 0)
            {
                ShowErr("请输入有效的长度（大于 0 的数字）"); return;
            }

            double d = od - 2 * wall; // 内径 mm
            // 每米重量：截面积 m² × 1m × 密度转换（g/cm³ → kg/m³ ×1000）
            double areaM2 = Math.PI / 4.0 * (Math.Pow(od / 1000.0, 2) - Math.Pow(d / 1000.0, 2));
            double perMeter = areaM2 * density * 1000.0; // kg/m
            double total = perMeter * len / 1000.0;

            string matName = MatNames[cboMaterial.SelectedIndex].Split(' ')[0];
            lblResult.Text = string.Format("每米重量：{0:0.####} kg/m   内径 d = {1:0.##} mm\r\n总长 {2:0.###} m 合计：{3:0.###} kg   （{4}）",
                perMeter, d, len / 1000.0, total, matName);
            lblErr.Visible = false;
        }
    }
}
