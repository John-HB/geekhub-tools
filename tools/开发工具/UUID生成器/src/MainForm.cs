using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace UuidTool
{
    public class MainForm : Form
    {
        readonly NumericUpDown numCount = new NumericUpDown();
        readonly CheckBox chkUpper = new CheckBox();
        readonly CheckBox chkBraces = new CheckBox();
        readonly CheckBox chkNoHyphen = new CheckBox();
        readonly CheckBox chkSort = new CheckBox();
        readonly CheckBox chkNumbered = new CheckBox();
        readonly TextBox txtOut = new TextBox();
        readonly Label lblInfo = new Label();
        readonly Label lblPreview = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "UUID 生成器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(660, 420);
            Size = new Size(740, 520);

            var lblCount = new Label { Text = "数量：", AutoSize = true, Location = new Point(12, 15) };
            numCount.SetBounds(60, 11, 66, 23);
            numCount.Minimum = 1;
            numCount.Maximum = 1000;
            numCount.Value = 5;

            chkUpper.SetBounds(140, 13, 20, 22); chkUpper.Text = "大写"; chkUpper.AutoSize = true;
            chkBraces.SetBounds(212, 13, 20, 22); chkBraces.Text = "含花括号"; chkBraces.AutoSize = true;
            chkNoHyphen.SetBounds(318, 13, 20, 22); chkNoHyphen.Text = "去连字符"; chkNoHyphen.AutoSize = true;
            chkSort.SetBounds(410, 13, 20, 22); chkSort.Text = "按字典序排序"; chkSort.AutoSize = true;
            chkNumbered.SetBounds(545, 13, 20, 22); chkNumbered.Text = "每行加序号"; chkNumbered.AutoSize = true;

            var btnGen = new Button { Text = "生成", Size = new Size(76, 26), Location = new Point(10, 42) };
            var btnCopyAll = new Button { Text = "复制全部", Size = new Size(80, 26), Location = new Point(92, 42) };
            var btnCopySel = new Button { Text = "复制选中", Size = new Size(80, 26), Location = new Point(178, 42) };

            lblPreview.AutoSize = true;
            lblPreview.Location = new Point(272, 49);
            lblPreview.ForeColor = Color.DimGray;

            txtOut.SetBounds(12, 78, 704, 368);
            txtOut.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            txtOut.Multiline = true;
            txtOut.WordWrap = false;
            txtOut.ScrollBars = ScrollBars.Both;
            txtOut.ReadOnly = true;
            txtOut.BackColor = Color.White;
            txtOut.Font = new Font("Consolas", 10F);

            lblInfo.SetBounds(12, 456, 704, 22);
            lblInfo.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblInfo.ForeColor = Color.DimGray;
            lblInfo.Text = "双击某一行可直接复制该 UUID；调整数量与格式后点击「生成」重新生成。";

            btnGen.Click += delegate { Generate(); };
            btnCopyAll.Click += delegate { CopyText(txtOut.Text); };
            btnCopySel.Click += delegate
            {
                string sel = txtOut.SelectedText;
                if (sel.Length == 0)
                {
                    MessageBox.Show("请先在结果框中选中要复制的内容", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                CopyText(sel);
            };
            // 双击行内任意位置复制整行 UUID
            txtOut.MouseDoubleClick += delegate
            {
                int index = txtOut.GetCharIndexFromPosition(txtOut.PointToClient(Cursor.Position));
                int start = txtOut.Text.LastIndexOf('\n', Math.Max(index - 1, 0)) + 1;
                if (start < 0) start = 0;
                int end = txtOut.Text.IndexOf('\n', start);
                if (end < 0) end = txtOut.Text.Length;
                string line = txtOut.Text.Substring(start, end - start);
                if (line.Length > 0) CopyText(line);
            };
            // 数量框按回车直接生成
            numCount.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Generate(); } };

            foreach (CheckBox c in new CheckBox[] { chkUpper, chkBraces, chkNoHyphen, chkSort, chkNumbered })
                c.CheckedChanged += delegate { UpdatePreview(); };

            Controls.AddRange(new Control[]
            {
                lblCount, numCount, chkUpper, chkBraces, chkNoHyphen, chkSort,
                btnGen, btnCopyAll, btnCopySel, lblPreview, txtOut, lblInfo
            });

            Load += delegate { UpdatePreview(); Generate(); };
        }

        // 按当前格式选项实时预览一个示例 UUID
        void UpdatePreview()
        {
            lblPreview.Text = "格式示例：" + FormatOne("8d5b4c1a9b2c4e7fa1b2c3d4e5f60718");
        }

        string FormatOne(string raw)
        {
            string g = chkNoHyphen.Checked ? raw.Replace("-", "") : raw;
            if (chkUpper.Checked) g = g.ToUpperInvariant();
            if (chkBraces.Checked) g = "{" + g + "}";
            return g;
        }

        void Generate()
        {
            int n = (int)numCount.Value;
            var list = new List<string>(n);
            for (int i = 0; i < n; i++) list.Add(Guid.NewGuid().ToString("D"));
            if (chkSort.Checked) list.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder(n * 44);
            for (int i = 0; i < list.Count; i++)
            {
                if (chkNumbered.Checked) sb.Append(i + 1).Append(". ");
                sb.Append(FormatOne(list[i])).Append('\n');
            }
            txtOut.Text = sb.ToString();
            lblInfo.ForeColor = Color.SeaGreen;
            lblInfo.Text = string.Format("已生成 {0} 个 UUID{1}{2}",
                n,
                chkSort.Checked ? "（已按字典序排序）" : "",
                chkNumbered.Checked ? "（含序号前缀）" : "");
        }

        void CopyText(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            try { Clipboard.SetText(s.TrimEnd('\r', '\n')); }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
