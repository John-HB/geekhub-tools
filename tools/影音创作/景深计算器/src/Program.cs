using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.DepthOfField
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("程序遇到未处理的异常：\r\n" + e.Exception.Message, "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序遇到严重异常：\r\n" + (ex != null ? ex.Message : "未知错误"), "GeekHub 工具错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private static readonly string[] CropNames = { "全画幅（CoC 0.03mm）", "APS-C（CoC 0.02mm）", "M4/3（CoC 0.015mm）" };
        private static readonly double[] CoCs = { 0.03, 0.02, 0.015 };

        private readonly TextBox txtFocal = new TextBox();
        private readonly TextBox txtAperture = new TextBox();
        private readonly TextBox txtDistance = new TextBox();
        private readonly ComboBox cmbCrop = new ComboBox();
        private readonly Label lblResult = new Label();
        private readonly Label lblErr = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "景深计算器";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(560, 430);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Controls.Add(new Label { Text = "焦距 (mm)", Location = new Point(20, 25), Size = new Size(100, 23) });
            txtFocal.Location = new Point(130, 22); txtFocal.Size = new Size(120, 23); txtFocal.Text = "50";
            Controls.Add(txtFocal);

            Controls.Add(new Label { Text = "光圈 f 值", Location = new Point(20, 60), Size = new Size(100, 23) });
            txtAperture.Location = new Point(130, 57); txtAperture.Size = new Size(120, 23); txtAperture.Text = "2.8";
            Controls.Add(txtAperture);

            Controls.Add(new Label { Text = "对焦距离 (m)", Location = new Point(20, 95), Size = new Size(100, 23) });
            txtDistance.Location = new Point(130, 92); txtDistance.Size = new Size(120, 23); txtDistance.Text = "3";
            Controls.Add(txtDistance);

            Controls.Add(new Label { Text = "画幅", Location = new Point(20, 130), Size = new Size(100, 23) });
            cmbCrop.Location = new Point(130, 127); cmbCrop.Size = new Size(230, 23);
            cmbCrop.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCrop.Items.AddRange(CropNames);
            cmbCrop.SelectedIndex = 0;
            Controls.Add(cmbCrop);

            var btn = new Button { Text = "计算", Location = new Point(130, 168), Size = new Size(120, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(265, 173);
            Controls.Add(lblErr);

            lblResult.Location = new Point(20, 218);
            lblResult.Size = new Size(520, 160);
            lblResult.BackColor = Color.WhiteSmoke;
            lblResult.Text = "";
            Controls.Add(lblResult);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "公式：超焦距 H = f²/(N×c) + f；对焦距离达到超焦距时远界限为无穷远。", Location = new Point(20, 398) });

            var btnHelp = new Button { Text = "使用帮助", Location = new Point(400, 168), Size = new Size(110, 30) };
            btnHelp.Click += (s, e) => ShowHelp();
            Controls.Add(btnHelp);
        }

        private void Calc()
        {
            lblErr.Text = "";
            double f, n, s;
            if (!Dbl(txtFocal.Text, out f) || f <= 0) { lblErr.Text = "请输入有效焦距（毫米）"; return; }
            if (!Dbl(txtAperture.Text, out n) || n <= 0) { lblErr.Text = "请输入有效光圈 f 值"; return; }
            if (!Dbl(txtDistance.Text, out s) || s <= 0) { lblErr.Text = "请输入有效对焦距离（米）"; return; }
            double coc = CoCs[cmbCrop.SelectedIndex];
            double smm = s * 1000;
            double H = f * f / (n * coc) + f;
            double near = smm * (H - f) / (H + smm - 2 * f);
            double far = (H - smm) <= 1e-9 ? double.PositiveInfinity : smm * (H - f) / (H - smm);
            string farTxt = double.IsPositiveInfinity(far) ? "无穷远 ∞" : (far / 1000).ToString("F2", CultureInfo.InvariantCulture) + " m";
            string dofTxt = double.IsPositiveInfinity(far) ? "无穷远（至 ∞）" : ((far - near) / 1000).ToString("F2", CultureInfo.InvariantCulture) + " m";
            lblResult.Text = "超焦距：" + (H / 1000).ToString("F2", CultureInfo.InvariantCulture) + " m\r\n"
                + "近界限：" + (near / 1000).ToString("F2", CultureInfo.InvariantCulture) + " m\r\n"
                + "远界限：" + farTxt + "\r\n"
                + "总景深：" + dofTxt + "\r\n"
                + "（当前画幅弥散圆 CoC = " + coc.ToString("0.0##", CultureInfo.InvariantCulture) + " mm）";
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "【景深计算器 使用说明】\r\n\r\n"
                + "一、输入参数\r\n"
                + "· 焦距：镜头实际物理焦距（毫米），APS-C / M4/3 相机请勿换算为等效焦距；\r\n"
                + "· 光圈：镜头当前 f 值，数字越小光圈越大、景深越浅；\r\n"
                + "· 对焦距离：相机到合焦平面的距离（米）；\r\n"
                + "· 画幅：全画幅弥散圆 0.03mm，APS-C 0.02mm，M4/3 0.015mm。\r\n\r\n"
                + "二、结果含义\r\n"
                + "· 超焦距 H = f²/(N×c)+f：对焦到超焦距时，从超焦距一半到无穷远都近似清晰，风光摄影常用；\r\n"
                + "· 近界限 / 远界限：清晰范围的前后边界；对焦距离达到超焦距时远界限为无穷远；\r\n"
                + "· 总景深 = 远界限 − 近界限。\r\n\r\n"
                + "三、实用建议\r\n"
                + "· 想要浅景深虚化：长焦距 + 大光圈 + 靠近被摄体；\r\n"
                + "· 想要大景深（风光）：广角 + 小光圈 + 对焦超焦距；\r\n"
                + "· 光圈过小（f/16 以上）会因衍射降低整体画质，f/8-f/11 通常是画质与景深的平衡点。\r\n\r\n"
                + "四、局限性\r\n"
                + "结果为几何光学近似，未考虑镜头像差、衍射与最终观看放大倍率，清晰边界处实际为渐变过渡。\r\n"
                + "\r\n"
                + "五、常见问答\r\n"
                + "· 为什么同样参数下全画幅和 M4/3 景深不同？——弥散圆随画幅变化，小画幅对清晰度要求更宽松，同等等效视角下小画幅景深反而更深；\r\n"
                + "· 微距拍摄适用吗？——微距放大倍率高、物距极近，几何公式误差明显，建议使用微距专用资料或实拍验证；\r\n"
                + "· 远界限为何显示无穷远？——对焦距离达到或超过超焦距时，远界限没有有限解，即从近界限直到无穷远都近似清晰；\r\n"
                + "· 拍人像参数怎么选？——如 85mm、f/1.8、对焦 3 米时景深仅十几厘米，可代入本工具感受各参数影响，对焦位置建议选眼睛。\r\n"
                + "六、实拍建议\r\n"
                + "· 手动镜头的距离刻度往往不准，请以取景器或实时取景确认实际合焦距离；\r\n"
                + "· 超焦距拍摄时对焦到计算出的超焦距即可，从其一半处到无穷远都清晰，不必刻意对到无穷远；\r\n"
                + "· 需要前后都清晰的风光片也可用焦点堆栈后期合成，通常比极限小光圈的画质更好。",
                "使用帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
