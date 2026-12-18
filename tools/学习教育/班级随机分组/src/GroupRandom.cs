using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GroupRandom
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序异常：" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal class MainForm : Form
    {
        TextBox _txtNames;
        RadioButton _rbByCount, _rbBySize;
        NumericUpDown _numCount, _numSize;
        TextBox _txtResult;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "班级随机分组";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 560);

            var left = new Panel { Dock = DockStyle.Left, Width = 300, Padding = new Padding(8) };
            _txtNames = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Text = "张三\r\n李四\r\n王五\r\n赵六\r\n钱七\r\n孙八\r\n周九\r\n吴十\r\n郑一\r\n王二\r\n陈三\r\n林四" };
            var btnImport = new Button { Text = "导入名单 txt", Dock = DockStyle.Top, Height = 30 };
            var mode = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, FlowDirection = FlowDirection.TopDown, Padding = new Padding(2) };
            _rbByCount = new RadioButton { Text = "分成", AutoSize = true, Checked = true };
            _numCount = new NumericUpDown { Width = 50, Minimum = 1, Maximum = 20, Value = 3 };
            _rbBySize = new RadioButton { Text = "每组人数", AutoSize = true };
            _numSize = new NumericUpDown { Width = 50, Minimum = 1, Maximum = 50, Value = 4 };
            mode.Controls.Add(_rbByCount);
            mode.Controls.Add(_numCount);
            mode.Controls.Add(_rbBySize);
            mode.Controls.Add(_numSize);
            var btnGo = new Button { Text = "开始分组", Dock = DockStyle.Top, Height = 38, BackColor = Color.FromArgb(70, 130, 220), ForeColor = Color.White, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            var btnCopy = new Button { Text = "复制分组结果", Dock = DockStyle.Top, Height = 30 };

            left.Controls.Add(_txtNames);
            left.Controls.Add(mode);
            left.Controls.Add(btnGo);
            left.Controls.Add(btnImport);
            left.Controls.Add(btnCopy);
            btnImport.BringToFront();
            mode.BringToFront();
            btnGo.BringToFront();
            btnCopy.BringToFront();

            _txtResult = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new Font("Microsoft YaHei UI", 10.5F), ReadOnly = true, BackColor = Color.White };
            var lblHint = new Label { Dock = DockStyle.Top, Height = 24, Text = "分组结果（每组人数自动均衡 ±1）", ForeColor = Color.Gray };
            Controls.Add(_txtResult);
            Controls.Add(lblHint);
            Controls.Add(left);

            btnGo.Click += (s, e) => Group();
            btnImport.Click += (s, e) => Import();
            btnCopy.Click += (s, e) => { if (_txtResult.Text.Length > 0) { Clipboard.SetText(_txtResult.Text); MessageBox.Show("已复制到剪贴板", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information); } };
        }

        void Import()
        {
            using (var dlg = new OpenFileDialog { Filter = "文本文件|*.txt|全部|*.*" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                try
                {
                    var bytes = File.ReadAllBytes(dlg.FileName);
                    string text;
                    try { text = new UTF8Encoding(false, true).GetString(bytes); }
                    catch { text = Encoding.GetEncoding("GB18030").GetString(bytes); }
                    _txtNames.Text = text;
                    Group();
                }
                catch (Exception ex) { MessageBox.Show("读取失败：" + ex.Message, "错误"); }
            }
        }

        void Group()
        {
            var names = _txtNames.Lines.Where(l => !string.IsNullOrWhiteSpace(l.Trim())).Select(l => l.Trim()).ToList();
            if (names.Count == 0) { MessageBox.Show("请先输入名单（一行一个）。", "提示"); return; }

            int groups;
            if (_rbByCount.Checked)
                groups = Math.Min((int)_numCount.Value, names.Count);
            else
                groups = Math.Max(1, (int)Math.Ceiling(1.0 * names.Count / (double)_numSize.Value));

            Shuffle(names);
            var buckets = new List<List<string>>();
            for (int i = 0; i < groups; i++) buckets.Add(new List<string>());
            for (int i = 0; i < names.Count; i++) buckets[i % groups].Add(names[i]);

            var sb = new StringBuilder();
            sb.AppendLine("共 " + names.Count + " 人，分为 " + groups + " 组");
            sb.AppendLine();
            for (int i = 0; i < buckets.Count; i++)
            {
                sb.AppendLine("第" + (i + 1) + "组（" + buckets[i].Count + "人）：");
                sb.AppendLine("  " + string.Join("、", buckets[i]));
                sb.AppendLine();
            }
            _txtResult.Text = sb.ToString();
        }

        static void Shuffle<T>(List<T> list)
        {
            var rnd = new Random();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
