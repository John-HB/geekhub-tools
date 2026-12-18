using System;
using System.Drawing;
using System.Windows.Forms;

namespace HardnessConv
{
    public class MainForm : Form
    {
        RadioButton rbHrc, rbHb, rbHv;
        TextBox txtValue;
        Label lblErr, lblResult;
        DataGridView grid;

        // 经验对照表（参照 GB/T 1172 常用段，约 2HRC 步进）：HRC | HB | HV
        static readonly double[] Hrc = { 20, 22, 24, 26, 28, 30, 32, 34, 36, 38, 40, 42, 44, 46, 48, 50, 52, 54, 56, 58, 60, 62, 64, 66, 68 };
        static readonly double[] Hb  = { 226, 234, 243, 258, 271, 286, 301, 319, 336, 353, 371, 391, 415, 436, 458, 481, 505, 532, 562, 596, 627, 661, 695, 726, 757 };
        static readonly double[] Hv  = { 238, 248, 260, 278, 292, 309, 326, 344, 363, 388, 414, 442, 474, 505, 542, 587, 634, 682, 731, 779, 832, 889, 947, 1005, 1063 };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "硬度近似换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(600, 640);
            MinimumSize = new Size(520, 500);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            // 已知硬度类型 + 值
            var pnType = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pnType.Controls.Add(new Label { Text = "已知硬度类型：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            rbHrc = new RadioButton { Text = "HRC（洛氏）", AutoSize = true, Checked = true };
            rbHb = new RadioButton { Text = "HB（布氏）", AutoSize = true };
            rbHv = new RadioButton { Text = "HV（维氏）", AutoSize = true };
            foreach (var rb in new[] { rbHrc, rbHb, rbHv })
                pnType.Controls.Add(rb);
            root.Controls.Add(pnType);

            var pnVal = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            pnVal.Controls.Add(new Label { Text = "硬度值：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtValue = new TextBox { Width = 100 };
            pnVal.Controls.Add(txtValue);
            var btn = new Button { Text = "换算", Width = 90 };
            btn.Click += (s, e) => Calc();
            pnVal.Controls.Add(btn);
            root.Controls.Add(pnVal);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 2, 0, 2), Visible = false };
            root.Controls.Add(lblErr);

            lblResult = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 4),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold)
            };
            root.Controls.Add(lblResult);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 8, 0, 0)
            };
            grid.Columns.Add("c0", "HRC (洛氏)");
            grid.Columns.Add("c1", "HB (布氏)");
            grid.Columns.Add("c2", "HV (维氏)");
            for (int i = 0; i < Hrc.Length; i++)
                grid.Rows.Add(Hrc[i].ToString("0"), Hb[i].ToString("0"), Hv[i].ToString("0"));
            root.Controls.Add(grid);

            var lblNote = new Label
            {
                Text = "硬度换算无精确公式，下表为经验对照（参照 GB/T 1172 常用段，按最近邻取值），且不同材料、不同试验条件差异较大，仅供粗略参考。\r\n布氏 HB 一般用于硬度 <650 的较软材料；HV 可覆盖全范围。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };
            root.Controls.Add(lblNote);

            foreach (Control c in new Control[] { rbHrc, rbHb, rbHv })
                c.Click += (s, e) => ClearErr();
            txtValue.TextChanged += (s, e) => ClearErr();
        }

        void ClearErr()
        {
            lblErr.Visible = false;
        }

        void ShowErr(string msg)
        {
            lblErr.Text = msg;
            lblErr.Visible = true;
            lblResult.Text = "";
        }

        void Calc()
        {
            double v;
            if (!double.TryParse(txtValue.Text.Trim(), out v) || v <= 0)
            {
                ShowErr("请输入有效的硬度值（大于 0 的数字）"); return;
            }

            double lo, hi;
            if (rbHrc.Checked) { lo = 20; hi = 68; }
            else if (rbHb.Checked) { lo = 226; hi = 757; }
            else { lo = 238; hi = 1063; }
            if (v < lo - lo * 0.02 || v > hi + hi * 0.02)
            {
                ShowErr(string.Format("数值超出对照表常用范围（{0:0} ~ {1:0}），换算不可靠", lo, hi)); return;
            }

            // 最近邻查表
            int best = 0, bestDist = int.MaxValue;
            double[] col = rbHrc.Checked ? Hrc : (rbHb.Checked ? Hb : Hv);
            for (int i = 0; i < col.Length; i++)
            {
                int dist = (int)Math.Abs(col[i] - v);
                if (dist < bestDist) { bestDist = dist; best = i; }
            }

            string result = string.Format("查表（最近邻 {0:0} {1}）：",
                col[best], rbHrc.Checked ? "HRC" : (rbHb.Checked ? "HB" : "HV"));
            if (rbHrc.Checked)
                result += string.Format("\r\nHB ≈ {0:0}（布氏）    HV ≈ {1:0}（维氏）", Hb[best], Hv[best]);
            else if (rbHb.Checked)
                result += string.Format("\r\nHRC ≈ {0:0}（洛氏）    HV ≈ {1:0}（维氏）", Hrc[best], Hv[best]);
            else
                result += string.Format("\r\nHRC ≈ {0:0}（洛氏）    HB ≈ {1:0}（布氏）", Hrc[best], Hb[best]);
            result += "\r\n注：经验对照，非线性，仅供粗略参考。";

            lblResult.Text = result;
            lblErr.Visible = false;
        }
    }
}
