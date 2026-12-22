using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Iec104Parser
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        private TextBox txtInput;
        private TreeView tree;
        private Label lblStatus;
        private static readonly Color C_ACCENT = Color.FromArgb(30, 105, 185);
        private static readonly Color C_BG = Color.FromArgb(245, 248, 252);

        public MainForm()
        {
            Text = "104 报文解析器";
            Size = new Size(1000, 700);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = C_BG;
            Font = new Font("Microsoft YaHei UI", 10F);
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            BuildUI();
            LoadSample();
        }

        private void BuildUI()
        {
            // 顶部标题
            var top = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10) };
            var title = new Label { Text = "⚡ 104 报文解析器", Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                ForeColor = C_ACCENT, AutoSize = true, Location = new Point(14, 12) };
            var tip = new Label { Text = "粘贴十六进制报文或打开日志，自动识别 I/S/U 帧并解析 ASDU", ForeColor = Color.Gray,
                AutoSize = true, Location = new Point(210, 17) };
            top.Controls.Add(title); top.Controls.Add(tip);

            // 输入区
            var inputPanel = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10) };
            txtInput = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 10F), Text = "" };
            inputPanel.Controls.Add(txtInput);

            // 按钮栏
            var bar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.White, Padding = new Padding(14, 9, 14, 9) };
            AddButton(bar, "解析报文", BtnParse_Click, 90, C_ACCENT, true);
            AddButton(bar, "打开日志文件…", BtnOpen_Click, 120, Color.FromArgb(90, 100, 120));
            AddButton(bar, "清空", BtnClear_Click, 70, Color.FromArgb(90, 100, 120));
            AddButton(bar, "示例", BtnSample_Click, 70, Color.FromArgb(90, 100, 120));
            var lbl = new Label { Text = "支持空格/逗号/换行分隔，自动跳过非 hex 字符", ForeColor = Color.Gray,
                AutoSize = true, Location = new Point(390, 16) };
            bar.Controls.Add(lbl);

            // 结果树
            tree = new TreeView { Dock = DockStyle.Fill, BackColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 10F), LineColor = Color.FromArgb(200,210,225), Indent = 22, ShowLines = true };

            lblStatus = new Label { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.White, ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0), Text = "就绪" };

            Controls.Add(tree); Controls.Add(lblStatus); Controls.Add(bar); Controls.Add(inputPanel); Controls.Add(top);
        }

        private void AddButton(Panel p, string text, EventHandler click, int width, Color color, bool primary = false)
        {
            int x = 14;
            foreach (Control c in p.Controls) if (c is Button) x += c.Width + 8;
            var b = new Button { Text = text, Location = new Point(x, 8), Size = new Size(width, 32),
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.Click += click;
            p.Controls.Add(b);
        }

        private void BtnParse_Click(object sender, EventArgs e)
        {
            var frames = Parser.ParseText(txtInput.Text);
            ShowFrames(frames);
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "文本文件|*.txt;*.log;*.csv|所有文件|*.*", Title = "打开报文日志" };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                txtInput.Text = File.ReadAllText(dlg.FileName, Encoding.Default);
                ShowFrames(Parser.ParseText(txtInput.Text));
            }
            catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            txtInput.Clear(); tree.Nodes.Clear(); lblStatus.Text = "就绪";
        }

        private void BtnSample_Click(object sender, EventArgs e) { LoadSample(); }

        private void LoadSample()
        {
            // 总召唤 + 启动帧 + 单点遥信 + S帧 的示例
            txtInput.Text =
                "68 04 07 00 00 00\n" +
                "68 04 0B 00 00 00\n" +
                "68 0E 00 00 00 00 64 01 06 00 01 00 00 00 00\n" +
                "68 0E 02 00 02 00 64 01 07 00 01 00 00 00 00\n" +
                "68 0F 04 00 04 00 01 01 03 00 01 00 01 00 01 00 01 00 00\n" +
                "68 04 01 00 0A 00";
            ShowFrames(Parser.ParseText(txtInput.Text));
        }

        private void ShowFrames(List<ParsedFrame> frames)
        {
            tree.Nodes.Clear();
            int iCount = 0, sCount = 0, uCount = 0, errCount = 0;
            foreach (var f in frames)
            {
                var node = new TreeNode(string.Format("[{0}] {1}", f.Index, f.Summary));
                node.ForeColor = f.Error != null ? Color.FromArgb(200, 60, 60) : (f.FrameType == "I" ? C_ACCENT : (f.FrameType == "S" ? Color.FromArgb(70, 140, 90) : Color.FromArgb(150, 100, 40)));
                var raw = new TreeNode("原始报文: " + f.RawHex);
                raw.ForeColor = Color.Gray;
                node.Nodes.Add(raw);
                if (f.Error != null)
                    node.Nodes.Add("✗ 解析错误: " + f.Error);
                else
                {
                    foreach (var fld in f.Fields)
                    {
                        var n = new TreeNode(string.Format("{0}: {1}{2}", fld.Name, fld.Value,
                            string.IsNullOrEmpty(fld.Note) ? "" : "   [" + fld.Note + "]"));
                        n.ForeColor = Color.FromArgb(45, 55, 70);
                        node.Nodes.Add(n);
                    }
                }
                tree.Nodes.Add(node);
                if (f.Error != null) errCount++;
                else if (f.FrameType == "I") iCount++;
                else if (f.FrameType == "S") sCount++;
                else if (f.FrameType == "U") uCount++;
            }
            tree.ExpandAll();
            lblStatus.Text = string.Format("共 {0} 帧：I={1}  S={2}  U={3}  错误={4}", frames.Count, iCount, sCount, uCount, errCount);
        }
    }
}
