using System;
using System.Drawing;
using System.Windows.Forms;

namespace JsonFormatterTool
{
    public class MainForm : Form
    {
        const int ConfirmBytes = 5 * 1024 * 1024;

        readonly TextBox txtInput = new TextBox();
        readonly RadioButton rdoIndent2 = new RadioButton();
        readonly RadioButton rdoIndent4 = new RadioButton();
        readonly Label lblStatus = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "JSON 格式化器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(620, 440);
            Size = new Size(880, 640);

            var btnFormat = new Button { Text = "格式化", Size = new Size(80, 26), Location = new Point(10, 7) };
            var btnCompact = new Button { Text = "压缩", Size = new Size(70, 26), Location = new Point(96, 7) };
            var btnValidate = new Button { Text = "校验", Size = new Size(70, 26), Location = new Point(172, 7) };
            btnFormat.Click += delegate { Run(true, false); };
            btnCompact.Click += delegate { Run(true, true); };
            btnValidate.Click += delegate { Run(false, false); };

            var lblIndent = new Label { Text = "缩进：", AutoSize = true, Location = new Point(258, 13) };
            rdoIndent2.Text = "2 空格";
            rdoIndent2.AutoSize = true;
            rdoIndent2.Location = new Point(304, 11);
            rdoIndent2.Checked = true;
            rdoIndent4.Text = "4 空格";
            rdoIndent4.AutoSize = true;
            rdoIndent4.Location = new Point(378, 11);

            lblStatus.AutoSize = false;
            lblStatus.SetBounds(448, 9, 420, 24);
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.ForeColor = Color.DimGray;
            lblStatus.Text = "输入 JSON 后点击上方按钮；错误会定位到行/列";

            txtInput.Multiline = true;
            txtInput.Dock = DockStyle.Fill;
            txtInput.WordWrap = false;
            txtInput.ScrollBars = ScrollBars.Both;
            txtInput.Font = new Font("Consolas", 10F);
            txtInput.AcceptsReturn = true;
            txtInput.AcceptsTab = true;
            txtInput.Text = "{\n  \"name\": \"GeekHub\",\n  \"version\": 1,\n  \"tags\": [\"开发\", \"工具\"],\n  \"config\": { \"debug\": false, \"retry\": null }\n}";

            var top = new Panel { Dock = DockStyle.Top, Height = 40 };
            top.Controls.AddRange(new Control[] { btnFormat, btnCompact, btnValidate, lblIndent, rdoIndent2, rdoIndent4, lblStatus });

            Controls.Add(txtInput);
            Controls.Add(top);
        }

        void Run(bool produceOutput, bool compact)
        {
            string src = txtInput.Text;
            if (string.IsNullOrWhiteSpace(src))
            {
                SetStatus("请先输入 JSON 内容", true);
                return;
            }
            if (src.Length > ConfirmBytes)
            {
                string tip = string.Format("输入内容约 {0:F1} MB，解析与处理可能耗时数秒，是否继续？", src.Length / 1048576.0);
                if (MessageBox.Show(tip, "耗时提示", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button1) != DialogResult.Yes) return;
            }
            Cursor = Cursors.WaitCursor;
            try
            {
                JsonValue root = Json.Parse(src);
                if (produceOutput)
                {
                    int indent = compact ? 0 : (rdoIndent4.Checked ? 4 : 2);
                    txtInput.Text = Json.Stringify(root, indent);
                }
                SetStatus(produceOutput ? (compact ? "压缩成功" : "格式化成功") : "校验通过：JSON 有效", false);
            }
            catch (JsonParseException ex)
            {
                SetStatus(ex.Message, true);
            }
            catch (Exception ex)
            {
                SetStatus("解析失败：" + ex.Message, true);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        void SetStatus(string msg, bool isError)
        {
            lblStatus.Text = msg;
            lblStatus.ForeColor = isError ? Color.Firebrick : Color.SeaGreen;
        }
    }
}
