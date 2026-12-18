using System;
using System.Drawing;
using System.Windows.Forms;

namespace PetAge
{
    public class MainForm : Form
    {
        // 通用对照表（0-20 岁 → 人类等效年龄）：猫 / 小型犬(<10kg) / 中型犬(10-25kg) / 大型犬(>25kg)
        static readonly int[] CatTab = { 0, 15, 24, 28, 32, 36, 40, 44, 48, 52, 56, 60, 64, 68, 72, 76, 80, 84, 88, 92, 96 };
        static readonly int[] SmallDog = { 0, 15, 24, 28, 32, 36, 40, 44, 48, 52, 56, 60, 64, 68, 72, 76, 80, 84, 88, 92, 96 };
        static readonly int[] MidDog = { 0, 15, 24, 28, 32, 36, 42, 47, 51, 56, 60, 65, 69, 74, 78, 83, 87, 91, 96, 100, 104 };
        static readonly int[] BigDog = { 0, 15, 24, 28, 32, 36, 45, 50, 55, 61, 66, 72, 77, 82, 88, 93, 99, 105, 110, 116, 121 };

        ComboBox cbType;
        TextBox txtPetAge, txtHumanAge;
        Label lblMsg, lblFwd, lblRev;
        ListView lvTab;
        int lastType = -1;
        Timer tmr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "宠物年龄换算";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(560, 840);
            MinimumSize = new Size(540, 800);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p0 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p0.Controls.Add(new Label { Text = "种类/体型：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            cbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            cbType.Items.AddRange(new object[] { "猫", "小型犬（<10kg）", "中型犬（10-25kg）", "大型犬（>25kg）" });
            cbType.SelectedIndex = 0;
            p0.Controls.Add(cbType);
            root.Controls.Add(p0);

            // 正向：宠物年龄 → 人类等效
            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 2) };
            p1.Controls.Add(new Label { Text = "宠物年龄（岁，可小数）：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtPetAge = new TextBox { Text = "2", Width = 80 };
            p1.Controls.Add(txtPetAge);
            root.Controls.Add(p1);
            lblFwd = R(0, 14F, Color.DarkGreen);
            root.Controls.Add(lblFwd);
            root.Controls.Add(new Label { Text = "", AutoSize = true, Height = 10, Margin = new Padding(0, 0, 0, 0) });

            // 反向：人类年龄 → 宠物年龄
            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 2) };
            p2.Controls.Add(new Label { Text = "人类年龄（岁，反向查询）：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtHumanAge = new TextBox { Width = 80 };
            p2.Controls.Add(txtHumanAge);
            root.Controls.Add(p2);
            lblRev = R(0, 12F, Color.DarkSlateBlue);
            root.Controls.Add(lblRev);

            root.Controls.Add(new Label { Text = "对照表全览（当前类型，0-20 岁）：", AutoSize = true, Margin = new Padding(0, 12, 0, 2) });
            lvTab = new ListView { Width = 500, Height = 300, View = View.Details, FullRowSelect = true, GridLines = true };
            lvTab.Columns.Add("宠物年龄(岁)", 150);
            lvTab.Columns.Add("人类等效(岁)", 150);
            root.Controls.Add(lvTab);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            root.Controls.Add(lblMsg);

            root.Controls.Add(new Label
            {
                Text = "对照口径（1 岁≈15 岁、2 岁≈24 岁，此后按体型每年递增 4-6 岁）线性内插；幼龄期\r\n发育快、老龄期大型犬衰老更快。个体与品种差异较大，仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            tmr = new Timer { Interval = 300 };
            tmr.Tick += (s, e) => { tmr.Stop(); Recalc(); };
            txtPetAge.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            txtHumanAge.TextChanged += (s, e) => { tmr.Stop(); tmr.Start(); };
            cbType.SelectedIndexChanged += (s, e) => { tmr.Stop(); tmr.Start(); };

            Recalc();
        }

        Label R(int y, float size, Color c)
        {
            return new Label { AutoSize = true, Location = new Point(0, y), Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold), ForeColor = c };
        }

        int[] Table()
        {
            switch (cbType.SelectedIndex)
            {
                case 1: return SmallDog;
                case 2: return MidDog;
                case 3: return BigDog;
                default: return CatTab;
            }
        }

        void Recalc()
        {
            lblMsg.Text = "";
            lblFwd.Text = ""; lblRev.Text = "";
            int[] tab = Table();
            if (lastType != cbType.SelectedIndex)
            {
                lastType = cbType.SelectedIndex;
                RebuildTab(tab);
            }

            double y;
            if (txtPetAge.Text.Trim().Length > 0)
            {
                if (!double.TryParse(txtPetAge.Text.Trim(), out y) || y < 0 || y > 30)
                { lblMsg.Text = "宠物年龄请输入 0-30 之间的数字"; }
                else
                {
                    string human = Forward(tab, y);
                    lblFwd.Text = "相当于人类 " + human + " 岁";
                }
            }

            double h;
            if (txtHumanAge.Text.Trim().Length > 0)
            {
                if (!double.TryParse(txtHumanAge.Text.Trim(), out h) || h < 1 || h > 150)
                { lblMsg.Text = "人类年龄请输入 1-150 之间的数字"; }
                else
                {
                    string pet = Reverse(tab, h);
                    lblRev.Text = pet == null ? "超出对照表范围（大于 20 岁宠物）" : "相当于宠物 " + pet + " 岁";
                }
            }
        }

        void RebuildTab(int[] tab)
        {
            lvTab.BeginUpdate();
            lvTab.Items.Clear();
            for (int i = 0; i < tab.Length; i++)
            {
                var it = new ListViewItem(i.ToString());
                it.SubItems.Add(tab[i].ToString());
                lvTab.Items.Add(it);
            }
            lvTab.EndUpdate();
        }

        string Forward(int[] tab, double y)
        {
            if (y <= 20)
            {
                int lo = (int)y;
                if (lo >= 20) return tab[20].ToString();
                double t = y - lo;
                return Math.Round(tab[lo] + t * (tab[lo + 1] - tab[lo]), 1).ToString();
            }
            // 超过 20 岁按最后一段斜率外推
            double slope = tab[20] - tab[19];
            return Math.Round(tab[20] + (y - 20) * slope, 0).ToString();
        }

        string Reverse(int[] tab, double h)
        {
            if (h < tab[1])
            {
                double t = h / tab[1];
                return Math.Round(t, 2).ToString();
            }
            if (h > tab[20]) return null;
            for (int i = 1; i < tab.Length; i++)
            {
                if (h <= tab[i])
                {
                    double t = (h - tab[i - 1]) / (tab[i] - tab[i - 1]);
                    return Math.Round(i - 1 + t, 2).ToString();
                }
            }
            return null;
        }
    }
}
