using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WordCountTool
{
    internal class MainForm : Form
    {
        private readonly TextBox txtInput;
        private readonly ListView lvStats;
        private readonly Button btnLoadFile;
        private readonly Button btnManual;
        private readonly ToolStripStatusLabel lblStatus;
        private readonly StatusStrip status;
        private readonly Timer debounceTimer = new Timer();
        private static readonly Regex wordRegex = new Regex("[A-Za-z]+(?:'[A-Za-z]+)?", RegexOptions.Compiled);
        private static readonly Regex hanRegex = new Regex("[\u4e00-\u9fff]", RegexOptions.Compiled);
        private int runId;                 // 防抖任务代次，过期结果直接丢弃
        private bool manualMode;           // 超过 2MB 后改为按钮手动统计

        private const long LargeThresholdBytes = 2L * 1024 * 1024;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "文本字数统计";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 520);
            Size = new Size(900, 620);

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8, 6, 8, 6),
                AutoSize = true,
                WrapContents = false
            };
            btnLoadFile = new Button { Text = "从文件载入", AutoSize = true };
            btnLoadFile.Click += OnLoadFile;
            btnManual = new Button { Text = "立即统计", AutoSize = true, Visible = false };
            btnManual.Click += (s, e) => ScheduleStats();
            top.Controls.Add(btnLoadFile);
            top.Controls.Add(btnManual);

            txtInput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = false,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            txtInput.TextChanged += (s, e) =>
            {
                if (!manualMode)
                {
                    debounceTimer.Stop();
                    debounceTimer.Start();
                }
            };

            lvStats = new ListView
            {
                Dock = DockStyle.Right,
                Width = 250,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = true,
                MultiSelect = false
            };
            lvStats.Columns.Add("指标", 110);
            lvStats.Columns.Add("数值", 110, HorizontalAlignment.Right);
            AddStatItem("总字符数");
            AddStatItem("不含空白字符数");
            AddStatItem("中文汉字数");
            AddStatItem("英文单词数");
            AddStatItem("数字个数");
            AddStatItem("行数");
            AddStatItem("段落数");
            AddStatItem("UTF-8 字节数");
            AddStatItem("GBK 字节数");

            status = new StatusStrip();
            lblStatus = new ToolStripStatusLabel("粘贴或输入文本即可自动统计（300ms 防抖）");
            status.Items.Add(lblStatus);

            Controls.Add(txtInput);
            Controls.Add(lvStats);
            Controls.Add(top);
            Controls.Add(status);

            debounceTimer.Interval = 300;
            debounceTimer.Tick += (s, e) =>
            {
                debounceTimer.Stop();
                ScheduleStats();
            };
        }

        private void AddStatItem(string name)
        {
            var it = new ListViewItem(name);
            it.SubItems.Add("0");
            lvStats.Items.Add(it);
        }

        private void SetStat(string name, string value)
        {
            foreach (ListViewItem it in lvStats.Items)
            {
                if (it.Text == name)
                {
                    it.SubItems[1].Text = value;
                    return;
                }
            }
        }

        // 后台线程统计，避免大文本卡 UI
        private void ScheduleStats()
        {
            string text = txtInput.Text;
            int id = ++runId;
            Task.Run(() =>
            {
                TextStats st;
                try
                {
                    st = ComputeStats(text);
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                        lblStatus.Text = "统计出错：" + ex.Message));
                    return;
                }
                BeginInvoke(new Action(() =>
                {
                    if (id != runId) return; // 已有更新的统计，丢弃
                    ApplyStats(st);
                }));
            });
        }

        private static TextStats ComputeStats(string text)
        {
            var st = new TextStats();
            st.TotalChars = text.Length;
            st.Utf8Bytes = Encoding.UTF8.GetByteCount(text);
            try
            {
                st.GbkBytes = Encoding.GetEncoding(936).GetByteCount(text);
            }
            catch
            {
                st.GbkBytes = -1; // 代码页缺失时显示“-”
            }

            long nonWs = 0, digits = 0, newlines = 0;
            foreach (char c in text)
            {
                if (!char.IsWhiteSpace(c)) nonWs++;
                if (c >= '0' && c <= '9') digits++;
                if (c == '\n') newlines++;
            }
            st.NonWhitespace = nonWs;
            st.Digits = digits;
            st.Lines = text.Length == 0 ? 0 : newlines + 1;
            st.EnglishWords = wordRegex.Matches(text).Count;
            st.HanChars = hanRegex.Matches(text).Count;

            long paras = 0;
            foreach (var line in text.Split('\n'))
                if (line.Trim().Length > 0) paras++;
            st.Paragraphs = paras;
            return st;
        }

        private void ApplyStats(TextStats st)
        {
            SetStat("总字符数", st.TotalChars.ToString("N0"));
            SetStat("不含空白字符数", st.NonWhitespace.ToString("N0"));
            SetStat("中文汉字数", st.HanChars.ToString("N0"));
            SetStat("英文单词数", st.EnglishWords.ToString("N0"));
            SetStat("数字个数", st.Digits.ToString("N0"));
            SetStat("行数", st.Lines.ToString("N0"));
            SetStat("段落数", st.Paragraphs.ToString("N0"));
            SetStat("UTF-8 字节数", st.Utf8Bytes.ToString("N0"));
            SetStat("GBK 字节数", st.GbkBytes < 0 ? "-" : st.GbkBytes.ToString("N0"));
            lblStatus.Text = "统计完成：" + DateTime.Now.ToString("HH:mm:ss");

            // 超过 2MB：提示并改为手动统计
            if (!manualMode && st.Utf8Bytes > LargeThresholdBytes)
            {
                manualMode = true;
                btnManual.Visible = true;
                lblStatus.Text = "文本超过 2MB，已切换为手动统计（点击“立即统计”刷新）";
                MessageBox.Show("文本超过 2MB，为避免输入卡顿已停止实时统计。\n编辑后可点击“立即统计”按钮手动刷新。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnLoadFile(object sender, EventArgs e)
        {
            string path;
            using (var dlg = new OpenFileDialog
            {
                Title = "选择文本文件",
                Filter = "文本文件|*.txt;*.md;*.csv;*.log;*.json;*.xml|所有文件|*.*"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }

            try
            {
                byte[] bytes;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length > 20 * 1024 * 1024)
                    {
                        var r = MessageBox.Show("文件超过 20MB，载入和统计可能较慢，是否继续？",
                            "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (r != DialogResult.Yes) return;
                    }
                    bytes = new byte[fs.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = fs.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                }

                string text = DecodeText(bytes);
                runId++; // 作废进行中的统计
                txtInput.Text = text;
                ScheduleStats();
                lblStatus.Text = "已载入：" + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("载入文件失败：\n" + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 编码自动判断：BOM → 严格 UTF-8 试解码 → 回退 GBK
        private static string DecodeText(byte[] bytes)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3);

            try
            {
                return new UTF8Encoding(false, true).GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(936).GetString(bytes);
            }
        }
    }

    internal sealed class TextStats
    {
        public long TotalChars;
        public long NonWhitespace;
        public long HanChars;
        public long EnglishWords;
        public long Digits;
        public long Lines;
        public long Paragraphs;
        public long Utf8Bytes;
        public long GbkBytes;
    }
}
