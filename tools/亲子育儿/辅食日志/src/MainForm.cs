using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace FoodLog
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "辅食日志");

        class Rec { public DateTime Date; public string Food, Reaction; }

        TextBox txtAge, txtFood;
        DateTimePicker dtp;
        ComboBox cbRe;
        Label lblMsg, lblSuggest, lblStat;
        ListView lv;
        readonly List<Rec> recs = new List<Rec>();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "辅食日志";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(720, 700);
            MinimumSize = new Size(700, 660);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "宝宝月龄：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtAge = new TextBox { Text = "6", Width = 60 };
            p1.Controls.Add(txtAge);
            p1.Controls.Add(new Label { Text = "月（6-24 月龄建议如下）", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(6, 6, 0, 0) });
            root.Controls.Add(p1);

            lblSuggest = new Label { AutoSize = false, Width = 660, Height = 44, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 2, 0, 2) };
            root.Controls.Add(lblSuggest);

            var p2 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 2) };
            p2.Controls.Add(new Label { Text = "食材：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            txtFood = new TextBox { Width = 150 };
            p2.Controls.Add(txtFood);
            p2.Controls.Add(new Label { Text = "日期：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            dtp = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            p2.Controls.Add(dtp);
            p2.Controls.Add(new Label { Text = "反应：", AutoSize = true, Margin = new Padding(10, 6, 0, 0) });
            cbRe = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            cbRe.Items.AddRange(new object[] { "正常", "轻度不适", "疑似过敏", "过敏" });
            cbRe.SelectedIndex = 0;
            p2.Controls.Add(cbRe);
            var btnAdd = new Button { Text = "添加", Width = 70, Height = 27 };
            btnAdd.Click += (s, e) => AddRec();
            p2.Controls.Add(btnAdd);
            var btnDel = new Button { Text = "删除选中", Width = 86, Height = 27 };
            btnDel.Click += (s, e) => DelRec();
            p2.Controls.Add(btnDel);
            root.Controls.Add(p2);

            lblMsg = new Label { ForeColor = Color.Red, AutoSize = true, Margin = new Padding(0, 3, 0, 0) };
            root.Controls.Add(lblMsg);

            lv = new ListView { Width = 660, Height = 300, View = View.Details, FullRowSelect = true, GridLines = true };
            lv.Columns.Add("日期", 110);
            lv.Columns.Add("食材", 280);
            lv.Columns.Add("反应", 220);
            root.Controls.Add(lv);

            lblStat = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 6, 0, 0), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            root.Controls.Add(lblStat);

            root.Controls.Add(new Label
            {
                Text = "添加辅食原则：由少到多、由稀到稠、由单一到多样；每次只加一种新食材并观察 2-3 天。\r\n若出现皮疹、呕吐、腹泻等疑似过敏反应，应立即停用该食材并咨询医生。内容仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 6, 0, 0)
            });
            Controls.Add(root);

            txtAge.TextChanged += (s, e) => ShowSuggest();
            txtFood.TextChanged += (s, e) => lblMsg.Text = "";

            LoadData();
            ShowSuggest();
            RefreshList();
        }

        // 内置建议食材表（6-24 月）
        string Suggest(int m)
        {
            if (m < 6) return "6 月龄前以母乳/配方奶为主，不建议添加辅食。";
            if (m == 6) return "高铁米粉、南瓜泥、胡萝卜泥、苹果泥、香蕉泥";
            if (m == 7) return "稠米粉粥、土豆泥、梨泥、蛋黄泥（少量试敏）";
            if (m == 8) return "猪肝泥（少量）、豆腐泥、碎菜泥、红薯泥";
            if (m == 9) return "烂面条、鸡肉泥、猪肉泥、蛋黄羹";
            if (m == 10) return "软饭、碎菜、无刺鱼泥、手指食物（香蕉条等）";
            if (m == 11) return "小馄饨、蒸蛋羹、软面片、豆腐块";
            if (m == 12) return "软米饭、肉末、小块水果、少量奶酪";
            if (m <= 18) return "软米饭、小饺子、蒸蛋、块状蔬菜、少量酸奶";
            if (m <= 24) return "家常饭菜（少盐少糖）、全蛋、豆制品、坚果磨粉";
            return "已过 24 月龄：可随家庭饮食，继续少盐少糖、谨防呛噎。";
        }

        void ShowSuggest()
        {
            int m;
            if (!int.TryParse(txtAge.Text.Trim(), out m) || m < 0 || m > 36)
            {
                lblSuggest.Text = "请输入 0-36 的整数月龄";
                return;
            }
            lblSuggest.Text = Suggest(m);
        }

        void AddRec()
        {
            lblMsg.Text = "";
            string food = txtFood.Text.Trim();
            if (food.Length == 0) { lblMsg.Text = "请输入食材名称"; return; }
            recs.Add(new Rec { Date = dtp.Value.Date, Food = food, Reaction = cbRe.Text });
            txtFood.Text = "";
            Save();
            RefreshList();
        }

        void DelRec()
        {
            if (lv.SelectedItems.Count == 0) return;
            var it = lv.SelectedItems[0];
            if (MessageBox.Show("确定删除 " + it.Text + " 的记录「" + it.SubItems[1].Text + "」吗？",
                "确认删除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            DateTime d = (DateTime)it.Tag;
            string food = it.SubItems[1].Text;
            recs.RemoveAll(r => r.Date == d && r.Food == food);
            Save();
            RefreshList();
        }

        void RefreshList()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            int allergy = 0;
            for (int i = recs.Count - 1; i >= 0; i--)   // 最新在前
            {
                var r = recs[i];
                bool bad = r.Reaction.IndexOf("过敏", StringComparison.Ordinal) >= 0;
                if (bad) allergy++;
                bool mild = r.Reaction == "轻度不适";
                var it = new ListViewItem((bad ? "● " : "") + r.Date.ToString("yyyy-MM-dd"));
                it.SubItems.Add(r.Food);
                it.SubItems.Add(r.Reaction);
                it.Tag = r.Date;
                if (bad) it.ForeColor = Color.Red;
                else if (mild) it.ForeColor = Color.DarkOrange;
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            lblStat.Text = "共 " + recs.Count + " 条记录｜疑似过敏/过敏 " + allergy + " 条（红点标记）";
        }

        // ---------- 持久化（CSV，手写转义） ----------
        static string Esc(string s)
        {
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                foreach (var r in recs)
                    sb.AppendLine(r.Date.ToString("yyyy-MM-dd") + "," + Esc(r.Food) + "," + Esc(r.Reaction));
                File.WriteAllText(Path.Combine(DataDir, "records.csv"), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        void LoadData()
        {
            try
            {
                string f = Path.Combine(DataDir, "records.csv");
                if (!File.Exists(f)) return;
                foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    var p = ParseLine(line);
                    if (p.Length < 3) continue;
                    DateTime d;
                    if (DateTime.TryParseExact(p[0], "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d))
                        recs.Add(new Rec { Date = d, Food = p[1], Reaction = p[2] });
                }
            }
            catch { }
        }

        static string[] ParseLine(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool inQ = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQ)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQ = false;
                    }
                    else cur.Append(c);
                }
                else
                {
                    if (c == '"') inQ = true;
                    else if (c == ',') { list.Add(cur.ToString()); cur.Length = 0; }
                    else cur.Append(c);
                }
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }
    }
}
