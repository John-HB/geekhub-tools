using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace SowCal
{
    public class MainForm : Form
    {
        // 名称 / 播种季 / 适宜月份(起-止) / 备注
        static readonly string[][] Data =
        {
            new[]{"春菠菜", "春播", "3-4", "高温易抽薹"},
            new[]{"秋菠菜", "秋播", "8-9", "耐寒可越冬"},
            new[]{"春萝卜", "春播", "3-4", "樱桃萝卜为宜"},
            new[]{"秋萝卜", "秋播", "8-9", "秋冬收获耐储"},
            new[]{"春白菜", "春播", "3-4", ""},
            new[]{"秋白菜", "秋播", "8-9", "包心期忌早播"},
            new[]{"春黄瓜", "春播", "4-5", "可育苗移栽"},
            new[]{"秋黄瓜", "秋播", "7-8", ""},
            new[]{"春番茄", "春播", "2-3", "需育苗，忌霜冻"},
            new[]{"春辣椒", "春播", "3-4", "育苗移栽"},
            new[]{"春茄子", "春播", "3-4", "育苗移栽"},
            new[]{"春豆角", "春播", "4-5", "怕霜冻"},
            new[]{"秋豆角", "秋播", "7-8", ""},
            new[]{"春芹菜", "春播", "3-5", "生长期长"},
            new[]{"秋芹菜", "秋播", "7-8", "育苗需遮阴"},
            new[]{"春莴笋", "春播", "2-3", ""},
            new[]{"秋莴笋", "秋播", "8-9", ""},
            new[]{"春生菜", "春播", "3-4", ""},
            new[]{"秋生菜", "秋播", "8-9", ""},
            new[]{"春香菜", "春播", "3-4", ""},
            new[]{"秋香菜", "秋播", "8-9", ""},
            new[]{"春空心菜", "春播", "4-6", "喜热，怕冷"},
            new[]{"春苋菜", "春播", "4-6", "喜热"},
            new[]{"春茼蒿", "春播", "3-4", ""},
            new[]{"秋茼蒿", "秋播", "8-9", ""},
            new[]{"春土豆", "春播", "2-3", "切块带芽播种"},
            new[]{"秋土豆", "秋播", "8-9", ""},
            new[]{"春玉米", "春播", "4-5", "地温稳定12℃以上"},
            new[]{"秋大蒜", "秋播", "9-10", "越冬来年收蒜头"},
            new[]{"秋西兰花", "秋播", "7-8", "育苗移栽"},
            new[]{"秋豌豆", "秋播", "10-11", "南方越冬"},
        };

        ListView lv;
        Label lblHead;
        CheckBox chkOnly;
        TextBox txtSearch;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "蔬菜播种日历";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(700, 740);
            MinimumSize = new Size(680, 700);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            lblHead = new Label { AutoSize = true, ForeColor = Color.DarkGreen, Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold), Margin = new Padding(0, 2, 0, 2) };
            root.Controls.Add(lblHead);

            chkOnly = new CheckBox { Text = "只看本月可播", AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            chkOnly.CheckedChanged += (s, e) => RefreshList();
            root.Controls.Add(chkOnly);

            var pS = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            pS.Controls.Add(new Label { Text = "搜索：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtSearch = new TextBox { Width = 200 };
            txtSearch.TextChanged += (s, e) => RefreshList();
            pS.Controls.Add(txtSearch);
            pS.Controls.Add(new Label { Text = "（按名称或备注过滤）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(pS);

            lv = new ListView { Width = 640, Height = 460, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("蔬菜", 140);
            lv.Columns.Add("播种季", 90);
            lv.Columns.Add("适宜月份", 100);
            lv.Columns.Add("备注", 290);
            root.Controls.Add(lv);

            root.Controls.Add(new Label
            {
                Text = "适宜月份为通用参考（长江流域为主）；南北各地气候差异大，请以当地实际气温与霜期为：\r\n喜温菜（瓜豆茄果）需 10cm 地温稳定在 12-15℃ 以上再播；大棚、阳台室内可提前延后。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            RefreshList();
        }

        void RefreshList()
        {
            int now = DateTime.Today.Month;
            var nowNames = new List<string>();
            foreach (var row in Data)
            {
                int lo, hi;
                string[] seg = row[2].Split('-');
                int.TryParse(seg[0], out lo);
                int.TryParse(seg[1], out hi);
                if (now >= lo && now <= hi) nowNames.Add(row[0]);
            }
            lblHead.Text = "当前月份：" + now + " 月｜本月可播 " + nowNames.Count + " 种：" + string.Join("、", nowNames.ToArray());

            lv.BeginUpdate();
            lv.Items.Clear();
            string kw = txtSearch.Text.Trim();
            foreach (var row in Data)
            {
                if (kw.Length > 0 && row[0].IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0 &&
                    row[3].IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0) continue;
                string[] seg = row[2].Split('-');
                int lo, hi;
                int.TryParse(seg[0], out lo);
                int.TryParse(seg[1], out hi);
                bool inSeason = now >= lo && now <= hi;
                if (chkOnly.Checked && !inSeason) continue;
                var it = new ListViewItem(row[0]);
                it.SubItems.Add(row[1]);
                it.SubItems.Add(row[2] + " 月");
                it.SubItems.Add(row[3]);
                if (inSeason)
                {
                    it.BackColor = Color.FromArgb(224, 244, 224);
                    it.ForeColor = Color.DarkGreen;
                    it.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
                }
                lv.Items.Add(it);
            }
            lv.EndUpdate();
        }
    }
}
