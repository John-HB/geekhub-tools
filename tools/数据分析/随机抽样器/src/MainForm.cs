using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox txtNames;
    RadioButton rbFixed, rbRatio;
    NumericUpDown numN, numPct;
    CheckBox chkRepeat;
    ListBox lstResult;
    TextBox txtHistory;
    Label lblCount, lblStatus;

    string HistoryPath
    {
        get
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "随机抽样器");
            Directory.CreateDirectory(d);
            return Path.Combine(d, "history.txt");
        }
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "随机抽样器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(900, 620);
        MinimumSize = new Size(800, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        LoadHistory();
    }

    void BuildUI()
    {
        var gNames = new GroupBox { Text = "名单（每行一个，可粘贴或导入 txt）", Location = new Point(12, 12), Size = new Size(330, 540) };
        Controls.Add(gNames);
        txtNames = new TextBox { Multiline = true, Location = new Point(10, 20), Size = new Size(310, 440), ScrollBars = ScrollBars.Vertical };
        txtNames.TextChanged += (s, e) => UpdateCount();
        gNames.Controls.Add(txtNames);
        var btnImport = new Button { Text = "导入 txt", Location = new Point(10, 470), Width = 90 };
        btnImport.Click += (s, e) => ImportNames();
        gNames.Controls.Add(btnImport);
        var btnClear = new Button { Text = "清空", Location = new Point(110, 470), Width = 70 };
        btnClear.Click += (s, e) => { txtNames.Text = ""; };
        gNames.Controls.Add(btnClear);
        lblCount = new Label { Location = new Point(10, 508), Size = new Size(310, 22), AutoSize = false };
        gNames.Controls.Add(lblCount);

        var gMode = new GroupBox { Text = "抽样方式", Location = new Point(354, 12), Size = new Size(250, 250) };
        Controls.Add(gMode);
        rbFixed = new RadioButton { Text = "不放回抽 N 个：", Location = new Point(16, 28), AutoSize = true, Checked = true, Parent = gMode };
        numN = new NumericUpDown { Location = new Point(140, 26), Width = 80, Minimum = 1, Maximum = 100000, Value = 10, Parent = gMode };
        rbRatio = new RadioButton { Text = "按比例抽：", Location = new Point(16, 62), AutoSize = true, Parent = gMode };
        numPct = new NumericUpDown { Location = new Point(110, 60), Width = 80, Minimum = 0.01M, Maximum = 100, DecimalPlaces = 2, Value = 20, Parent = gMode };
        gMode.Controls.Add(new Label { Text = " %", Location = new Point(194, 62), AutoSize = true });
        chkRepeat = new CheckBox { Text = "允许重复（放回抽样）", Location = new Point(16, 96), AutoSize = true, Parent = gMode };

        var btnStart = new Button { Text = "开始抽样", Location = new Point(16, 140), Width = 120, Height = 36 };
        btnStart.Click += (s, e) => Sample();
        gMode.Controls.Add(btnStart);

        lblStatus = new Label { Location = new Point(16, 190), Size = new Size(220, 50), AutoSize = false, ForeColor = Color.DimGray };
        lblStatus.Text = "不放回抽样使用 Fisher-Yates 洗牌取前 N 个。";
        gMode.Controls.Add(lblStatus);

        var gResult = new GroupBox { Text = "抽样结果", Location = new Point(354, 270), Size = new Size(250, 282) };
        Controls.Add(gResult);
        lstResult = new ListBox { Location = new Point(10, 20), Size = new Size(230, 190) };
        gResult.Controls.Add(lstResult);
        var btnCopy = new Button { Text = "复制名单", Location = new Point(10, 220), Width = 110 };
        btnCopy.Click += (s, e) => CopyResult();
        gResult.Controls.Add(btnCopy);

        var gHist = new GroupBox { Text = "抽样记录（本地保存）", Location = new Point(616, 12), Size = new Size(270, 540) };
        Controls.Add(gHist);
        txtHistory = new TextBox { Multiline = true, ReadOnly = true, Location = new Point(10, 20), Size = new Size(250, 440), ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        gHist.Controls.Add(txtHistory);
        var btnClearHist = new Button { Text = "清空记录", Location = new Point(10, 470), Width = 110 };
        btnClearHist.Click += (s, e) => ClearHistory();
        gHist.Controls.Add(btnClearHist);
    }

    void UpdateCount()
    {
        int n = CountNames();
        lblCount.Text = "共 " + n + " 个有效名单。";
    }

    int CountNames()
    {
        int c = 0;
        foreach (var l in txtNames.Text.Split(new[] { '\r', '\n' }))
            if (l.Trim().Length > 0) c++;
        return c;
    }

    List<string> GetNames()
    {
        var list = new List<string>();
        foreach (var l in txtNames.Text.Split(new[] { '\r', '\n' }))
        {
            string t = l.Trim();
            if (t.Length > 0) list.Add(t);
        }
        return list;
    }

    void ImportNames()
    {
        using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部文件|*.*" })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                string text = File.ReadAllText(dlg.FileName, System.Text.Encoding.UTF8);
                txtNames.Text = text;
                UpdateCount();
            }
            catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "错误"); }
        }
    }

    void Sample()
    {
        try
        {
            var names = GetNames();
            if (names.Count == 0) { MessageBox.Show("名单为空。", "提示"); return; }

            int n;
            string modeText;
            if (rbFixed.Checked)
            {
                n = (int)numN.Value;
                modeText = "抽 " + n + " 个";
            }
            else
            {
                double pct = (double)numPct.Value;
                n = Math.Max(1, (int)Math.Round(names.Count * pct / 100.0, MidpointRounding.AwayFromZero));
                modeText = "按 " + numPct.Value + "% 抽（" + n + " 个）";
            }

            bool repeat = chkRepeat.Checked;
            if (!repeat && n > names.Count)
            {
                MessageBox.Show("抽样数 " + n + " 超过名单人数 " + names.Count + "（不放回）。", "提示");
                return;
            }

            var rnd = new Random();
            var picked = new List<string>();
            if (repeat)
            {
                for (int i = 0; i < n; i++)
                    picked.Add(names[rnd.Next(names.Count)]);
            }
            else
            {
                // Fisher-Yates 洗牌后取前 N
                var pool = new List<string>(names);
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = rnd.Next(i + 1);
                    var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
                }
                for (int i = 0; i < n; i++) picked.Add(pool[i]);
            }

            lstResult.BeginUpdate();
            lstResult.Items.Clear();
            for (int i = 0; i < picked.Count; i++)
                lstResult.Items.Add((i + 1) + ". " + picked[i]);
            lstResult.EndUpdate();

            string rec = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + modeText + "，名单 " + names.Count + " 人" + (repeat ? "（放回）" : "");
            AppendHistory(rec);
            lblStatus.Text = "已抽出 " + picked.Count + " 人。";
        }
        catch (Exception ex) { MessageBox.Show("抽样失败：" + ex.Message, "错误"); }
    }

    void CopyResult()
    {
        if (lstResult.Items.Count == 0) { MessageBox.Show("还没有抽样结果。", "提示"); return; }
        try
        {
            var sb = new StringBuilder();
            foreach (var it in lstResult.Items)
            {
                string s = it.ToString();
                // 复制时去掉序号前缀
                int dot = s.IndexOf(". ");
                sb.AppendLine(dot >= 0 && dot < 8 ? s.Substring(dot + 2) : s);
            }
            Clipboard.SetText(sb.ToString().TrimEnd());
            lblStatus.Text = "名单已复制到剪贴板。";
        }
        catch (Exception ex) { MessageBox.Show("复制失败：" + ex.Message, "错误"); }
    }

    // ---------- 记录 ----------
    void LoadHistory()
    {
        try
        {
            if (File.Exists(HistoryPath))
                txtHistory.Text = File.ReadAllText(HistoryPath, System.Text.Encoding.UTF8);
        }
        catch (Exception ex) { txtHistory.Text = "（记录读取失败：" + ex.Message + "）"; }
    }

    void AppendHistory(string rec)
    {
        try
        {
            File.AppendAllText(HistoryPath, rec + "\r\n", new UTF8Encoding(true));
            txtHistory.AppendText(rec + "\r\n");
        }
        catch (Exception ex) { MessageBox.Show("写入记录失败：" + ex.Message, "错误"); }
    }

    void ClearHistory()
    {
        var r = MessageBox.Show("确定清空全部抽样记录？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (r != DialogResult.Yes) return;
        try
        {
            if (File.Exists(HistoryPath)) File.Delete(HistoryPath);
            txtHistory.Text = "";
        }
        catch (Exception ex) { MessageBox.Show("清空失败：" + ex.Message, "错误"); }
    }
}
