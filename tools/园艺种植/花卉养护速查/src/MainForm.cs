using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FlowerGuide
{
    public class MainForm : Form
    {
        // 名称 / 光照需求 / 浇水频率(生长季) / 适宜温度℃ / 一句话要点
        static readonly string[][] Data =
        {
            new[]{"绿萝", "耐阴，散射光", "5-7 天", "15-30", "忌暴晒，水多易烂根"},
            new[]{"吊兰", "明亮散射光", "5-7 天", "15-25", "勤喷雾防干尖"},
            new[]{"虎皮兰", "耐阴耐旱", "10-15 天", "15-30", "土干透浇透，怕积水"},
            new[]{"发财树", "耐阴", "10-15 天", "18-30", "宁干勿湿，烂根多因浇多"},
            new[]{"仙人掌", "全日照", "15-30 天", "10-35", "极耐旱，冬季停水"},
            new[]{"多肉（景天科）", "全日照", "10-20 天", "10-28", "通风+控水，防徒长黑腐"},
            new[]{"芦荟", "喜光耐旱", "10-15 天", "15-30", "怕寒湿，冬季保温"},
            new[]{"龟背竹", "耐阴", "5-7 天", "15-28", "叶面喷雾增湿气生根"},
            new[]{"散尾葵", "明亮散射光", "3-5 天", "18-28", "喜湿怕旱，勤喷叶"},
            new[]{"富贵竹", "耐阴", "水培 7-10 天换水", "16-28", "忌暴晒，黄叶加铁钉"},
            new[]{"铜钱草", "全日照喜水", "1-2 天/水培补水", "15-30", "半土半水最旺"},
            new[]{"文竹", "明亮散射光", "4-6 天", "12-25", "忌烟尘干热，喷水保湿"},
            new[]{"橡皮树", "喜光稍耐阴", "5-7 天", "15-30", "耐性强，汁液勿入口眼"},
            new[]{"琴叶榕", "明亮光照", "5-7 天", "18-30", "忌频繁挪动与冷风"},
            new[]{"幸福树", "散射光", "5-7 天", "18-30", "喜湿润空气，防落叶"},
            new[]{"万年青", "耐阴", "5-7 天", "15-28", "汁液有刺激，避免误食"},
            new[]{"薄荷", "全日照喜湿", "2-3 天", "15-30", "勤打顶更爆盆，可水培"},
            new[]{"栀子花", "喜光，酸性土", "2-4 天", "15-28", "浇水加硫酸亚铁防黄叶"},
            new[]{"茉莉", "全日照", "1-2 天", "18-32", "晒不死的茉莉，花后重剪"},
            new[]{"月季", "全日照", "2-3 天", "15-28", "通风防白粉病黑斑病"},
            new[]{"三角梅", "全日照", "2-4 天，控水促花", "15-32", "耐旱怕涝，扣水出花"},
            new[]{"长寿花", "短日照", "5-7 天", "15-25", "夏季休眠少浇水"},
            new[]{"蟹爪兰", "散射光短日照", "5-7 天", "15-25", "花期忌挪动忌大雨"},
            new[]{"君子兰", "散射光", "7-10 天", "15-25", "叶向朝窗，忌积水"},
            new[]{"蝴蝶兰", "明亮散射光", "水苔干透 7-10 天", "18-28", "忌积水烂根，花期少动"},
            new[]{"杜鹃", "半阴，酸性土", "3-5 天", "12-25", "忌浓肥暴晒，雨水浇佳"},
            new[]{"茶花", "半阴，酸性土", "3-5 天", "10-25", "花蕾期疏蕾保壮蕾"},
            new[]{"绣球", "半阴", "2-3 天", "15-27", "土壤酸碱可调花色"},
            new[]{"天竺葵", "全日照", "4-6 天", "10-25", "夏季休眠遮阴控水"},
            new[]{"矮牵牛", "全日照", "2-3 天", "15-28", "勤摘心打顶花更多"},
            new[]{"太阳花", "全日照极耐旱", "2-4 天", "15-35", "播种扦插都易活"},
            new[]{"百合", "全日照", "3-5 天", "15-25", "种球深栽，花后养球"},
        };

        TextBox txtSearch;
        ListView lv;
        Label lblCount;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "花卉养护速查";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(780, 700);
            MinimumSize = new Size(760, 660);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "搜索：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtSearch = new TextBox { Width = 240 };
            txtSearch.TextChanged += (s, e) => RefreshList();
            p1.Controls.Add(txtSearch);
            p1.Controls.Add(new Label { Text = "（按名称或要点过滤）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p1);

            lblCount = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 2, 0, 2) };
            root.Controls.Add(lblCount);

            lv = new ListView { Width = 720, Height = 480, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("花卉", 120);
            lv.Columns.Add("光照需求", 130);
            lv.Columns.Add("浇水频率", 150);
            lv.Columns.Add("适宜温度", 90);
            lv.Columns.Add("养护要点", 220);
            root.Controls.Add(lv);

            root.Controls.Add(new Label
            {
                Text = "浇水频率为春秋生长季参考；夏季高温与冬季低温多数植物需减水或控水休眠。\r\n同种花卉在不同地区/室内外环境下差异较大。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            RefreshList();
        }

        void RefreshList()
        {
            string kw = txtSearch.Text.Trim();
            lv.BeginUpdate();
            lv.Items.Clear();
            int n = 0;
            foreach (var row in Data)
            {
                if (kw.Length > 0)
                {
                    bool hit = false;
                    foreach (var f in row)
                        if (f.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; }
                    if (!hit) continue;
                }
                var it = new ListViewItem(row[0]);
                it.SubItems.Add(row[1]);
                it.SubItems.Add(row[2]);
                it.SubItems.Add(row[3] + " ℃");
                it.SubItems.Add(row[4]);
                lv.Items.Add(it);
                n++;
            }
            lv.EndUpdate();
            lblCount.Text = kw.Length == 0
                ? "共 " + Data.Length + " 种常见花卉"
                : "匹配 " + n + " 种（关键词：" + kw + "）";
        }
    }
}
