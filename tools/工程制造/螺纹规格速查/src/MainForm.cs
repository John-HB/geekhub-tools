using System;
using System.Drawing;
using System.Windows.Forms;

namespace ThreadSpec
{
    public class MainForm : Form
    {
        TextBox txtSearch;
        DataGridView grid;

        // 内置 M3-M30 粗牙普通螺纹表：规格|螺距P|底孔直径≈公称−P|推荐钻头|内螺纹小径D1|内螺纹中径D2
        static readonly string[] Rows =
        {
            "M3|0.5|2.5|2.5|2.459|2.675",
            "M4|0.7|3.3|3.3|3.242|3.545",
            "M5|0.8|4.2|4.2|4.134|4.480",
            "M6|1.0|5.0|5.0|4.917|5.350",
            "M8|1.25|6.75|6.8|6.647|7.188",
            "M10|1.5|8.5|8.5|8.376|9.026",
            "M12|1.75|10.25|10.2|10.106|10.863",
            "M14|2.0|12.0|12.0|11.835|12.701",
            "M16|2.0|14.0|14.0|13.835|14.701",
            "M18|2.5|15.5|15.5|15.294|16.376",
            "M20|2.5|17.5|17.5|17.294|18.376",
            "M22|2.5|19.5|19.5|19.294|20.376",
            "M24|3.0|21.0|21.0|20.752|22.051",
            "M27|3.0|24.0|24.0|23.752|25.051",
            "M30|3.5|26.5|26.5|26.211|27.727"
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "螺纹规格速查";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 620);
            MinimumSize = new Size(480, 480);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            var pnTop = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            pnTop.Controls.Add(new Label { Text = "搜索（如 M8）：", AutoSize = true, Margin = new Padding(3, 6, 3, 0) });
            txtSearch = new TextBox { Width = 180 };
            txtSearch.TextChanged += (s, e) => ApplyFilter();
            pnTop.Controls.Add(txtSearch);
            root.Controls.Add(pnTop);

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
                BorderStyle = BorderStyle.FixedSingle
            };
            grid.Columns.Add("c0", "螺纹规格");
            grid.Columns.Add("c1", "螺距 P (mm)");
            grid.Columns.Add("c2", "底孔直径≈公称−P (mm)");
            grid.Columns.Add("c3", "推荐钻头 (mm)");
            grid.Columns.Add("c4", "内螺纹小径 D1 (mm)");
            grid.Columns.Add("c5", "内螺纹中径 D2 (mm)");
            grid.Columns[0].FillWeight = 15;
            grid.Columns[1].FillWeight = 13;
            grid.Columns[2].FillWeight = 20;
            grid.Columns[3].FillWeight = 16;
            grid.Columns[4].FillWeight = 18;
            grid.Columns[5].FillWeight = 18;
            grid.CellDoubleClick += (s, e) => CopyRow();
            LoadRows();
            root.Controls.Add(grid);

            var lblNote = new Label
            {
                Text = "底孔直径 ≈ 公称直径 − 螺距 P；推荐钻头取常用标准钻头规格，接近但不一定等于底孔值。\r\n双击行可复制该行内容。攻丝时材料塑性大者（铝、软钢）可取上限，铸铁、脆性材料可取下限。数据仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 0)
            };
            root.Controls.Add(lblNote);
        }

        // 双击行复制文本
        void CopyRow()
        {
            if (grid.CurrentRow == null) return;
            var sb = new System.Text.StringBuilder();
            foreach (DataGridViewCell c in grid.CurrentRow.Cells) sb.Append(c.Value).Append('\t');
            Clipboard.SetText(sb.ToString().TrimEnd('\t'));
        }

        void LoadRows()
        {
            foreach (var row in Rows)
            {
                var parts = row.Split('|');
                grid.Rows.Add(parts);
            }
        }

        void ApplyFilter()
        {
            string key = txtSearch.Text.Trim().ToUpperInvariant();
            foreach (DataGridViewRow r in grid.Rows)
            {
                bool show = string.IsNullOrEmpty(key) || Convert.ToString(r.Cells[0].Value).ToUpperInvariant().Contains(key);
                r.Visible = show;
            }
        }
    }
}
