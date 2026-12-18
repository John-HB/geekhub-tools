using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace BudgetSheet
{
    public class MainForm : Form
    {
        DataGridView dgv;
        Label lblMsg, lblTotal;
        ChartPanel pnlChart;
        Color[] palette = { Color.SteelBlue, Color.DarkSeaGreen, Color.Orange, Color.MediumOrchid, Color.IndianRed, Color.Teal, Color.Goldenrod, Color.SlateGray, Color.HotPink, Color.OliveDrab };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "装修预算表";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(740, 820);
            MinimumSize = new Size(720, 760);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var pBtn = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 4) };
            var btnAdd = new Button { Text = "添加分项", Width = 90, Height = 28 };
            btnAdd.Click += (s, e) => { dgv.Rows.Add("", "0"); Recalc(); };
            var btnDel = new Button { Text = "删除选中行", Width = 100, Height = 28, Margin = new Padding(8, 0, 0, 0) };
            btnDel.Click += (s, e) => DelRow();
            var btnCsv = new Button { Text = "导出 CSV", Width = 100, Height = 28, Margin = new Padding(8, 0, 0, 0) };
            btnCsv.Click += (s, e) => ExportCsv();
            pBtn.Controls.Add(btnAdd);
            pBtn.Controls.Add(btnDel);
            pBtn.Controls.Add(btnCsv);
            root.Controls.Add(pBtn);

            dgv = new DataGridView
            {
                Width = 680, Height = 280, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, Margin = new Padding(0, 2, 0, 2)
            };
            dgv.Columns.Add("item", "分项名称");
            dgv.Columns.Add("amount", "金额（元）");
            dgv.Columns[0].FillWeight = 60;
            dgv.Columns[1].FillWeight = 40;
            dgv.CellValidated += (s, e) => Recalc();
            dgv.RowsRemoved += (s, e) => Recalc();
            root.Controls.Add(dgv);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            root.Controls.Add(lblMsg);

            lblTotal = new Label { AutoSize = true, ForeColor = Color.DarkGreen, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), Margin = new Padding(0, 6, 0, 0) };
            root.Controls.Add(lblTotal);

            root.Controls.Add(new Label { Text = "各分项占比（条形）：", AutoSize = true, Margin = new Padding(0, 8, 0, 2) });
            pnlChart = new ChartPanel { Width = 680, Height = 300, Margin = new Padding(0, 0, 0, 0), BorderStyle = BorderStyle.FixedSingle };
            pnlChart.Paint += PaintChart;
            root.Controls.Add(pnlChart);

            root.Controls.Add(new Label { Text = "默认分项为常见装修预算科目，可自由增删改名；占比条形按金额自动排序。\r\nCSV 可用 Excel/WPS 打开。预算金额仅供参考，请以实际报价为准。", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) });
            Controls.Add(root);

            // 默认分项与示例金额（可修改）
            object[][] init =
            {
                new object[]{ "水电改造", 8000 },
                new object[]{ "瓦工（贴砖）", 6000 },
                new object[]{ "木工", 4000 },
                new object[]{ "油漆", 5000 },
                new object[]{ "吊顶", 3000 },
                new object[]{ "主材（砖/地板/洁具）", 15000 },
                new object[]{ "家具家电", 20000 },
                new object[]{ "其他", 3000 },
            };
            foreach (var r in init) dgv.Rows.Add(r[0], r[1].ToString());
            Recalc();
        }

        void DelRow()
        {
            if (dgv.CurrentRow == null) return;
            if (dgv.Rows.Count <= 1) { lblMsg.Text = "至少保留一个分项"; return; }
            if (MessageBox.Show("确定删除选中的分项行吗？", "确认删除",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            dgv.Rows.RemoveAt(dgv.CurrentRow.Index);
            Recalc();
        }

        class Item { public string Name; public double Amount; }

        List<Item> Collect()
        {
            var list = new List<Item>();
            var bad = new List<int>();
            for (int i = 0; i < dgv.Rows.Count; i++)
            {
                string name = (dgv.Rows[i].Cells[0].Value ?? "").ToString().Trim();
                double v;
                string vs = (dgv.Rows[i].Cells[1].Value ?? "").ToString().Trim();
                if (!double.TryParse(vs, out v) || v < 0) { bad.Add(i + 1); continue; }
                if (name.Length == 0 && v == 0) continue;   // 空行跳过
                list.Add(new Item { Name = name.Length == 0 ? "未命名分项" : name, Amount = v });
            }
            lblMsg.Text = bad.Count == 0 ? "" : "第 " + string.Join("、", bad.ToArray()) + " 行金额无效，未计入统计";
            return list;
        }

        void Recalc()
        {
            var list = Collect();
            double total = 0;
            foreach (var it in list) total += it.Amount;
            lblTotal.Text = "总计：" + total.ToString("N0") + " 元（共 " + list.Count + " 个分项）";
            pnlChart.Invalidate();
        }

        void PaintChart(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            var list = Collect();
            double total = 0;
            foreach (var it in list) total += it.Amount;
            int w = pnlChart.Width, h = pnlChart.Height;
            if (list.Count == 0 || total <= 0)
            {
                g.DrawString("暂无有效数据", Font, Brushes.Gray, w / 2 - 40, h / 2 - 8);
                return;
            }
            list.Sort((a, b) => b.Amount.CompareTo(a.Amount));   // 金额降序
            int barH = Math.Min(26, Math.Max(14, (h - 30) / list.Count - 4));
            int x0 = 190, y = 12;
            foreach (var it in list)
            {
                double pct = it.Amount / total;
                int bw = (int)(pct * (w - x0 - 90));
                if (y + barH > h - 6) break;
                using (var br = new SolidBrush(palette[list.IndexOf(it) % palette.Length]))
                {
                    g.FillRectangle(br, x0, y, bw, barH);
                    g.DrawRectangle(Pens.White, x0, y, bw, barH);
                    string label = it.Name.Length > 10 ? it.Name.Substring(0, 10) + "…" : it.Name;
                    g.DrawString(label, Font, Brushes.Black, 4, y + 1);
                    string val = it.Amount.ToString("N0") + "元 " + (pct * 100).ToString("F1") + "%";
                    g.DrawString(val, Font, Brushes.Black, x0 + bw + 4 < w - 80 ? x0 + bw + 4 : w - 88, y + 1);
                }
                y += barH + 6;
            }
        }

        void ExportCsv()
        {
            var list = Collect();
            using (var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = "装修预算表.csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var sb = new StringBuilder();
                sb.AppendLine("分项,金额(元),占比(%)");
                double total = 0;
                foreach (var it in list) total += it.Amount;
                foreach (var it in list)
                {
                    double pct = total > 0 ? it.Amount / total * 100 : 0;
                    sb.AppendLine(Esc(it.Name) + "," + it.Amount.ToString("F2") + "," + pct.ToString("F1"));
                }
                sb.AppendLine("总计," + total.ToString("F2"));
                try
                {
                    File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("已导出到：" + dlg.FileName, "装修预算表", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("导出失败：" + ex.Message, "装修预算表", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        static string Esc(string s)
        {
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }

    // 双缓冲图表面板
    class ChartPanel : Panel { public ChartPanel() { DoubleBuffered = true; } }
}
