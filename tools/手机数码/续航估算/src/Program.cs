using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.BatteryLife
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
        private static readonly string[] SceneNames = { "视频播放", "游戏", "社交/网页", "待机" };
        private static readonly double[] ScenePower = { 2.5, 5, 1.5, 0.05 };

        private readonly RadioButton rdoWh = new RadioButton();
        private readonly RadioButton rdoMah = new RadioButton();
        private readonly TextBox txtWh = new TextBox();
        private readonly TextBox txtMah = new TextBox();
        private readonly TextBox txtVolt = new TextBox();
        private readonly TextBox[] txtPower = new TextBox[4];
        private readonly TextBox txtCustom = new TextBox();
        private readonly ListView lst = new ListView();
        private readonly Label lblErr = new Label();
        private readonly Label lblWhInfo = new Label();

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "续航估算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(600, 520);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            rdoWh.Text = "电池能量 (Wh)";
            rdoWh.Location = new Point(20, 20);
            rdoWh.AutoSize = true;
            rdoWh.Checked = true;
            rdoWh.CheckedChanged += (s, e) => SwitchMode();
            Controls.Add(rdoWh);
            txtWh.Location = new Point(150, 17); txtWh.Size = new Size(90, 23); txtWh.Text = "19.25";
            Controls.Add(txtWh);

            rdoMah.Text = "由 mAh × V 换算";
            rdoMah.Location = new Point(280, 20);
            rdoMah.AutoSize = true;
            Controls.Add(rdoMah);
            txtMah.Location = new Point(415, 17); txtMah.Size = new Size(80, 23); txtMah.Text = "5000"; txtMah.Enabled = false;
            Controls.Add(txtMah);
            txtVolt.Location = new Point(505, 17); txtVolt.Size = new Size(60, 23); txtVolt.Text = "3.85"; txtVolt.Enabled = false;
            Controls.Add(txtVolt);

            lblWhInfo.ForeColor = Color.Gray;
            lblWhInfo.AutoSize = true;
            lblWhInfo.Location = new Point(150, 45);
            Controls.Add(lblWhInfo);

            Controls.Add(new Label { Text = "场景功耗 (W，可调)：", AutoSize = true, Location = new Point(20, 75) });
            for (int i = 0; i < 4; i++)
            {
                Controls.Add(new Label { Text = SceneNames[i], Location = new Point(20 + i * 140, 105), Size = new Size(80, 23) });
                txtPower[i] = new TextBox { Location = new Point(20 + i * 140, 130), Size = new Size(70, 23), Text = ScenePower[i].ToString(CultureInfo.InvariantCulture) };
                Controls.Add(txtPower[i]);
            }
            Controls.Add(new Label { Text = "自定义", Location = new Point(20, 165), Size = new Size(70, 23) });
            txtCustom.Location = new Point(95, 162); txtCustom.Size = new Size(70, 23); txtCustom.Text = "";
            Controls.Add(txtCustom);
            Controls.Add(new Label { ForeColor = Color.Gray, Text = "W，可不填", AutoSize = true, Location = new Point(170, 165) });

            var btn = new Button { Text = "估算", Location = new Point(95, 200), Size = new Size(110, 30) };
            btn.Click += (s, e) => Calc();
            Controls.Add(btn);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(220, 206);
            Controls.Add(lblErr);

            lst.View = View.Details;
            lst.FullRowSelect = true;
            lst.GridLines = true;
            lst.Location = new Point(20, 245);
            lst.Size = new Size(560, 220);
            lst.Columns.Add("场景", 140);
            lst.Columns.Add("功耗 (W)", 110);
            lst.Columns.Add("预计续航", 160);
            lst.Columns.Add("折合", 140);
            Controls.Add(lst);

            Controls.Add(new Label { ForeColor = Color.Gray, AutoSize = true, Text = "续航 = 电池能量 ÷ 场景功耗；实际受亮度、信号、电池健康度影响，结果仅供参考。", Location = new Point(20, 480) });
        }

        private void SwitchMode()
        {
            txtWh.Enabled = rdoWh.Checked;
            txtMah.Enabled = rdoMah.Checked;
            txtVolt.Enabled = rdoMah.Checked;
        }

        private void Calc()
        {
            lblErr.Text = "";
            double wh;
            if (rdoWh.Checked)
            {
                if (!Dbl(txtWh.Text, out wh) || wh <= 0) { lblErr.Text = "请输入有效电池能量 (Wh)"; return; }
            }
            else
            {
                double mah, volt;
                if (!Dbl(txtMah.Text, out mah) || mah <= 0) { lblErr.Text = "请输入有效电池容量 (mAh)"; return; }
                if (!Dbl(txtVolt.Text, out volt) || volt <= 0) { lblErr.Text = "请输入有效标称电压 (V)"; return; }
                wh = mah * volt / 1000.0;
            }
            lblWhInfo.Text = "电池能量：" + wh.ToString("F2", CultureInfo.InvariantCulture) + " Wh";

            lst.Items.Clear();
            for (int i = 0; i < 4; i++)
            {
                double p;
                if (!Dbl(txtPower[i].Text, out p) || p <= 0) { lblErr.Text = SceneNames[i] + " 功耗无效"; return; }
                AddRow(SceneNames[i], p, wh / p);
            }
            if (txtCustom.Text.Trim().Length > 0)
            {
                double p;
                if (!Dbl(txtCustom.Text, out p) || p <= 0) { lblErr.Text = "自定义功耗无效"; return; }
                AddRow("自定义", p, wh / p);
            }
        }

        private void AddRow(string name, double power, double hours)
        {
            var it = new ListViewItem(name);
            it.SubItems.Add(power.ToString("F2", CultureInfo.InvariantCulture));
            it.SubItems.Add(Hours(hours));
            it.SubItems.Add(hours >= 1 ? "约 " + (hours / 24.0).ToString("F2", CultureInfo.InvariantCulture) + " 天" : "约 " + Math.Round(hours * 60) + " 分钟");
            if (hours >= 24) it.ForeColor = Color.Green;
            lst.Items.Add(it);
        }

        private static string Hours(double h)
        {
            if (h < 1) return Math.Round(h * 60) + " 分钟";
            return h.ToString("F1", CultureInfo.InvariantCulture) + " 小时";
        }

        private static bool Dbl(string s, out double v)
        {
            return double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
