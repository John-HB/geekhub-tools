using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LuckyDrawTool
{
    internal class MainForm : Form
    {
        private readonly TextBox txtNames = new TextBox();
        private readonly Label lblCount = new Label();
        private readonly NumericUpDown numCount = new NumericUpDown();
        private readonly Button btnDraw = new Button();
        private readonly Button btnReset = new Button();
        private readonly Button btnCopy = new Button();
        private readonly Button btnImport = new Button();
        private readonly Label lblDisplay = new Label();
        private readonly ListView lvWinners = new ListView();
        private readonly ToolStripStatusLabel lblStatus = new ToolStripStatusLabel("请在左侧输入名单或导入 txt");

        private readonly Timer rollTimer = new Timer();
        private readonly Random rnd = new Random();
        private List<string> pool = new List<string>();      // 待抽人员
        private List<string> winners = new List<string>();   // 已抽中
        private bool rolling;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "随机点名抽奖";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(720, 520);
            Size = new Size(860, 600);

            // 左侧名单区
            var grpNames = new GroupBox { Text = "名单（一行一个名字）", Dock = DockStyle.Fill, Padding = new Padding(8) };
            txtNames.Multiline = true;
            txtNames.ScrollBars = ScrollBars.Vertical;
            txtNames.Dock = DockStyle.Fill;
            txtNames.TextChanged += (s, e) => RebuildPool();
            lblCount.AutoSize = true;
            lblCount.Dock = DockStyle.Bottom;
            lblCount.Text = "名单人数：0";
            btnImport.Text = "导入 txt";
            btnImport.AutoSize = true;
            btnImport.Dock = DockStyle.Bottom;
            btnImport.Click += OnImport;
            grpNames.Controls.Add(txtNames);
            grpNames.Controls.Add(lblCount);
            grpNames.Controls.Add(btnImport);

            // 右侧抽取区
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(8, 0, 0, 0) };
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var settingPanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Padding = new Padding(0, 4, 0, 4) };
            settingPanel.Controls.Add(new Label { Text = "一次抽", AutoSize = true, Padding = new Padding(0, 6, 4, 0) });
            numCount.Minimum = 1;
            numCount.Maximum = 100;
            numCount.Value = 1;
            numCount.Width = 60;
            settingPanel.Controls.Add(numCount);
            settingPanel.Controls.Add(new Label { Text = "人（抽中后不重复）", AutoSize = true, Padding = new Padding(0, 6, 16, 0) });
            btnDraw.Text = "开始滚动";
            btnDraw.AutoSize = true;
            btnDraw.Click += OnDrawClick;
            btnReset.Text = "重置";
            btnReset.AutoSize = true;
            btnReset.Click += OnReset;
            btnCopy.Text = "复制结果";
            btnCopy.AutoSize = true;
            btnCopy.Click += OnCopyResults;
            settingPanel.Controls.Add(btnDraw);
            settingPanel.Controls.Add(btnReset);
            settingPanel.Controls.Add(btnCopy);

            lblDisplay.Dock = DockStyle.Fill;
            lblDisplay.TextAlign = ContentAlignment.MiddleCenter;
            lblDisplay.Font = new Font("Microsoft YaHei UI", 28F, FontStyle.Bold);
            lblDisplay.ForeColor = Color.RoyalBlue;
            lblDisplay.Text = "GeekHub 抽奖";
            lblDisplay.BackColor = Color.FromArgb(245, 247, 250);

            var grpWinners = new GroupBox { Text = "已抽中列表", Dock = DockStyle.Fill, Padding = new Padding(4) };
            lvWinners.View = View.Details;
            lvWinners.FullRowSelect = true;
            lvWinners.Columns.Add("序号", 60);
            lvWinners.Columns.Add("姓名", 160);
            lvWinners.Dock = DockStyle.Fill;
            grpWinners.Controls.Add(lvWinners);

            right.Controls.Add(settingPanel, 0, 0);
            right.Controls.Add(lblDisplay, 0, 1);
            right.Controls.Add(new Label { Height = 8, Dock = DockStyle.Top }, 0, 2);
            right.Controls.Add(grpWinners, 0, 3);

            var split = new SplitContainer { Dock = DockStyle.Fill,  FixedPanel = FixedPanel.Panel1 };
            SplitterSafety.Set(split, 280);
            split.Panel1.Controls.Add(grpNames);
            split.Panel2.Controls.Add(right);

            var status = new StatusStrip();
            status.Items.Add(lblStatus);

            Controls.Add(split);
            Controls.Add(status);

            rollTimer.Interval = 80;
            rollTimer.Tick += OnRollTick;
            RebuildPool();
        }

        // 从名单文本重建待抽池（扣除已抽中）
        private void RebuildPool()
        {
            var all = new List<string>();
            foreach (var line in txtNames.Lines)
            {
                var name = line.Trim();
                if (name.Length > 0) all.Add(name);
            }
            var p = new List<string>();
            foreach (var name in all)
                if (!winners.Contains(name)) p.Add(name);
            pool = p;
            lblCount.Text = "名单人数：" + all.Count + "   待抽：" + pool.Count + "   已抽中：" + winners.Count;
            lblStatus.Text = string.Format("剩余候选人 {0} 人", pool.Count);
        }

        private void OnImport(object sender, EventArgs e)
        {
            string path;
            using (var dlg = new OpenFileDialog { Title = "导入名单", Filter = "文本文件|*.txt;*.csv|所有文件|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
            try
            {
                string text = DecodeText(File.ReadAllBytes(path));
                txtNames.Text = text;
                lblStatus.Text = "已导入：" + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("导入失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // BOM → 严格 UTF-8 → 回退 GBK
        private static string DecodeText(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(936).GetString(bytes);
            }
        }

        private void OnDrawClick(object sender, EventArgs e)
        {
            try
            {
                if (!rolling)
                {
                    int n = (int)numCount.Value;
                    if (pool.Count == 0)
                    {
                        MessageBox.Show("待抽名单为空，请输入名单或点击「重置」清空已抽中记录。",
                            "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (pool.Count < n)
                    {
                        MessageBox.Show(string.Format("剩余候选人只有 {0} 人，不足一次抽 {1} 人。\n可减小抽取人数或点击「重置」。", pool.Count, n),
                            "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    rolling = true;
                    btnDraw.Text = "停止";
                    numCount.Enabled = false;
                    rollTimer.Interval = 80; // 从 80ms 渐快到 30ms
                    rollTimer.Start();
                    lblStatus.Text = "滚动中……点击「停止」抽取结果";
                }
                else
                {
                    StopAndPick();
                }
            }
            catch (Exception ex)
            {
                rolling = false;
                rollTimer.Stop();
                btnDraw.Text = "开始滚动";
                numCount.Enabled = true;
                MessageBox.Show("抽取失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnRollTick(object sender, EventArgs e)
        {
            // 间隔渐快
            if (rollTimer.Interval > 30)
                rollTimer.Interval = Math.Max(30, rollTimer.Interval - 2);
            if (pool.Count == 0)
            {
                StopAndPick();
                return;
            }
            lblDisplay.Text = SampleDistinct(pool, Math.Min((int)numCount.Value, pool.Count));
        }

        // 随机取 n 个不重复名字
        private string SampleDistinct(List<string> source, int n)
        {
            int count = Math.Min(n, source.Count);
            var idx = new List<int>(source.Count);
            for (int i = 0; i < source.Count; i++) idx.Add(i);
            // 部分洗牌：只洗前 count 位
            for (int i = 0; i < count; i++)
            {
                int j = rnd.Next(i, idx.Count);
                int t = idx[i]; idx[i] = idx[j]; idx[j] = t;
            }
            var picked = new string[count];
            for (int i = 0; i < count; i++) picked[i] = source[idx[i]];
            return string.Join("  ", picked);
        }

        private void StopAndPick()
        {
            rollTimer.Stop();
            rolling = false;
            btnDraw.Text = "开始滚动";
            numCount.Enabled = true;

            int n = (int)numCount.Value;
            if (pool.Count == 0)
            {
                lblDisplay.Text = "名单已抽完";
                lblStatus.Text = "所有名字都已抽中，可点击「重置」重新开始";
                return;
            }
            if (pool.Count < n)
            {
                MessageBox.Show(string.Format("剩余候选人只有 {0} 人，不足一次抽 {1} 人。", pool.Count, n),
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 最终结果：随机取 n 个并移入已抽中
            var pickedNames = SampleList(pool, n);
            winners.AddRange(pickedNames);
            foreach (var name in pickedNames)
                pool.Remove(name);

            lblDisplay.Text = string.Join("  ", pickedNames);
            foreach (var name in pickedNames)
            {
                var item = new ListViewItem((lvWinners.Items.Count + 1).ToString());
                item.SubItems.Add(name);
                lvWinners.Items.Add(item);
            }
            lblStatus.Text = string.Format("本次抽中 {0} 人：{1}   剩余 {2} 人", n, string.Join("、", pickedNames), pool.Count);
            RebuildPool();
        }

        private List<string> SampleList(List<string> source, int n)
        {
            var idx = new List<int>(source.Count);
            for (int i = 0; i < source.Count; i++) idx.Add(i);
            for (int i = 0; i < n; i++)
            {
                int j = rnd.Next(i, idx.Count);
                int t = idx[i]; idx[i] = idx[j]; idx[j] = t;
            }
            var result = new List<string>();
            for (int i = 0; i < n; i++) result.Add(source[idx[i]]);
            return result;
        }

        private void OnReset(object sender, EventArgs e)
        {
            winners.Clear();
            lvWinners.Items.Clear();
            RebuildPool();
            lblDisplay.Text = "GeekHub 抽奖";
            lblStatus.Text = "已重置，全部人员重新参与抽取";
        }

        private void OnCopyResults(object sender, EventArgs e)
        {
            try
            {
                if (lvWinners.Items.Count == 0)
                {
                    MessageBox.Show("还没有抽中记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var sb = new StringBuilder();
                foreach (ListViewItem it in lvWinners.Items)
                    sb.Append(it.SubItems[0].Text).Append(". ").AppendLine(it.SubItems[1].Text);
                Clipboard.SetText(sb.ToString());
                lblStatus.Text = "已复制 " + lvWinners.Items.Count + " 条结果到剪贴板";
            }
            catch (ExternalException)
            {
                MessageBox.Show("复制失败：剪贴板可能被其他程序占用，请稍后重试。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            rollTimer.Stop();
            base.OnFormClosing(e);
        }
    }
}
