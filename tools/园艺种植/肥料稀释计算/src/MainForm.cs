using System;
using System.Drawing;
using System.Windows.Forms;

namespace FertCalc
{
    public class MainForm : Form
    {
        TextBox txtPpm, txtPct, txtWater;
        Label lblMsg, lblGram;
        TextBox txtFold, txtPpm2;
        Label lblMsg2, lblFromFold, lblFromPpm;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "肥料稀释计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(640, 860);
            MinimumSize = new Size(620, 820);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            // 模式一：ppm → 肥料克数
            root.Controls.Add(new Label { Text = "按目标浓度配肥（水溶肥）：", AutoSize = true, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 2, 0, 4) });
            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "目标浓度(ppm)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtPpm = new TextBox { Text = "200", Width = 70 };
            p1.Controls.Add(txtPpm);
            p1.Controls.Add(new Label { Text = "肥料养分含量(%)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtPct = new TextBox { Text = "20", Width = 60 };
            p1.Controls.Add(txtPct);
            p1.Controls.Add(new Label { Text = "水量(L)：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            txtWater = new TextBox { Text = "10", Width = 70 };
            p1.Controls.Add(txtWater);
            root.Controls.Add(p1);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg);
            lblGram = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold), ForeColor = Color.DarkGreen, Margin = new Padding(0, 2, 0, 2) };
            root.Controls.Add(lblGram);
            root.Controls.Add(new Label
            {
                Text = "口径：需肥量(g) = 目标浓度(ppm，即 mg/L) × 水量(L) ÷ 养分含量(小数) ÷ 1000。\r\n例：200ppm、20% 肥、10L 水 → 200×10÷0.2÷1000 = 10g。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 2, 0, 0)
            });

            // 模式二：稀释倍数 ↔ ppm
            root.Controls.Add(new Label { Text = "稀释倍数 ↔ ppm 换算：", AutoSize = true, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 12, 0, 4) });
            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p2.Controls.Add(new Label { Text = "稀释倍数 1 :", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtFold = new TextBox { Text = "1000", Width = 80 };
            p2.Controls.Add(txtFold);
            p2.Controls.Add(new Label { Text = "→", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            lblFromFold = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkGreen, Margin = new Padding(6, 4, 0, 0) };
            p2.Controls.Add(lblFromFold);
            root.Controls.Add(p2);

            var p3 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p3.Controls.Add(new Label { Text = "浓度(ppm)：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtPpm2 = new TextBox { Width = 80 };
            p3.Controls.Add(txtPpm2);
            p3.Controls.Add(new Label { Text = "→", AutoSize = true, Margin = new Padding(8, 6, 0, 0) });
            lblFromPpm = new Label { AutoSize = true, Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue, Margin = new Padding(6, 4, 0, 0) };
            p3.Controls.Add(lblFromPpm);
            root.Controls.Add(p3);

            lblMsg2 = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg2);

            // 常见施肥浓度参考表
            root.Controls.Add(new Label { Text = "常见施肥浓度参考：", AutoSize = true, Margin = new Padding(0, 10, 0, 2) });
            var lvRef = new ListView { Width = 560, Height = 180, View = View.Details, FullRowSelect = true, GridLines = true, Margin = new Padding(0, 0, 0, 0) };
            lvRef.Columns.Add("场景", 160);
            lvRef.Columns.Add("参考稀释倍数", 130);
            lvRef.Columns.Add("约对应浓度", 130);
            string[][] refs =
            {
                new[]{ "通用水溶肥灌根", "1:800-1000", "1000-1250 ppm" },
                new[]{ "叶面喷施", "1:800-1500", "667-1250 ppm" },
                new[]{ "幼苗/敏感植物", "1:2000", "500 ppm" },
                new[]{ "观叶绿植日常", "1:1000-2000", "500-1000 ppm" },
                new[]{ "开花孕蕾期", "1:1000", "1000 ppm" },
                new[]{ "水培营养液(通用)", "1:800", "1250 ppm" },
            };
            foreach (var r in refs)
            {
                var it = new ListViewItem(r[0]);
                it.SubItems.Add(r[1]);
                it.SubItems.Add(r[2]);
                lvRef.Items.Add(it);
            }
            root.Controls.Add(lvRef);

            root.Controls.Add(new Label
            {
                Text = "换算口径（w:v 体积比）：ppm = 1000000 ÷ 稀释倍数；稀释倍数 = 1000000 ÷ ppm。\r\n常用参考：叶面喷施 800-1500 倍，灌根 500-1000 倍，幼苗/敏感植物再稀释一档。\r\n（1ppm = 百万分之一，约 1g 溶于 1 吨水；多元素复合肥按目标元素的养分%计算）",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 4, 0, 0)
            });
            root.Controls.Add(new Label { Text = "施肥过量易烧根烧苗，宁稀勿浓；本工具结果仅供参考，以肥料说明为准。", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0) });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); RecalcA(); RecalcB(); };
            txtPpm.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtPct.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtWater.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtFold.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtPpm2.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            RecalcA();
            RecalcB();
        }

        void RecalcA()
        {
            lblMsg.Text = "";
            lblGram.Text = "";
            double ppm, pct, water;
            if (!double.TryParse(txtPpm.Text.Trim(), out ppm) || ppm < 1 || ppm > 5000)
            { lblMsg.Text = "目标浓度请输入 1-5000 ppm"; return; }
            if (!double.TryParse(txtPct.Text.Trim(), out pct) || pct < 0.1 || pct > 100)
            { lblMsg.Text = "养分含量请输入 0.1-100 的百分比"; return; }
            if (!double.TryParse(txtWater.Text.Trim(), out water) || water < 0.1 || water > 10000)
            { lblMsg.Text = "水量请输入 0.1-10000 L"; return; }
            double grams = ppm * water / (pct / 100.0) / 1000.0;
            lblGram.Text = string.Format("需肥料约 {0:F1} 克（{1}L 水，{2:F0}ppm）", grams, water, ppm);
        }

        void RecalcB()
        {
            lblMsg2.Text = "";
            lblFromFold.Text = "";
            lblFromPpm.Text = "";
            if (txtFold.Text.Trim().Length > 0)
            {
                double fold;
                if (!double.TryParse(txtFold.Text.Trim(), out fold) || fold < 1 || fold > 1000000)
                { lblMsg2.Text = "稀释倍数请输入 1-1000000"; }
                else lblFromFold.Text = "约 " + Math.Round(1000000.0 / fold) + " ppm";
            }
            if (txtPpm2.Text.Trim().Length > 0)
            {
                double ppm;
                if (!double.TryParse(txtPpm2.Text.Trim(), out ppm) || ppm < 0.1 || ppm > 1000000)
                { lblMsg2.Text = "ppm 请输入 0.1-1000000"; }
                else lblFromPpm.Text = "约 1 : " + Math.Round(1000000.0 / ppm);
            }
        }
    }
}
