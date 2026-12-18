using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace VaccinePlan
{
    public class MainForm : Form
    {
        static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GeekHubTools", "疫苗接种计划");

        // 国家免疫规划疫苗儿童免疫程序（0-6岁，共22剂次），月龄为应种起始月龄
        static readonly string[][] Schedule =
        {
            new[]{"乙肝疫苗 第1剂", "0"},
            new[]{"卡介苗", "0"},
            new[]{"乙肝疫苗 第2剂", "1"},
            new[]{"脊灰疫苗 第1剂", "2"},
            new[]{"脊灰疫苗 第2剂", "3"},
            new[]{"百白破疫苗 第1剂", "3"},
            new[]{"脊灰疫苗 第3剂", "4"},
            new[]{"百白破疫苗 第2剂", "4"},
            new[]{"百白破疫苗 第3剂", "5"},
            new[]{"流脑A多糖疫苗 第1剂", "6"},
            new[]{"乙肝疫苗 第3剂", "6"},
            new[]{"麻腮风疫苗 第1剂", "8"},
            new[]{"乙脑减毒疫苗 第1剂", "8"},
            new[]{"流脑A多糖疫苗 第2剂", "9"},
            new[]{"麻腮风疫苗 第2剂", "18"},
            new[]{"百白破疫苗 第4剂", "18"},
            new[]{"甲肝减毒疫苗", "18"},
            new[]{"乙脑减毒疫苗 第2剂", "24"},
            new[]{"流脑A+C多糖疫苗 第1剂", "36"},
            new[]{"脊灰疫苗 第4剂", "48"},
            new[]{"白破疫苗", "72"},
            new[]{"流脑A+C多糖疫苗 第2剂", "72"},
        };

        DateTimePicker dtpBirth;
        ListView lv;
        Label lblSum;
        bool loading;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "疫苗接种计划";
            Font = new Font("Microsoft YaHei UI", 9F);
            Size = new Size(690, 730);
            MinimumSize = new Size(670, 690);
            StartPosition = FormStartPosition.CenterScreen;

            var root = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(14), WrapContents = false, AutoScroll = true };

            var p1 = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 2, 0, 2) };
            p1.Controls.Add(new Label { Text = "宝宝出生日期：", AutoSize = true, Margin = new Padding(0, 6, 0, 0) });
            dtpBirth = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130 };
            dtpBirth.Value = DateTime.Today.AddMonths(-6);
            p1.Controls.Add(dtpBirth);
            p1.Controls.Add(new Label { Text = "勾选「已种」剂次会自动保存", AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(12, 6, 0, 0) });
            root.Controls.Add(p1);

            lblSum = new Label { AutoSize = true, ForeColor = Color.DarkSlateBlue, Margin = new Padding(0, 4, 0, 2), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            root.Controls.Add(lblSum);

            lv = new ListView { Width = 630, Height = 480, View = View.Details, FullRowSelect = true, CheckBoxes = true, GridLines = true };
            lv.Columns.Add("疫苗 / 剂次", 230);
            lv.Columns.Add("应种月龄", 100);
            lv.Columns.Add("应种日期", 120);
            lv.Columns.Add("状态", 150);
            lv.ItemChecked += Lv_ItemChecked;
            root.Controls.Add(lv);

            root.Controls.Add(new Label
            {
                Text = "依据国家免疫规划疫苗儿童免疫程序（2021年版）整理，共 22 剂次；红色=逾期未种，橙色=今日应种。\r\n各地可能安排替代疫苗（如灭活甲肝、IPV/bOPV 序贯接种、自费联合疫苗），请以接种门诊预约为准。仅供参考。",
                AutoSize = true, ForeColor = Color.Gray, Margin = new Padding(0, 8, 0, 0)
            });
            Controls.Add(root);

            dtpBirth.ValueChanged += (s, e) => { Save(); Rebuild(); };

            Rebuild();
        }

        void Lv_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (loading) return;
            UpdateRow(e.Item);
            Save();
            RefreshSum();
        }

        void UpdateRow(ListViewItem it)
        {
            DateTime due = (DateTime)it.Tag;
            if (it.Checked) { it.SubItems[3].Text = "已种 ✓"; it.ForeColor = Color.Gray; }
            else if (due < DateTime.Today) { it.SubItems[3].Text = "逾期未种！"; it.ForeColor = Color.Red; }
            else if (due == DateTime.Today) { it.SubItems[3].Text = "今日应种"; it.ForeColor = Color.DarkOrange; }
            else { it.SubItems[3].Text = "未到期待种"; it.ForeColor = Color.Black; }
        }

        void Rebuild()
        {
            loading = true;
            var checkedSet = new HashSet<string>();
            try
            {
                string f = Path.Combine(DataDir, "checked.txt");
                if (File.Exists(f))
                    foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
                        if (line.Trim().Length > 0) checkedSet.Add(line.Trim());
            }
            catch { }

            DateTime birth = dtpBirth.Value.Date;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var row in Schedule)
            {
                int months = int.Parse(row[1]);
                DateTime due = birth.AddMonths(months);
                var it = new ListViewItem(row[0]);
                it.SubItems.Add(months + " 月龄");
                it.SubItems.Add(due.ToString("yyyy-MM-dd"));
                it.SubItems.Add("");
                it.Tag = due;
                lv.Items.Add(it);
                if (checkedSet.Contains(row[0])) it.Checked = true;
                UpdateRow(it);
            }
            lv.EndUpdate();
            loading = false;
            RefreshSum();
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var names = new List<string>();
                foreach (ListViewItem it in lv.Items) if (it.Checked) names.Add(it.Text);
                File.WriteAllLines(Path.Combine(DataDir, "checked.txt"), names.ToArray(), Encoding.UTF8);
                File.WriteAllText(Path.Combine(DataDir, "birth.txt"), dtpBirth.Value.ToString("yyyy-MM-dd"), Encoding.UTF8);
            }
            catch { }
        }

        void RefreshSum()
        {
            int done = 0, late = 0, due = 0;
            foreach (ListViewItem it in lv.Items)
            {
                if (it.Checked) done++;
                else if (it.ForeColor == Color.Red) late++;
                else if (it.ForeColor == Color.DarkOrange) due++;
            }
            lblSum.Text = "共 " + lv.Items.Count + " 剂次｜已种 " + done + "｜逾期 " + late + "｜今日应种 " + due;
        }
    }
}
