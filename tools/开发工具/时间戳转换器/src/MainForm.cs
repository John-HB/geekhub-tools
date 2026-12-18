using System;
using System.Drawing;
using System.Windows.Forms;

namespace TimestampTool
{
    public class MainForm : Form
    {
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        readonly TextBox txtStamp = new TextBox();
        readonly RadioButton rdoAuto = new RadioButton();
        readonly RadioButton rdoForceSec = new RadioButton();
        readonly RadioButton rdoForceMs = new RadioButton();
        readonly Label lblLocal = new Label();
        readonly Label lblUtc = new Label();
        readonly Label lblStampErr = new Label();
        readonly DateTimePicker dtp = new DateTimePicker();
        readonly RadioButton rdoLocal = new RadioButton();
        readonly RadioButton rdoUtc = new RadioButton();
        readonly TextBox txtSec = new TextBox();
        readonly TextBox txtMs = new TextBox();
        readonly Label lblDateErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "时间戳转换器";
            Font = new Font("Microsoft YaHei UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(700, 430);
            Size = new Size(760, 460);

            // 上半区：时间戳 → 日期
            var gb1 = new GroupBox { Text = "时间戳 → 日期", Dock = DockStyle.Top, Height = 170 };

            var lblS = new Label { Text = "时间戳：", AutoSize = true, Location = new Point(14, 30) };
            txtStamp.SetBounds(78, 26, 220, 23);
            txtStamp.Font = new Font("Consolas", 10F);

            rdoAuto.Text = "自动识别"; rdoAuto.AutoSize = true; rdoAuto.Location = new Point(320, 28); rdoAuto.Checked = true;
            rdoForceSec.Text = "强制按秒"; rdoForceSec.AutoSize = true; rdoForceSec.Location = new Point(400, 28);
            rdoForceMs.Text = "强制按毫秒"; rdoForceMs.AutoSize = true; rdoForceMs.Location = new Point(484, 28);
            var lblHint = new Label
            {
                Text = "自动识别：≤10 位按秒，>10 位按毫秒",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Location = new Point(320, 52)
            };

            var lblL = new Label { Text = "本地时间：", AutoSize = true, Location = new Point(14, 82) };
            InitValueLabel(lblLocal, 78, 78);
            var lblU = new Label { Text = "UTC 时间：", AutoSize = true, Location = new Point(14, 112) };
            InitValueLabel(lblUtc, 78, 108);

            var btnCopyL = new Button { Text = "复制", Size = new Size(56, 25), Location = new Point(600, 78) };
            var btnCopyU = new Button { Text = "复制", Size = new Size(56, 25), Location = new Point(600, 108) };

            lblStampErr.AutoSize = true;
            lblStampErr.Location = new Point(14, 142);
            lblStampErr.ForeColor = Color.Firebrick;

            gb1.Controls.AddRange(new Control[]
            {
                lblS, txtStamp, rdoAuto, rdoForceSec, rdoForceMs, lblHint,
                lblL, lblLocal, lblU, lblUtc, btnCopyL, btnCopyU, lblStampErr
            });

            // 下半区：日期 → 时间戳
            var gb2 = new GroupBox { Text = "日期 → 时间戳", Dock = DockStyle.Top, Height = 158 };

            var lblD = new Label { Text = "日期时间：", AutoSize = true, Location = new Point(14, 30) };
            dtp.SetBounds(84, 26, 180, 23);
            dtp.Format = DateTimePickerFormat.Custom;
            dtp.CustomFormat = "yyyy-MM-dd HH:mm:ss";
            dtp.ShowUpDown = true;

            rdoLocal.Text = "按本地时间"; rdoLocal.AutoSize = true; rdoLocal.Location = new Point(290, 28); rdoLocal.Checked = true;
            rdoUtc.Text = "按 UTC"; rdoUtc.AutoSize = true; rdoUtc.Location = new Point(386, 28);
            var btnNow = new Button { Text = "当前时刻", Size = new Size(84, 25), Location = new Point(458, 25) };

            var lblSec = new Label { Text = "时间戳（秒）：", AutoSize = true, Location = new Point(14, 66) };
            InitResultBox(txtSec, 110, 62);
            var btnCopySec = new Button { Text = "复制", Size = new Size(56, 25), Location = new Point(350, 61) };

            var lblMs = new Label { Text = "时间戳（毫秒）：", AutoSize = true, Location = new Point(14, 98) };
            InitResultBox(txtMs, 110, 94);
            var btnCopyMs = new Button { Text = "复制", Size = new Size(56, 25), Location = new Point(350, 93) };

            lblDateErr.AutoSize = true;
            lblDateErr.Location = new Point(14, 130);
            lblDateErr.ForeColor = Color.Firebrick;

            gb2.Controls.AddRange(new Control[]
            {
                lblD, dtp, rdoLocal, rdoUtc, btnNow,
                lblSec, txtSec, btnCopySec, lblMs, txtMs, btnCopyMs, lblDateErr
            });

            var lblFoot = new Label
            {
                Dock = DockStyle.Top,
                Height = 40,
                Text = "  提示：转换实时进行，无需点击按钮；时间戳支持负数（1970 年之前）。",
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var filler = new Panel { Dock = DockStyle.Fill };
            filler.Controls.Add(lblFoot);

            // Dock 顺序：后添加的靠外，保证 gb1 在最上方
            Controls.Add(filler);
            Controls.Add(gb2);
            Controls.Add(gb1);

            txtStamp.TextChanged += delegate { ConvertStamp(); };
            rdoAuto.CheckedChanged += delegate { ConvertStamp(); };
            rdoForceSec.CheckedChanged += delegate { ConvertStamp(); };
            rdoForceMs.CheckedChanged += delegate { ConvertStamp(); };
            dtp.ValueChanged += delegate { ConvertDate(); };
            rdoLocal.CheckedChanged += delegate { ConvertDate(); };
            rdoUtc.CheckedChanged += delegate { ConvertDate(); };

            btnCopyL.Click += delegate { CopyText(lblLocal.Text); };
            btnCopyU.Click += delegate { CopyText(lblUtc.Text); };
            btnCopySec.Click += delegate { CopyText(txtSec.Text); };
            btnCopyMs.Click += delegate { CopyText(txtMs.Text); };
            btnNow.Click += delegate { FillNow(); };

            Load += delegate { FillNow(); };
        }

        void InitValueLabel(Label lbl, int x, int y)
        {
            lbl.SetBounds(x, y, 500, 25);
            lbl.Font = new Font("Consolas", 10F);
            lbl.BorderStyle = BorderStyle.FixedSingle;
            lbl.BackColor = Color.White;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            lbl.Text = "—";
        }

        void InitResultBox(TextBox txt, int x, int y)
        {
            txt.SetBounds(x, y, 230, 23);
            txt.Font = new Font("Consolas", 10F);
            txt.ReadOnly = true;
            txt.BackColor = Color.White;
        }

        void FillNow()
        {
            DateTime now = DateTime.Now;
            txtStamp.Text = ((long)(now.ToUniversalTime() - Epoch).TotalSeconds).ToString();
            dtp.Value = now;
        }

        void ConvertStamp()
        {
            lblStampErr.Text = "";
            string t = txtStamp.Text.Trim();
            if (t.Length == 0)
            {
                lblLocal.Text = "—";
                lblUtc.Text = "—";
                return;
            }
            long v;
            if (!long.TryParse(t, out v))
            {
                lblLocal.Text = "—";
                lblUtc.Text = "—";
                lblStampErr.Text = "请输入有效的整数时间戳（可含负号）";
                return;
            }
            bool asMs;
            if (rdoForceMs.Checked) asMs = true;
            else if (rdoForceSec.Checked) asMs = false;
            else asMs = t.TrimStart('-').Length > 10;
            try
            {
                DateTime utc = asMs ? Epoch.AddMilliseconds(v) : Epoch.AddSeconds(v);
                lblLocal.Text = utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
                lblUtc.Text = utc.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch (ArgumentOutOfRangeException)
            {
                lblLocal.Text = "—";
                lblUtc.Text = "—";
                lblStampErr.Text = "时间戳超出可表示范围（超出公元 1 ~ 9999 年）";
            }
        }

        void ConvertDate()
        {
            lblDateErr.Text = "";
            try
            {
                DateTime dt = dtp.Value;
                // Unspecified 类型按本地时区偏移处理；指定 Utc 后偏移为 0
                DateTimeOffset dto = rdoUtc.Checked
                    ? new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc))
                    : new DateTimeOffset(dt);
                txtSec.Text = dto.ToUnixTimeSeconds().ToString();
                txtMs.Text = dto.ToUnixTimeMilliseconds().ToString();
            }
            catch (ArgumentOutOfRangeException)
            {
                txtSec.Text = "—";
                txtMs.Text = "—";
                lblDateErr.Text = "所选日期超出可转换范围";
            }
        }

        void CopyText(string s)
        {
            if (string.IsNullOrEmpty(s) || s == "—") return;
            try { Clipboard.SetText(s); }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
