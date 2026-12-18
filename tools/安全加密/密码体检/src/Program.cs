using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace PasswordHealthCheck
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }

        public static void ShowError(Exception ex)
        {
            MessageBox.Show("发生未处理的异常：" + Environment.NewLine + (ex == null ? "未知错误" : ex.Message),
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public class MainForm : Form
    {
        private TextBox txtPwd;
        private ProgressBar bar;
        private Label lblScore, lblRating, lblDetail, lblWarn;
        private TextBox txtAdvice;

        // 常见弱口令表（~100 条，比对时统一转小写）
        private static readonly string[] WeakPasswords = new string[]
        {
            "password", "password1", "password123", "passw0rd", "p@ssw0rd", "passwd", "pass123",
            "123456", "1234567", "12345678", "123456789", "1234567890", "123123", "123321", "112233",
            "111111", "000000", "666666", "888888", "121212", "100200", "654321", "987654321",
            "abc123", "abc123456", "abcdef", "abcdefg", "a123456", "a123456789", "123abc", "123qwe",
            "qwe123", "qaz123", "1qaz2wsx", "1q2w3e4r", "1q2w3e", "12qwas", "1234qwer", "qwert123",
            "qwerty", "qwertyuiop", "qwerty123", "asdfgh", "asdf1234", "zxcvbnm", "zxcvbn", "qazwsx",
            "admin", "admin123", "admin888", "admin666", "administrator", "root", "root123", "toor",
            "test", "test123", "guest", "guest123", "user", "user123", "master", "system",
            "login", "letmein", "welcome", "welcome1", "monkey", "dragon", "shadow", "michael",
            "jennifer", "jordan", "harley", "ranger", "hunter", "buster", "soccer", "hockey",
            "killer", "george", "charlie", "andrew", "thomas", "robert", "access", "secret",
            "love", "loveyou", "iloveyou", "iloveu", "woaini", "woaini1314", "woaini520", "520520",
            "1314520", "147258369", "159357", "753951", "sunshine", "princess", "summer", "winter",
            "football", "baseball", "superman", "batman", "trustno1", "money", "google", "facebook",
            "apple", "android", "samsung", "huawei", "xiaomi", "qq123456", "taobao", "baidu"
        };

        private static readonly HashSet<string> WeakSet = new HashSet<string>(WeakPasswords);

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "密码体检";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(620, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            var lblInput = new Label();
            lblInput.Text = "输入要体检的密码：";
            lblInput.SetBounds(16, 24, 130, 24);
            lblInput.Parent = this;

            txtPwd = new TextBox();
            txtPwd.PasswordChar = '●';
            txtPwd.Font = new Font("Microsoft YaHei UI", 12F);
            txtPwd.SetBounds(150, 20, 300, 32);
            txtPwd.Parent = this;
            txtPwd.TextChanged += OnPwdChanged;

            var btnShow = new Button();
            btnShow.Text = "显示/隐藏";
            btnShow.SetBounds(466, 20, 84, 30);
            btnShow.Parent = this;
            bool shown = false;
            btnShow.Click += (s, e) =>
            {
                shown = !shown;
                txtPwd.PasswordChar = shown ? '\0' : '●';
            };

            lblErrNull = new Label();
            lblErrNull.ForeColor = Color.Red;
            lblErrNull.SetBounds(16, 58, 300, 22);
            lblErrNull.Parent = this;

            lblRating = new Label();
            lblRating.SetBounds(16, 88, 580, 44);
            lblRating.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold);
            lblRating.Text = "评级：—";
            lblRating.Parent = this;

            bar = new ProgressBar();
            bar.Minimum = 0;
            bar.Maximum = 100;
            bar.SetBounds(16, 140, 470, 20);
            bar.Parent = this;

            lblScore = new Label();
            lblScore.SetBounds(494, 140, 110, 22);
            lblScore.Text = "0 / 100";
            lblScore.Parent = this;

            lblDetail = new Label();
            lblDetail.SetBounds(16, 168, 580, 24);
            lblDetail.ForeColor = Color.DimGray;
            lblDetail.Text = "";
            lblDetail.Parent = this;

            var lblAdvice = new Label();
            lblAdvice.Text = "改进建议：";
            lblAdvice.SetBounds(16, 200, 120, 24);
            lblAdvice.Parent = this;

            txtAdvice = new TextBox();
            txtAdvice.Multiline = true;
            txtAdvice.ReadOnly = true;
            txtAdvice.ScrollBars = ScrollBars.Vertical;
            txtAdvice.SetBounds(16, 226, 580, 250);
            txtAdvice.Parent = this;

            lblWarn = new Label();
            lblWarn.SetBounds(16, 486, 580, 60);
            lblWarn.ForeColor = Color.FromArgb(0, 100, 0);
            lblWarn.Text = "本工具完全离线运行：不联网、不写入任何文件、不存储密码；输入仅在本次运行内存中参与评分，关闭即消失。";
            lblWarn.Parent = this;
        }

        private Label lblErrNull;

        private void OnPwdChanged(object sender, EventArgs e)
        {
            Evaluate(txtPwd.Text);
        }

        private static bool HasLower(string s) { foreach (char c in s) if (c >= 'a' && c <= 'z') return true; return false; }
        private static bool HasUpper(string s) { foreach (char c in s) if (c >= 'A' && c <= 'Z') return true; return false; }
        private static bool HasDigit(string s) { foreach (char c in s) if (c >= '0' && c <= '9') return true; return false; }
        private static bool HasSymbol(string s)
        {
            foreach (char c in s)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return true;
            return false;
        }

        private static bool HasRepeatRun(string s)
        {
            for (int i = 2; i < s.Length; i++)
                if (s[i] == s[i - 1] && s[i] == s[i - 2]) return true;
            return false;
        }

        // 检测键盘行连击（3 连）与顺序序列（4 连）
        private static string DetectSequence(string lower)
        {
            string[] rows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
            string[] seqs = { "0123456789", "abcdefghijklmnopqrstuvwxyz" };
            foreach (string row in rows)
            {
                for (int i = 0; i + 3 <= row.Length; i++)
                {
                    string r = row.Substring(i, 3);
                    if (lower.Contains(r) || lower.Contains(Reverse(r))) return "键盘连击（" + r + "）";
                }
            }
            foreach (string sq in seqs)
            {
                for (int i = 0; i + 4 <= sq.Length; i++)
                {
                    string r = sq.Substring(i, 4);
                    if (lower.Contains(r) || lower.Contains(Reverse(r))) return "顺序序列（" + r + "…）";
                }
            }
            return null;
        }

        private static string Reverse(string s)
        {
            char[] arr = s.ToCharArray();
            Array.Reverse(arr);
            return new string(arr);
        }

        private void Evaluate(string pwd)
        {
            lblErrNull.Text = "";
            if (pwd.Length == 0)
            {
                lblRating.Text = "评级：—";
                lblRating.ForeColor = Color.Black;
                bar.Value = 0;
                lblScore.Text = "0 / 100";
                lblDetail.Text = "";
                txtAdvice.Text = "";
                return;
            }

            bool weakHit = WeakSet.Contains(pwd.ToLowerInvariant());
            bool lower = HasLower(pwd), upper = HasUpper(pwd), digit = HasDigit(pwd), symbol = HasSymbol(pwd);
            bool repeat = HasRepeatRun(pwd);
            string seq = DetectSequence(pwd.ToLowerInvariant());

            // 长度得分（最高 45）
            int lenScore;
            int len = pwd.Length;
            if (len < 6) lenScore = 0;
            else if (len <= 7) lenScore = 10;
            else if (len <= 11) lenScore = 22;
            else if (len <= 15) lenScore = 34;
            else lenScore = 45;

            // 字符集多样性（最高 38）
            int divScore = 0;
            if (lower) divScore += 7;
            if (upper) divScore += 9;
            if (digit) divScore += 8;
            if (symbol) divScore += 14;

            int penalty = 0;
            if (repeat) penalty += 10;
            if (seq != null) penalty += 10;
            if (weakHit) penalty += 40;

            int score = Math.Max(0, Math.Min(100, lenScore + divScore - penalty));

            lblScore.Text = score + " / 100";
            bar.Value = score;

            string rating; Color color;
            if (score < 40) { rating = "弱"; color = Color.FromArgb(200, 0, 0); }
            else if (score < 60) { rating = "中"; color = Color.FromArgb(214, 100, 0); }
            else if (score < 80) { rating = "强"; color = Color.FromArgb(0, 120, 60); }
            else { rating = "极强"; color = Color.FromArgb(0, 90, 130); }
            lblRating.Text = "评级：" + rating + (weakHit ? "（命中常见弱口令表）" : "");
            lblRating.ForeColor = color;

            var classes = new List<string>();
            if (lower) classes.Add("小写字母");
            if (upper) classes.Add("大写字母");
            if (digit) classes.Add("数字");
            if (symbol) classes.Add("符号");
            lblDetail.Text = "长度 " + len + "；包含字符集：" + string.Join("、", classes.ToArray());

            var advice = new List<string>();
            if (weakHit) advice.Add("▲ 该密码命中内置常见弱口令表（约100条），被字典攻击秒破的风险极高，请立即更换！");
            if (len < 8) advice.Add("· 长度太短：建议不少于 12 位（长度是最有效的强度来源）。");
            else if (len < 12) advice.Add("· 长度可以更长：建议加长到 12 位以上。");
            if (!upper) advice.Add("· 没有大写字母：建议加入 1~2 个大写字母。");
            if (!digit) advice.Add("· 没有数字：建议加入数字。");
            if (!symbol) advice.Add("· 没有符号：建议加入 !@#$% 等符号。");
            if (repeat) advice.Add("· 存在连续重复字符（如 aaa）：容易被模式识别，建议去掉。");
            if (seq != null) advice.Add("· 存在键盘连击/顺序序列：" + seq + "，是最常被猜解的模式，建议去掉。");
            if (len >= 6 && len <= 16 && HasDigit(pwd) && long.TryParse(pwd, out long _))
                advice.Add("· 全部是数字：纯数字密码空间太小，强烈建议混入字母与符号。");
            if (advice.Count == 0)
                advice.Add("强度良好！继续保持：不要在多个网站复用同一密码，并建议开启两步验证。");

            txtAdvice.Lines = advice.ToArray();
        }
    }
}
