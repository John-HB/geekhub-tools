using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GeekHub.ExposureTriangle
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
        // 标准整档表（内嵌常量）
        private static readonly string[] ApT = { "1.4", "2", "2.8", "4", "5.6", "8", "11", "16", "22" };
        private static readonly double[] ApV = { 1.4, 2, 2.8, 4, 5.6, 8, 11, 16, 22 };
        private static readonly string[] ShT = { "1/8000", "1/4000", "1/2000", "1/1000", "1/500", "1/250", "1/125", "1/60", "1/30", "1/15", "1/8", "1/4", "1/2", "1", "2", "4", "8", "15", "30" };
        private static readonly double[] ShV = { 1 / 8000.0, 1 / 4000.0, 1 / 2000.0, 1 / 1000.0, 1 / 500.0, 1 / 250.0, 1 / 125.0, 1 / 60.0, 1 / 30.0, 1 / 15.0, 1 / 8.0, 1 / 4.0, 1 / 2.0, 1, 2, 4, 8, 15, 30 };
        private static readonly string[] IsoT = { "100", "200", "400", "800", "1600", "3200", "6400", "12800", "25600" };
        private static readonly double[] IsoV = { 100, 200, 400, 800, 1600, 3200, 6400, 12800, 25600 };
        private static readonly string[] Names = { "光圈", "快门", "ISO" };

        private readonly ComboBox[] cbs = new ComboBox[3];
        private readonly ListBox lst = new ListBox();
        private readonly Label lblEv = new Label();
        private readonly Label lblErr = new Label();
        private readonly double[] cur = { 2.8, 1 / 125.0, 100 }; // 当前已确认的三个参数值
        private bool loading = true;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "曝光三角计算";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(660, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            string[] tips = { "标准档 f/1.4 - f/22，可键入其他数字", "秒数，支持 1/x 分数（1/8000 - 30s）", "ISO 100 - 25600" };
            for (int i = 0; i < 3; i++)
            {
                Controls.Add(new Label { Text = Names[i], Location = new Point(20, 24 + i * 34), Size = new Size(56, 23) });
                var cb = new ComboBox { Location = new Point(80, 20 + i * 34), Size = new Size(140, 23) };
                Controls.Add(new Label { Text = tips[i], ForeColor = Color.Gray, Location = new Point(232, 24 + i * 34), Size = new Size(410, 23) });
                int idx = i;
                cb.SelectedIndexChanged += (s, e) => { if (!loading) OnParamChanged(idx); };
                cbs[i] = cb;
                Controls.Add(cb);
            }
            cbs[0].Items.AddRange(ApT);
            cbs[1].Items.AddRange(ShT);
            cbs[2].Items.AddRange(IsoT);

            var btnCalc = new Button { Text = "按当前输入计算 EV", Location = new Point(80, 128), Size = new Size(150, 28) };
            btnCalc.Click += (s, e) => CalcOnly();
            Controls.Add(btnCalc);

            lblErr.ForeColor = Color.Firebrick;
            lblErr.AutoSize = true;
            lblErr.Location = new Point(245, 133);
            Controls.Add(lblErr);

            lblEv.Location = new Point(20, 168);
            lblEv.Size = new Size(624, 44);
            lblEv.BackColor = Color.WhiteSmoke;
            Controls.Add(lblEv);

            var gb = new GroupBox { Text = "互易律等效建议（改变一项后，另两项保持曝光不变的等价档位）", Location = new Point(12, 222), Size = new Size(636, 300) };
            lst.Location = new Point(12, 24);
            lst.Size = new Size(608, 264);
            gb.Controls.Add(lst);
            Controls.Add(gb);

            loading = true;
            cbs[0].SelectedIndex = 2;  // f/2.8
            cbs[1].SelectedIndex = 6;  // 1/125
            cbs[2].SelectedIndex = 0;  // ISO 100
            loading = false;
            UpdateEvFromCur();
        }

        private void CalcOnly()
        {
            double f, t, iso;
            if (!TryParseAll(out f, out t, out iso))
            {
                lblErr.Text = "输入格式有误：光圈/ISO 为数字，快门支持 1/x 分数或秒数";
                return;
            }
            lblErr.Text = "";
            cur[0] = f; cur[1] = t; cur[2] = iso;
            UpdateEvFromCur();
        }

        private void OnParamChanged(int idx)
        {
            double f, t, iso;
            if (!TryParseAll(out f, out t, out iso))
            {
                lblErr.Text = "输入格式有误：光圈/ISO 为数字，快门支持 1/x 分数或秒数";
                return;
            }
            lblErr.Text = "";
            double[] newV = { f, t, iso };
            // 该参数带来的曝光变化（档位，正=画面更亮）
            double D;
            if (idx == 0) D = -2 * Math.Log(newV[0] / cur[0], 2);
            else if (idx == 1) D = Math.Log(newV[1] / cur[1], 2);
            else D = Math.Log(newV[2] / cur[2], 2);

            lst.Items.Clear();
            int dr = (int)Math.Round(D);
            if (Math.Abs(D) < 1e-9)
            {
                lst.Items.Add("该参数档位未变化，曝光不变。");
            }
            else
            {
                int[] ot = new int[2];
                int c = 0;
                for (int i = 0; i < 3; i++) if (i != idx) ot[c++] = i;
                int[] ni = { Nearest(0, f), Nearest(1, t), Nearest(2, iso) };
                int found = 0;
                for (int k = -8; k <= 8; k++)
                {
                    int o1 = k, o2 = -dr - k; // 另两项档位偏移之和需抵消 D
                    int i1 = ni[ot[0]] + o1, i2 = ni[ot[1]] + o2;
                    if (i1 < 0 || i1 >= Len(ot[0]) || i2 < 0 || i2 >= Len(ot[1])) continue;
                    lst.Items.Add("等效方案：" + Names[ot[0]] + " " + TableText(ot[0], i1) + "（" + ShiftWord(ot[0], o1) + "） + " + Names[ot[1]] + " " + TableText(ot[1], i2) + "（" + ShiftWord(ot[1], o2) + "）");
                    found++;
                }
                if (found == 0) lst.Items.Add("标准档位范围内没有可行的等效组合（已到边界），请手动权衡。");
                if (Math.Abs(D - dr) > 1e-9) lst.Items.Add("注：当前为非标准档位输入，以上按最近整档近似。");
            }
            cur[0] = f; cur[1] = t; cur[2] = iso;
            UpdateEvFromCur();
        }

        private void UpdateEvFromCur()
        {
            double ev = 2 * Math.Log(cur[0], 2) - Math.Log(cur[1], 2);
            double ev100 = ev - Math.Log(cur[2] / 100.0, 2);
            lblEv.Text = "曝光值 EV = " + ev.ToString("F1", CultureInfo.InvariantCulture)
                + "        EV100（折算 ISO100）= " + ev100.ToString("F1", CultureInfo.InvariantCulture);
        }

        private bool TryParseAll(out double f, out double t, out double iso)
        {
            f = t = iso = 0;
            if (!double.TryParse(cbs[0].Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out f) || f <= 0) return false;
            if (!TryParseShutter(cbs[1].Text, out t)) return false;
            if (!double.TryParse(cbs[2].Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out iso) || iso <= 0) return false;
            return true;
        }

        private static bool TryParseShutter(string s, out double t)
        {
            t = 0;
            s = s.Trim();
            int p = s.IndexOf('/');
            if (p >= 0)
            {
                double a, b;
                if (!double.TryParse(s.Substring(0, p).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out a)) return false;
                if (!double.TryParse(s.Substring(p + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out b) || b == 0) return false;
                t = a / b;
                return t > 0;
            }
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out t)) return false;
            return t > 0;
        }

        private static int Nearest(int which, double v)
        {
            double[] tbl = which == 0 ? ApV : which == 1 ? ShV : IsoV;
            int best = 0;
            double bd = double.MaxValue;
            for (int i = 0; i < tbl.Length; i++)
            {
                double d = Math.Abs(Math.Log(v / tbl[i]) / Math.Log(2));
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private static int Len(int which) { return which == 0 ? ApT.Length : which == 1 ? ShT.Length : IsoT.Length; }

        private static string TableText(int which, int i)
        {
            return which == 0 ? "f/" + ApT[i] : which == 1 ? ShT[i] + "s" : "ISO " + IsoT[i];
        }

        private static string ShiftWord(int which, int o)
        {
            if (o == 0) return "不变";
            string dir = o > 0
                ? (which == 0 ? "缩小" : which == 1 ? "放慢" : "提高")
                : (which == 0 ? "开大" : which == 1 ? "加快" : "降低");
            return dir + Math.Abs(o) + "档";
        }
    }
}
