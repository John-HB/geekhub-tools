using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace FurnCheck
{
    public class MainForm : Form
    {
        TextBox txtRL, txtRW;
        DataGridView dgv;
        Label lblMsg, lblArea, lblOcc, lblAisle;
        TextBox txtChecks;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "家具尺寸检查";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(700, 740);
            MinimumSize = new Size(680, 700);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "房间长(m)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtRL = new TextBox { Text = "5", Width = 60 };
            p1.Controls.Add(txtRL);
            p1.Controls.Add(new Label { Text = "宽(m)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtRW = new TextBox { Text = "4", Width = 60 };
            p1.Controls.Add(txtRW);
            root.Controls.Add(p1);

            var pBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            var btnAdd = new Button { Text = "添加家具", Width = 90, Height = 28 };
            btnAdd.Click += (s, e) => { dgv.Rows.Add("", "1.0", "1.0"); Recalc(); };
            var btnDel = new Button { Text = "删除选中行", Width = 100, Height = 28, Margin = new Padding(8, 0, 0, 0) };
            btnDel.Click += (s, e) =>
            {
                if (dgv.CurrentRow == null) return;
                if (dgv.Rows.Count <= 1) return;
                if (MessageBox.Show("确定删除选中的家具行吗？", "确认删除",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                dgv.Rows.RemoveAt(dgv.CurrentRow.Index);
                Recalc();
            };
            pBtn.Controls.Add(btnAdd);
            pBtn.Controls.Add(btnDel);
            root.Controls.Add(pBtn);

            dgv = new DataGridView
            {
                Width = 640, Height = 190, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, Margin = new Padding(0, 2, 0, 2)
            };
            dgv.Columns.Add("name", "家具名称");
            dgv.Columns.Add("len", "长(m)");
            dgv.Columns.Add("wid", "宽(m)");
            dgv.Columns[0].FillWeight = 40;
            dgv.Columns[1].FillWeight = 30;
            dgv.Columns[2].FillWeight = 30;
            dgv.CellValidated += (s, e) => Recalc();
            dgv.RowsRemoved += (s, e) => Recalc();
            root.Controls.Add(dgv);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            lblArea = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), Margin = new Padding(0, 4, 0, 0) };
            lblOcc = new Label { AutoSize = true, Margin = new Padding(0, 2, 0, 0) };
            lblAisle = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold), Margin = new Padding(0, 2, 0, 0) };
            root.Controls.Add(lblArea);
            root.Controls.Add(lblOcc);
            root.Controls.Add(lblAisle);

            root.Controls.Add(new Label { Text = "逐件检查：", AutoSize = true, Margin = new Padding(0, 8, 0, 2) });
            txtChecks = new TextBox { Width = 640, Height = 130, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
            root.Controls.Add(txtChecks);

            root.Controls.Add(new Label
            {
                Text = "口径：逐件检查按家具能否放入房间（含旋转 90° 放置）判断；等效过道宽 =（房间面积−家具总占地）÷房间长，\r\n仅作粗略校验，未考虑门窗位置与实际摆放组合。动线最小过道建议 ≥60cm。结果仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            object[][] init =
            {
                new object[]{ "床 1.5m", "2.0", "1.5" },
                new object[]{ "衣柜", "2.0", "0.6" },
                new object[]{ "书桌", "1.2", "0.7" },
            };
            foreach (var r in init) dgv.Rows.Add(r[0], r[1], r[2]);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtRL.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtRW.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblArea.Text = ""; lblOcc.Text = ""; lblAisle.Text = ""; txtChecks.Text = "";

            double rl, rw;
            if (!double.TryParse(txtRL.Text.Trim(), out rl) || rl < 1 || rl > 50) { lblMsg.Text = "房间长请输入 1-50 的数字"; return; }
            if (!double.TryParse(txtRW.Text.Trim(), out rw) || rw < 1 || rw > 50) { lblMsg.Text = "房间宽请输入 1-50 的数字"; return; }

            double roomArea = rl * rw;
            double used = 0;
            var sb = new StringBuilder();
            var badRows = new List<int>();
            int count = 0;
            for (int i = 0; i < dgv.Rows.Count; i++)
            {
                string name = (dgv.Rows[i].Cells[0].Value ?? "").ToString().Trim();
                double fl, fw;
                if (!double.TryParse((dgv.Rows[i].Cells[1].Value ?? "").ToString().Trim(), out fl) || fl <= 0 || fl > 20 ||
                    !double.TryParse((dgv.Rows[i].Cells[2].Value ?? "").ToString().Trim(), out fw) || fw <= 0 || fw > 20)
                { badRows.Add(i + 1); continue; }
                if (name.Length == 0) name = "家具" + (i + 1);
                used += fl * fw;
                count++;

                string fit;
                Color c;
                if ((fl <= rl && fw <= rw) || (fl <= rw && fw <= rl))
                {
                    bool needRotate = !(fl <= rl && fw <= rw);
                    bool aisleOk = (rl - (needRotate ? fw : fl) >= 0.6) || (rw - (needRotate ? fl : fw) >= 0.6);
                    fit = needRotate ? "放得下（需旋转 90° 放置）" : "放得下" + (aisleOk ? "，留得下 60cm 过道" : "，但难以留出 60cm 过道");
                    c = Color.Black;
                }
                else { fit = "放不下！超出房间边长"; c = Color.Red; }
                sb.AppendLine(name + "（" + fl.ToString("F1") + "×" + fw.ToString("F1") + "m）：" + fit);
            }

            lblMsg.Text = badRows.Count == 0 ? "" : "第 " + string.Join("、", badRows.ToArray()) + " 行尺寸无效，未计入统计";
            if (count == 0) { txtChecks.Text = sb.ToString(); return; }

            double free = roomArea - used;
            double aisle = rl > 0 ? free / rl : 0;

            lblArea.Text = string.Format("房间 {0:F1}×{1:F1} = {2:F1} ㎡｜家具 {3} 件", rl, rw, roomArea, count);
            lblOcc.Text = string.Format("家具总占地 {0:F1} ㎡｜剩余活动面积 {1:F1} ㎡（占用 {2:F0}%）",
                used, free, free >= 0 ? used / roomArea * 100 : 0);
            if (free < 0)
            {
                lblAisle.Text = "家具总占地超过房间面积，请减少家具";
                lblAisle.ForeColor = Color.Red;
            }
            else
            {
                bool ok = aisle >= 0.6;
                lblAisle.Text = string.Format("等效过道宽约 {0:F2} m（剩余面积÷房间长）：{1} 60cm 最小过道", aisle, ok ? "满足" : "不满足");
                lblAisle.ForeColor = ok ? Color.Green : Color.Red;
            }
            txtChecks.Text = sb.ToString();
        }
    }
}
