using System;
using System.Collections.Generic;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace PasswordGenerator
{
    public class MainForm : Form
    {
        private const string SYMBOLS = "!@#$%^&*()-_=+[]{};:,.<>?";
        private static readonly char[] CONFUSABLE = { '0', 'O', '1', 'l', 'I' };

        private readonly GroupBox _grpChars = new GroupBox();
        private readonly CheckBox _chkUpper = new CheckBox();
        private readonly CheckBox _chkLower = new CheckBox();
        private readonly CheckBox _chkDigit = new CheckBox();
        private readonly CheckBox _chkSymbol = new CheckBox();
        private readonly CheckBox _chkExclude = new CheckBox();
        private readonly Label _lblPool = new Label();
        private readonly TrackBar _trkLen = new TrackBar();
        private readonly Label _lblLen = new Label();
        private readonly NumericUpDown _numCount = new NumericUpDown();
        private readonly Button _btnGen = new Button();
        private readonly Label _lblStrength = new Label();
        private readonly ListBox _lstResult = new ListBox();
        private readonly Button _btnCopySel = new Button();
        private readonly Button _btnCopyAll = new Button();
        private readonly Label _lblStatus = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            SetupUi();
            UpdateStrength();
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "密码生成器";
            ClientSize = new Size(436, 416);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _grpChars.Text = "字符集";
            _grpChars.Location = new Point(12, 10);
            _grpChars.Size = new Size(412, 118);

            _chkUpper.Text = "大写 A-Z";
            _chkUpper.Location = new Point(14, 24);
            _chkUpper.AutoSize = true;
            _chkUpper.Checked = true;
            _chkLower.Text = "小写 a-z";
            _chkLower.Location = new Point(110, 24);
            _chkLower.AutoSize = true;
            _chkLower.Checked = true;
            _chkDigit.Text = "数字 0-9";
            _chkDigit.Location = new Point(206, 24);
            _chkDigit.AutoSize = true;
            _chkDigit.Checked = true;
            _chkSymbol.Text = "符号 " + SYMBOLS.Substring(0, 10);
            _chkSymbol.Location = new Point(296, 24);
            _chkSymbol.AutoSize = true;
            _chkSymbol.Checked = true;

            _chkExclude.Text = "排除易混淆字符 (0O1lI)";
            _chkExclude.Location = new Point(14, 56);
            _chkExclude.AutoSize = true;
            _chkExclude.Checked = true; // 默认勾选

            _lblPool.Location = new Point(14, 88);
            _lblPool.AutoSize = true;
            _lblPool.ForeColor = Color.DimGray;

            foreach (var cb in new[] { _chkUpper, _chkLower, _chkDigit, _chkSymbol, _chkExclude })
                cb.CheckedChanged += (s, e) => UpdateStrength();
            _grpChars.Controls.AddRange(new Control[]
            {
                _chkUpper, _chkLower, _chkDigit, _chkSymbol, _chkExclude, _lblPool
            });

            var lblLenTitle = new Label { Text = "长度：", Location = new Point(12, 142), AutoSize = true };
            _trkLen.Location = new Point(60, 132);
            _trkLen.Size = new Size(300, 40);
            _trkLen.Minimum = 6;
            _trkLen.Maximum = 64;
            _trkLen.Value = 16;
            _trkLen.TickStyle = TickStyle.None;
            _trkLen.ValueChanged += (s, e) => UpdateStrength();
            _lblLen.Location = new Point(372, 142);
            _lblLen.AutoSize = true;
            _lblLen.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            _lblLen.Text = "16";

            var lblCount = new Label { Text = "生成数量 (1-100)：", Location = new Point(12, 186), AutoSize = true };
            _numCount.Location = new Point(126, 182);
            _numCount.Size = new Size(56, 24);
            _numCount.Minimum = 1;
            _numCount.Maximum = 100;
            _numCount.Value = 5;

            _btnGen.Location = new Point(210, 178);
            _btnGen.Size = new Size(110, 30);
            _btnGen.Text = "生成密码";
            _btnGen.Click += (s, e) => Generate();

            _lblStrength.Location = new Point(12, 220);
            _lblStrength.AutoSize = true;
            _lblStrength.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);

            _lstResult.Location = new Point(12, 246);
            _lstResult.Size = new Size(412, 122);
            _lstResult.Font = new Font("Consolas", 10F); // 密码用等宽字体更易读
            _lstResult.DoubleClick += (s, e) => CopySelected();

            _btnCopySel.Location = new Point(12, 376);
            _btnCopySel.Size = new Size(96, 28);
            _btnCopySel.Text = "复制选中";
            _btnCopySel.Click += (s, e) => CopySelected();

            _btnCopyAll.Location = new Point(116, 376);
            _btnCopyAll.Size = new Size(96, 28);
            _btnCopyAll.Text = "复制全部";
            _btnCopyAll.Click += (s, e) => CopyAll();

            _lblStatus.Location = new Point(228, 382);
            _lblStatus.AutoSize = true;
            _lblStatus.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[]
            {
                _grpChars, lblLenTitle, _trkLen, _lblLen,
                lblCount, _numCount, _btnGen, _lblStrength,
                _lstResult, _btnCopySel, _btnCopyAll, _lblStatus
            });
        }

        // ----- 字符池与强度 -----
        private string BuildPool()
        {
            var sb = new StringBuilder();
            if (_chkUpper.Checked) sb.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ");
            if (_chkLower.Checked) sb.Append("abcdefghijklmnopqrstuvwxyz");
            if (_chkDigit.Checked) sb.Append("0123456789");
            if (_chkSymbol.Checked) sb.Append(SYMBOLS);
            if (_chkExclude.Checked)
            {
                var kept = new StringBuilder();
                foreach (char c in sb.ToString())
                {
                    bool bad = false;
                    foreach (char x in CONFUSABLE)
                        if (c == x) { bad = true; break; }
                    if (!bad) kept.Append(c);
                }
                sb = kept;
            }
            return sb.ToString();
        }

        private void UpdateStrength()
        {
            string pool = BuildPool();
            int len = _trkLen.Value;
            _lblLen.Text = len.ToString();
            _lblPool.Text = "字符池：" + pool.Length + " 个字符";

            double bits = pool.Length > 1 ? len * Math.Log(pool.Length, 2) : 0;
            string level;
            Color color;
            if (bits < 40) { level = "弱"; color = Color.Firebrick; }
            else if (bits < 60) { level = "中"; color = Color.DarkOrange; }
            else if (bits < 90) { level = "强"; color = Color.SeaGreen; }
            else { level = "极强"; color = Color.MediumBlue; }
            _lblStrength.Text = "强度：" + level + "（约 " + Math.Round(bits) + " bit）";
            _lblStrength.ForeColor = pool.Length == 0 ? Color.Gray : color;
        }

        // ----- 生成 -----
        private void Generate()
        {
            string pool = BuildPool();
            if (pool.Length == 0)
            {
                MessageBox.Show("请至少勾选一个字符集。", "密码生成器",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int len = _trkLen.Value;
            int count = (int)_numCount.Value;
            _lstResult.Items.Clear();
            foreach (string pwd in GenerateBatch(pool, len, count))
                _lstResult.Items.Add(pwd);
            _lblStatus.Text = "已生成 " + count + " 条";
        }

        private static List<string> GenerateBatch(string pool, int len, int count)
        {
            var chars = pool.ToCharArray();
            var result = new List<string>();
            // 密码学安全随机，拒绝采样消除模偏差
            using (var rng = RandomNumberGenerator.Create())
            {
                uint poolLen = (uint)chars.Length;
                uint limit = uint.MaxValue - (uint.MaxValue % poolLen);
                var buf = new byte[4];
                for (int n = 0; n < count; n++)
                {
                    var sb = new StringBuilder(len);
                    for (int i = 0; i < len; i++)
                    {
                        uint v;
                        do
                        {
                            rng.GetBytes(buf);
                            v = BitConverter.ToUInt32(buf, 0);
                        } while (v >= limit);
                        sb.Append(chars[v % poolLen]);
                    }
                    result.Add(sb.ToString());
                }
            }
            return result;
        }

        // ----- 复制 -----
        private void CopySelected()
        {
            if (_lstResult.SelectedItem == null)
            {
                _lblStatus.Text = "请先在列表中选中一条";
                return;
            }
            try
            {
                Clipboard.SetText((string)_lstResult.SelectedItem);
                _lblStatus.Text = "已复制 1 条密码";
            }
            catch
            {
                _lblStatus.Text = "复制失败（剪贴板被占用），请重试";
            }
        }

        private void CopyAll()
        {
            if (_lstResult.Items.Count == 0)
            {
                _lblStatus.Text = "还没有生成结果";
                return;
            }
            var all = new StringBuilder();
            foreach (object item in _lstResult.Items)
                all.AppendLine((string)item);
            try
            {
                Clipboard.SetText(all.ToString().TrimEnd());
                _lblStatus.Text = "已复制全部 " + _lstResult.Items.Count + " 条";
            }
            catch
            {
                _lblStatus.Text = "复制失败（剪贴板被占用），请重试";
            }
        }
    }
}
