using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace FocalEquivalent
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError("操作出现异常", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError("程序出现异常", e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        private static void ShowError(string title, Exception ex)
        {
            MessageBox.Show(title + "：\r\n" + (ex == null ? "未知错误" : ex.Message), "焦距等效换算",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class Sensor
    {
        public string Name;
        public double Width;
        public double Height;
        public override string ToString() { return Name; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly NumericUpDown focal = new NumericUpDown();
        private readonly NumericUpDown equivalent = new NumericUpDown();
        private readonly ComboBox sensors = new ComboBox();
        private readonly Label horizontal = new Label();
        private readonly Label vertical = new Label();
        private readonly Label crop = new Label();
        private readonly Label error = new Label();
        private readonly TextBox detail = new TextBox();

        private static readonly Sensor[] SensorTable = {
            new Sensor { Name = "全画幅（36 × 24 mm）", Width = 36, Height = 24 },
            new Sensor { Name = "APS-C 尼康/索尼（23.6 × 15.6 mm）", Width = 23.6, Height = 15.6 },
            new Sensor { Name = "M43（17.3 × 13 mm）", Width = 17.3, Height = 13 },
            new Sensor { Name = "中画幅（44 × 33 mm）", Width = 44, Height = 33 }
        };

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont;
            Text = "焦距等效换算";
            ClientSize = new Size(720, 455);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(248, 250, 252);

            var title = new Label { Text = "焦距等效换算", AutoSize = true, Location = new Point(26, 20), Font = new Font(uiFont.FontFamily, 17F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 95) };
            var intro = new Label { Text = "按传感器宽度折算全画幅等效焦距，并计算水平与垂直视场角。", AutoSize = true, Location = new Point(28, 58), ForeColor = Color.FromArgb(80, 90, 105) };

            AddLabel("镜头焦距（mm）", 28, 103, focal, 170, 98);
            focal.DecimalPlaces = 1; focal.Minimum = 1; focal.Maximum = 3000; focal.Value = 50; focal.Increment = 1;
            AddLabel("画幅规格", 28, 148, sensors, 170, 143);
            sensors.DropDownStyle = ComboBoxStyle.DropDownList;
            sensors.Items.AddRange(SensorTable); sensors.SelectedIndex = 0;

            var calc = Button("正向计算", 340, 96, 130, 34);
            var reverse = Button("反向换算", 490, 96, 130, 34);
            calc.Click += (s, e) => CalculateForward();
            reverse.Click += (s, e) => CalculateReverse();
            AddLabel("全画幅等效焦距（mm）", 28, 208, equivalent, 170, 203);
            equivalent.DecimalPlaces = 1; equivalent.Minimum = 1; equivalent.Maximum = 10000; equivalent.Value = 50; equivalent.Increment = 1;
            var reverseCalc = Button("由等效焦距反推", 340, 202, 280, 34);
            reverseCalc.Click += (s, e) => CalculateReverse();

            var group = new GroupBox { Text = "计算结果", Location = new Point(28, 262), Size = new Size(664, 125), Font = uiFont };
            group.Controls.Add(crop); crop.Location = new Point(18, 30); crop.AutoSize = true; crop.Font = new Font(uiFont.FontFamily, 10F, FontStyle.Bold);
            group.Controls.Add(horizontal); horizontal.Location = new Point(18, 60); horizontal.AutoSize = true;
            group.Controls.Add(vertical); vertical.Location = new Point(18, 90); vertical.AutoSize = true;
            Controls.Add(group);

            detail.Multiline = true; detail.ReadOnly = true; detail.ScrollBars = ScrollBars.Vertical;
            detail.Location = new Point(28, 400); detail.Size = new Size(510, 38);
            Controls.Add(detail);
            var copy = Button("复制结果", 558, 399, 134, 36); copy.Click += CopyResult;
            error.ForeColor = Color.Red; error.AutoSize = true; error.Location = new Point(30, 441); Controls.Add(error);
            Controls.Add(title); Controls.Add(intro);
            CalculateForward();
        }

        private Label AddLabel(string text, int x, int y, Control input, int ix, int iy)
        {
            var label = new Label { Text = text, AutoSize = true, Location = new Point(x, y + 5) };
            input.Location = new Point(ix, iy); Controls.Add(label); Controls.Add(input); return label;
        }

        private Button Button(string text, int x, int y, int w, int h)
        {
            var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.System, Font = uiFont };
            Controls.Add(b); return b;
        }

        private Sensor SelectedSensor()
        {
            var item = sensors.SelectedItem as Sensor;
            return item ?? SensorTable[0];
        }

        private bool ReadFocal()
        {
            if (focal.Value <= 0) { error.Text = "请输入大于 0 的镜头焦距。"; return false; }
            error.Text = ""; return true;
        }

        private void CalculateForward()
        {
            if (!ReadFocal()) return;
            try
            {
                var s = SelectedSensor();
                double f = (double)focal.Value;
                double eq = f * 36.0 / s.Width;
                double h = 2.0 * Math.Atan(s.Width / (2.0 * f)) * 180.0 / Math.PI;
                double v = 2.0 * Math.Atan(s.Height / (2.0 * f)) * 180.0 / Math.PI;
                crop.Text = string.Format(CultureInfo.InvariantCulture, "等效焦距：{0:0.0} mm　｜　等效系数：{1:0.00}×", eq, 36.0 / s.Width);
                horizontal.Text = string.Format(CultureInfo.InvariantCulture, "水平视场角：{0:0.0}°", h);
                vertical.Text = string.Format(CultureInfo.InvariantCulture, "垂直视场角：{0:0.0}°", v);
                detail.Text = string.Format(CultureInfo.InvariantCulture, "{0} mm 镜头用于 {1}，约等于全画幅 {2:0.0} mm；视场角按直线投影模型估算。", f, s.Name, eq);
                equivalent.Value = (decimal)eq <= equivalent.Maximum ? (decimal)eq : equivalent.Maximum;
            }
            catch (Exception ex) { error.Text = "计算失败：" + ex.Message; }
        }

        private void CalculateReverse()
        {
            if (equivalent.Value <= 0) { error.Text = "请输入大于 0 的全画幅等效焦距。"; return; }
            error.Text = "";
            try
            {
                var s = SelectedSensor();
                double original = (double)equivalent.Value * s.Width / 36.0;
                focal.Value = (decimal)original >= focal.Minimum && (decimal)original <= focal.Maximum ? (decimal)original : focal.Maximum;
                CalculateForward();
                detail.Text = string.Format(CultureInfo.InvariantCulture, "全画幅 {0:0.0} mm 在 {1} 上对应约 {2:0.0} mm 镜头。", equivalent.Value, s.Name, original);
            }
            catch (Exception ex) { error.Text = "反向计算失败：" + ex.Message; }
        }

        private void CopyResult(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(error.Text)) return;
            Clipboard.SetText(crop.Text + "\r\n" + horizontal.Text + "\r\n" + vertical.Text + "\r\n" + detail.Text);
        }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        uiFont.Dispose();
        base.OnFormClosed(e);
    }
    }
}
