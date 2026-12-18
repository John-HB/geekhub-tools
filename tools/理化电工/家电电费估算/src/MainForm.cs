using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ElecBill
{
    public class MainForm : Form
    {
        TextBox txtName, txtPower, txtHours, txtCount, txtPrice;
        Button btnAdd, btnDel, btnClear;
        DataGridView grid;
        Label lblErr, lblTotal, lblNote;
        ListView lvCommon;

        // 电器清单持久化文件（与 exe 同目录）
        string DataFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appliances.txt"); }
        }

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "家电电费估算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(720, 600);
            MinimumSize = new Size(640, 520);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            // 录入区（左列）
            var pnIn1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 8, 2) };
            pnIn1.Controls.Add(new Label { Text = "名称：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtName = new TextBox { Width = 90 };
            pnIn1.Controls.Add(txtName);
            pnIn1.Controls.Add(new Label { Text = "功率 W：", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            txtPower = new TextBox { Width = 70 };
            pnIn1.Controls.Add(txtPower);
            root.Controls.Add(pnIn1, 0, 0);
            root.Controls.Add(new Label
            {
                Text = "常用电器（点击自动填入）：",
                AutoSize = true,
                ForeColor = Color.Gray,
                Margin = new Padding(0, 4, 0, 0)
            }, 1, 0);

            var pnIn2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 8, 2) };
            pnIn2.Controls.Add(new Label { Text = "每天小时：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtHours = new TextBox { Width = 60, Text = "4" };
            pnIn2.Controls.Add(txtHours);
            pnIn2.Controls.Add(new Label { Text = "  数量：", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            txtCount = new TextBox { Width = 50, Text = "1" };
            pnIn2.Controls.Add(txtCount);
            root.Controls.Add(pnIn2, 0, 1);
            lvCommon = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Size = new Size(360, 110),
                Margin = new Padding(0, 2, 0, 2)
            };
            lvCommon.Columns.Add("电器", 130);
            lvCommon.Columns.Add("功率W", 70);
            lvCommon.Columns.Add("常用时段h", 100);
            lvCommon.Columns.Add("说明", 60);
            AddCommon("空调 1.5匹", 1100, 8, "夏季");
            AddCommon("空调 1匹", 750, 8, "夏季");
            AddCommon("冰箱", 100, 24, "日均");
            AddCommon("电热水器", 2000, 1.5, "淋浴");
            AddCommon("电饭煲", 700, 1, "做饭");
            AddCommon("微波炉", 1200, 0.3, "加热");
            AddCommon("电视机", 120, 5, "观看");
            AddCommon("洗衣机", 400, 1, "日均");
            AddCommon("电脑主机+显示器", 300, 8, "办公");
            AddCommon("路由器", 12, 24, "全天");
            AddCommon("照明 LED×10", 60, 5, "晚间");
            AddCommon("饮水机", 500, 4, "加热");
            lvCommon.DoubleClick += (s, e) =>
            {
                if (lvCommon.SelectedItems.Count == 0) return;
                var it = lvCommon.SelectedItems[0];
                txtName.Text = it.Text;
                txtPower.Text = it.SubItems[1].Text;
                txtHours.Text = it.SubItems[2].Text;
                txtCount.Text = "1";
            };
            root.Controls.Add(lvCommon, 1, 1);
            root.SetRowSpan(lvCommon, 2);

            var pnIn3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 8, 2) };
            pnIn3.Controls.Add(new Label { Text = "电价 元/kWh：", AutoSize = true, Margin = new Padding(3, 6, 0, 0) });
            txtPrice = new TextBox { Width = 60, Text = "0.55" };
            pnIn3.Controls.Add(txtPrice);
            btnAdd = new Button { Text = "添加电器", Width = 90, Margin = new Padding(10, 2, 0, 2) };
            btnAdd.Click += (s, e) => AddRow();
            pnIn3.Controls.Add(btnAdd);
            root.Controls.Add(pnIn3, 0, 2);

            lblErr = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(3, 4, 0, 2), Visible = false };
            root.Controls.Add(lblErr, 0, 3);

            // 明细表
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
            grid.Columns.Add("c0", "电器");
            grid.Columns.Add("c1", "功率 W");
            grid.Columns.Add("c2", "每天 h");
            grid.Columns.Add("c3", "数量");
            grid.Columns.Add("c4", "日耗电 kWh");
            grid.Columns.Add("c5", "日电费");
            grid.Columns.Add("c6", "月电费");
            grid.Columns.Add("c7", "年电费");
            grid.Columns[0].FillWeight = 22;
            grid.Columns[1].FillWeight = 12;
            grid.Columns[2].FillWeight = 11;
            grid.Columns[3].FillWeight = 9;
            grid.Columns[4].FillWeight = 12;
            grid.Columns[5].FillWeight = 11;
            grid.Columns[6].FillWeight = 11;
            grid.Columns[7].FillWeight = 12;
            root.Controls.Add(grid, 0, 4);
            root.SetColumnSpan(grid, 2);

            // 底部按钮 + 合计
            var pnBtn = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 4, 0, 0) };
            btnDel = new Button { Text = "删除选中", Width = 90 };
            btnDel.Click += (s, e) =>
            {
                if (grid.CurrentRow != null && !grid.CurrentRow.IsNewRow)
                {
                    grid.Rows.RemoveAt(grid.CurrentRow.Index);
                    SaveData();
                    RecalcTotal();
                }
            };
            pnBtn.Controls.Add(btnDel);
            btnClear = new Button { Text = "清空全部", Width = 90, Margin = new Padding(8, 0, 0, 0) };
            btnClear.Click += (s, e) =>
            {
                if (grid.Rows.Count > 0 && MessageBox.Show("确定清空全部电器？", "家电电费估算",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    grid.Rows.Clear();
                    SaveData();
                    RecalcTotal();
                }
            };
            pnBtn.Controls.Add(btnClear);
            root.Controls.Add(pnBtn, 0, 5);
            root.SetColumnSpan(pnBtn, 2);

            lblTotal = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 0),
                ForeColor = Color.FromArgb(0, 100, 0),
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold)
            };
            root.Controls.Add(lblTotal, 0, 5);
            root.SetColumnSpan(lblTotal, 2);

            lblNote = new Label
            {
                Text = "电费 = 功率(kW) × 每天小时 × 数量 × 电价；月按 30 天、年按 365 天估算。清单自动保存到 exe 同目录 appliances.txt。结果仅供参考。",
                ForeColor = Color.Gray,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 0)
            };
            root.Controls.Add(lblNote, 0, 5);
            root.SetColumnSpan(lblNote, 2);

            LoadData();
        }

        // 常用电器列表项
        void AddCommon(string name, double power, double hours, string note)
        {
            var it = new ListViewItem(name);
            it.SubItems.Add(power.ToString("0.#"));
            it.SubItems.Add(hours.ToString("0.#"));
            it.SubItems.Add(note);
            lvCommon.Items.Add(it);
        }

        void AddRow()
        {
            string name = txtName.Text.Trim();
            double power, hours, count;
            if (name.Length == 0) { ShowErr("请输入电器名称"); return; }
            if (!double.TryParse(txtPower.Text.Trim(), out power) || power <= 0) { ShowErr("功率请输入大于 0 的数字（W）"); return; }
            if (!double.TryParse(txtHours.Text.Trim(), out hours) || hours < 0 || hours > 24) { ShowErr("每天小时请输入 0~24 的数字"); return; }
            if (!double.TryParse(txtCount.Text.Trim(), out count) || count <= 0) { ShowErr("数量请输入大于 0 的数字"); return; }
            double price;
            if (!double.TryParse(txtPrice.Text.Trim(), out price) || price <= 0) { ShowErr("电价请输入大于 0 的数字（元/kWh）"); return; }

            double kwhDay = power / 1000.0 * hours * count;
            grid.Rows.Add(name, power.ToString("0.#"), hours.ToString("0.#"), count.ToString("0.#"),
                kwhDay.ToString("0.###"),
                (kwhDay * price).ToString("0.##"),
                (kwhDay * price * 30).ToString("0.##"),
                (kwhDay * price * 365).ToString("0.##"));
            txtName.Text = "";
            SaveData();
            RecalcTotal();
        }

        void RecalcTotal()
        {
            double price;
            if (!double.TryParse(txtPrice.Text.Trim(), out price) || price <= 0) price = 0.55;
            double kwhDay = 0;
            foreach (DataGridViewRow r in grid.Rows)
            {
                double p, h, c;
                if (double.TryParse(Convert.ToString(r.Cells[1].Value), out p) &&
                    double.TryParse(Convert.ToString(r.Cells[2].Value), out h) &&
                    double.TryParse(Convert.ToString(r.Cells[3].Value), out c))
                    kwhDay += p / 1000.0 * h * c;
            }
            lblTotal.Text = string.Format("合计：日耗电 {0:0.##} kWh，日电费 {1:0.##} 元，月电费 {2:0.##} 元（按30天），年电费 {3:0.##} 元（按365天）",
                kwhDay, kwhDay * price, kwhDay * price * 30, kwhDay * price * 365);
        }

        void ShowErr(string msg)
        {
            lblErr.Text = msg;
            lblErr.Visible = true;
        }

        // 保存清单：名称|功率|每天小时|数量
        void SaveData()
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (DataGridViewRow r in grid.Rows)
                {
                    if (r.IsNewRow) continue;
                    sb.AppendFormat("{0}|{1}|{2}|{3}\n",
                        Convert.ToString(r.Cells[0].Value),
                        Convert.ToString(r.Cells[1].Value),
                        Convert.ToString(r.Cells[2].Value),
                        Convert.ToString(r.Cells[3].Value));
                }
                File.WriteAllText(DataFile, sb.ToString(), System.Text.Encoding.UTF8);
            }
            catch { /* 保存失败不影响使用 */ }
        }

        void LoadData()
        {
            try
            {
                if (!File.Exists(DataFile)) return;
                foreach (var line in File.ReadAllLines(DataFile, System.Text.Encoding.UTF8))
                {
                    var parts = line.Split('|');
                    if (parts.Length < 4) continue;
                    double p, h, c;
                    if (!double.TryParse(parts[1], out p) || !double.TryParse(parts[2], out h) ||
                        !double.TryParse(parts[3], out c)) continue;
                    grid.Rows.Add(parts[0], parts[1], parts[2], parts[3],
                        (p / 1000.0 * h * c).ToString("0.###"),
                        (p / 1000.0 * h * c * 0.55).ToString("0.##"),
                        (p / 1000.0 * h * c * 0.55 * 30).ToString("0.##"),
                        (p / 1000.0 * h * c * 0.55 * 365).ToString("0.##"));
                }
            }
            catch { /* 读取失败忽略 */ }
            RecalcTotal();
        }
    }
}
