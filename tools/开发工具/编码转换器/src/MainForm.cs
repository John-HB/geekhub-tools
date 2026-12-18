using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace EncoderTool
{
    public class MainForm : Form
    {
        readonly TextBox txtIn = new TextBox();
        readonly TextBox txtOut = new TextBox();
        readonly Label lblInfo = new Label();

        static readonly string[] Actions =
        {
            "Base64 编码", "Base64 解码",
            "URL 编码", "URL 解码",
            "Unicode 转义", "Unicode 还原",
            "转 HEX", "HEX 还原",
            "HTML 实体编码", "HTML 实体解码"
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "编码转换器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(780, 500);
            Size = new Size(920, 600);

            var lblIn = new Label { Text = "输入：", AutoSize = true, Location = new Point(10, 14) };
            txtIn.SetBounds(10, 36, 340, 450);
            txtIn.Multiline = true;
            txtIn.WordWrap = false;
            txtIn.ScrollBars = ScrollBars.Both;
            txtIn.Font = new Font("Consolas", 10F);
            txtIn.AcceptsTab = true;
            txtIn.AcceptsReturn = true;
            txtIn.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            txtIn.Text = "Hello，GeekHub！你好，世界 123";

            var flow = new FlowLayoutPanel
            {
                Location = new Point(360, 36),
                Size = new Size(130, 450),
                FlowDirection = FlowDirection.TopDown,
                Anchor = AnchorStyles.Top,
                WrapContents = false
            };
            for (int i = 0; i < Actions.Length; i++)
            {
                int idx = i;
                var b = new Button { Text = Actions[i], Width = 124, Height = 28, Margin = new Padding(2, 2, 2, 4) };
                b.Click += delegate { Perform(idx); };
                flow.Controls.Add(b);
            }

            var lblOut = new Label { Text = "输出：", AutoSize = true, Location = new Point(500, 14) };
            txtOut.SetBounds(500, 36, 394, 450);
            txtOut.Multiline = true;
            txtOut.WordWrap = false;
            txtOut.ScrollBars = ScrollBars.Both;
            txtOut.Font = new Font("Consolas", 10F);
            txtOut.AcceptsTab = true;
            txtOut.AcceptsReturn = true;
            txtOut.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

            lblInfo.SetBounds(10, 496, 770, 24);
            lblInfo.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblInfo.ForeColor = Color.SeaGreen;
            lblInfo.Text = "点击中间按钮执行对应转换；解码失败时不会改动输出框。";

            var btnCopyOut = new Button { Text = "复制输出", Size = new Size(90, 26) };
            btnCopyOut.SetBounds(804, 495, 90, 26);
            btnCopyOut.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            btnCopyOut.Click += delegate { CopyText(txtOut.Text); };

            Controls.AddRange(new Control[] { lblIn, txtIn, flow, lblOut, txtOut, lblInfo, btnCopyOut });
        }

        void Perform(int idx)
        {
            string input = txtIn.Text;
            string result;
            int unknown = 0;
            lblInfo.Text = "";
            try
            {
                switch (idx)
                {
                    case 0:
                        result = Convert.ToBase64String(Codecs.Utf8(input));
                        break;
                    case 1:
                        byte[] b64;
                        try { b64 = Convert.FromBase64String(input); }
                        catch (FormatException)
                        {
                            throw new FormatException("Base64 解码失败：包含非法字符，或去掉空白后总长度不是 4 的倍数");
                        }
                        result = Codecs.FromUtf8Strict(b64);
                        break;
                    case 2:
                        result = Codecs.UrlEncode(input);
                        break;
                    case 3:
                        result = Codecs.FromUtf8Strict(Codecs.UrlDecodeBytes(input));
                        break;
                    case 4:
                        result = Codecs.UnicodeEscape(input);
                        break;
                    case 5:
                        result = Codecs.UnicodeRestore(input);
                        break;
                    case 6:
                        result = Codecs.HexEncode(input);
                        break;
                    case 7:
                        result = Codecs.FromUtf8Strict(Codecs.HexDecode(input));
                        break;
                    case 8:
                        result = Codecs.HtmlEncode(input);
                        break;
                    default:
                        result = Codecs.HtmlDecode(input, out unknown);
                        break;
                }
            }
            catch (FormatException ex)
            {
                // 解码失败：明确报错，输出框保持原样
                lblInfo.ForeColor = Color.Firebrick;
                lblInfo.Text = ex.Message;
                MessageBox.Show(ex.Message, "转换失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("转换失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            txtOut.Text = result;
            lblInfo.ForeColor = Color.SeaGreen;
            string info = string.Format("{0} 完成。输出 {1} 字节（UTF-8），{2} 字符",
                Actions[idx], Encoding.UTF8.GetByteCount(result), result.Length);
            if (idx == 9 && unknown > 0)
                info += string.Format("，未识别命名实体 {0} 个（原样保留）", unknown);
            lblInfo.Text = info;
        }

        void CopyText(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            try { Clipboard.SetText(s); }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
