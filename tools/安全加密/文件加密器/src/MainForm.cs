using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FileEncrypter
{
    public class MainForm : Form
    {
        // 文件格式：8字节魔数 + 2字节版本 + 16字节盐 + 16字节IV + 密文体
        static readonly byte[] MAGIC = Encoding.ASCII.GetBytes("GHENC001");
        const ushort FORMAT_VERSION = 1;
        const int ITERATIONS = 50000;
        const int HEADER_SIZE = 42; // 8+2+16+16

        RadioButton rbEncrypt, rbDecrypt;
        TextBox txtSource, txtOutput, txtPwd, txtPwd2;
        Button btnBrowseSrc, btnBrowseOut, btnRun, btnCancel;
        CheckBox chkSameDir;
        Label lblPwd2, lblStrength, lblStatus;
        ProgressBar progress;

        CancellationTokenSource cts;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "文件加密器";
            Size = new Size(640, 420);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            AllowDrop = true;
            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) =>
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length == 1 && File.Exists(files[0])) SetSource(files[0]);
                else if (files != null && files.Length > 1) MessageBox.Show("一次只支持一个文件", "提示");
            };

            var grp = new GroupBox { Text = "模式", Location = new Point(12, 12), Size = new Size(600, 40) };
            rbEncrypt = new RadioButton { Text = "加密", Checked = true, Location = new Point(15, 14), AutoSize = true };
            rbDecrypt = new RadioButton { Text = "解密", Location = new Point(90, 14), AutoSize = true };
            rbEncrypt.CheckedChanged += (s, e) => UpdateMode();
            grp.Controls.Add(rbEncrypt); grp.Controls.Add(rbDecrypt);

            AddRow("源文件：", out txtSource, out btnBrowseSrc, 62, (s, e) => PickFile());
            AddRow("输出到：", out txtOutput, out btnBrowseOut, 94, (s, e) => PickOutput());

            chkSameDir = new CheckBox { Text = "输出到源文件同目录（加密生成 原名.ghenc，解密自动去掉 .ghenc）", Checked = true, AutoSize = true, Location = new Point(15, 126) };
            chkSameDir.CheckedChanged += (s, e) => UpdateMode();

            var lblPwd = new Label { Text = "密码：", Location = new Point(15, 162), AutoSize = true };
            txtPwd = new TextBox { Location = new Point(90, 158), Width = 380, UseSystemPasswordChar = false };
            txtPwd.TextChanged += (s, e) => lblStrength.Text = StrengthOf(txtPwd.Text);
            var lblHint = new Label { Text = "强度：-", Location = new Point(480, 162), AutoSize = true, ForeColor = Color.DimGray };
            lblStrength = lblHint;

            lblPwd2 = new Label { Text = "确认密码：", Location = new Point(15, 194), AutoSize = true };
            txtPwd2 = new TextBox { Location = new Point(90, 190), Width = 380 };
            SetPasswordChar();

            btnRun = new Button { Text = "开始", Location = new Point(90, 232), Size = new Size(120, 32) };
            btnRun.Click += (s, e) => Run();
            btnCancel = new Button { Text = "取消", Location = new Point(220, 232), Size = new Size(80, 32), Enabled = false };
            btnCancel.Click += (s, e) => cts?.Cancel();

            progress = new ProgressBar { Location = new Point(90, 276), Size = new Size(480, 20) };
            lblStatus = new Label { Text = "就绪", Location = new Point(90, 304), AutoSize = true, ForeColor = Color.DimGray };

            Controls.AddRange(new Control[] { grp, RowLabel("源文件："), txtSource, btnBrowseSrc, RowLabel("输出到："), txtOutput, btnBrowseOut,
                chkSameDir, lblPwd, txtPwd, lblHint, lblPwd2, txtPwd2, btnRun, btnCancel, progress, lblStatus });
            UpdateMode();
        }

        Label RowLabel(string t) { return new Label { Text = t, Location = new Point(15, t.Contains("源") ? 66 : 98), AutoSize = true }; }

        void AddRow(string title, out TextBox box, out Button btn, int y, EventHandler onClick)
        {
            box = new TextBox { Location = new Point(90, y - 4), Width = 430, ReadOnly = true };
            btn = new Button { Text = "浏览…", Location = new Point(528, y - 6), Size = new Size(72, 25), Enabled = false };
            btn.Click += onClick;
            var lbl = new Label { Text = title, Location = new Point(15, y), AutoSize = true };
            Controls.Add(lbl);
        }

        void PickFile()
        {
            using (var dlg = new OpenFileDialog { Title = "选择源文件" })
                if (dlg.ShowDialog() == DialogResult.OK) SetSource(dlg.FileName);
        }

        void PickOutput()
        {
            bool enc = rbEncrypt.Checked;
            using (var dlg = enc
                ? (FileDialog)new SaveFileDialog { Title = "保存加密文件", Filter = "加密文件|*.ghenc|所有文件|*.*", DefaultExt = "ghenc" }
                : (FileDialog)new SaveFileDialog { Title = "保存解密文件", Filter = "所有文件|*.*" })
                if (dlg.ShowDialog() == DialogResult.OK) txtOutput.Text = dlg.FileName;
        }

        void SetSource(string path)
        {
            txtSource.Text = path;
            txtOutput.Text = DefaultOutput(path);
            txtOutput.ReadOnly = chkSameDir.Checked;
        }

        string DefaultOutput(string src)
        {
            if (rbEncrypt.Checked) return src + ".ghenc";
            return src.EndsWith(".ghenc", StringComparison.OrdinalIgnoreCase)
                ? src.Substring(0, src.Length - 6) : src + ".decrypted";
        }

        void UpdateMode()
        {
            bool enc = rbEncrypt.Checked;
            lblPwd2.Visible = txtPwd2.Visible = enc;
            txtOutput.ReadOnly = chkSameDir.Checked;
            btnBrowseOut.Enabled = !chkSameDir.Checked;
            if (!string.IsNullOrEmpty(txtSource.Text)) txtOutput.Text = DefaultOutput(txtSource.Text);
        }

        void SetPasswordChar()
        {
            txtPwd.PasswordChar = '★';
            txtPwd2.PasswordChar = '★';
        }

        // 密码强度：长度 + 字符种类（小写/大写/数字/其他）
        static string StrengthOf(string pwd)
        {
            if (string.IsNullOrEmpty(pwd)) return "强度：-";
            int classes = 0;
            if (pwd.IndexOfAny("abcdefghijklmnopqrstuvwxyz".ToCharArray()) >= 0) classes++;
            if (pwd.IndexOfAny("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray()) >= 0) classes++;
            if (pwd.IndexOfAny("0123456789".ToCharArray()) >= 0) classes++;
            if (pwd.IndexOfAny("!@#$%^&*()-_=+[]{};:'\",.<>/?\\|`~ ".ToCharArray()) >= 0) classes++;
            bool strong = pwd.Length >= 12 && classes >= 3;
            bool weak = pwd.Length < 8 || classes <= 1;
            return strong ? "强度：强" : weak ? "强度：弱" : "强度：中";
        }

        async void Run()
        {
            string src = txtSource.Text.Trim();
            if (src.Length == 0 || !File.Exists(src)) { MessageBox.Show("请先选择源文件", "提示"); return; }
            string pwd = txtPwd.Text;
            if (pwd.Length == 0) { MessageBox.Show("请输入密码", "提示"); return; }
            if (rbEncrypt.Checked && pwd != txtPwd2.Text) { MessageBox.Show("两次输入的密码不一致", "提示"); return; }

            string target = txtOutput.Text.Trim();
            if (chkSameDir.Checked) target = DefaultOutput(src);
            if (target.Length == 0) { MessageBox.Show("请指定输出文件", "提示"); return; }
            if (string.Equals(Path.GetFullPath(src), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
            { MessageBox.Show("输出文件不能与源文件相同", "提示"); return; }
            if (File.Exists(target) && MessageBox.Show("目标文件已存在：\n" + target + "\n是否覆盖？", "确认覆盖",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            bool encrypt = rbEncrypt.Checked;
            btnRun.Enabled = false; btnCancel.Enabled = true;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            string statusPrefix = encrypt ? "加密中" : "解密中";
            try
            {
                await Task.Run(() =>
                {
                    if (encrypt) DoEncrypt(src, target, pwd, token, statusPrefix);
                    else DoDecrypt(src, target, pwd, token, statusPrefix);
                }, token);
                lblStatus.Text = (encrypt ? "加密完成：" : "解密完成：") + target;
                MessageBox.Show((encrypt ? "加密完成！" : "解密成功！") + "\n" + target, "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                lblStatus.Text = "已取消";
                TryDelete(target + ".tmp");
            }
            catch (WrongPasswordException ex)
            {
                lblStatus.Text = "解密失败";
                TryDelete(target + ".tmp");
                MessageBox.Show(ex.Message, "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "失败";
                TryDelete(target + ".tmp");
                MessageBox.Show("操作失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnRun.Enabled = true; btnCancel.Enabled = false;
                progress.Value = 0;
                cts.Dispose(); cts = null;
            }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* 清理失败可忽略 */ }
        }

        byte[] DeriveKey(string pwd, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(pwd, salt, ITERATIONS, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        void Report(long pos, long total, string prefix)
        {
            int pct = total > 0 ? (int)(pos * 100 / total) : 0;
            progress.BeginInvoke((Action)(() =>
            {
                if (pct < progress.Value) progress.Value = pct;
                else progress.Value = Math.Min(100, pct);
                lblStatus.Text = prefix + "… " + pct + "%";
            }));
        }

        void DoEncrypt(string src, string target, string pwd, CancellationToken token, string prefix)
        {
            var tmp = target + ".tmp";
            byte[] salt = new byte[16], iv = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) { rng.GetBytes(salt); rng.GetBytes(iv); }
            byte[] key = DeriveKey(pwd, salt);
            using (var aes = new RijndaelManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7, KeySize = 256, BlockSize = 128, Key = key, IV = iv })
            using (var input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            {
                output.Write(MAGIC, 0, 8);
                output.Write(BitConverter.GetBytes(FORMAT_VERSION), 0, 2);
                output.Write(salt, 0, 16);
                output.Write(iv, 0, 16);
                using (var enc = aes.CreateEncryptor())
                using (var cs = new CryptoStream(output, enc, CryptoStreamMode.Write))
                {
                    var buf = new byte[1024 * 1024];
                    int n; long total = input.Length;
                    while ((n = input.Read(buf, 0, buf.Length)) > 0)
                    {
                        token.ThrowIfCancellationRequested();
                        cs.Write(buf, 0, n);
                        Report(input.Position, total, prefix);
                    }
                    cs.FlushFinalBlock();
                }
            }
            FinishMove(tmp, target);
        }

        void DoDecrypt(string src, string target, string pwd, CancellationToken token, string prefix)
        {
            var tmp = target + ".tmp";
            byte[] header = new byte[HEADER_SIZE];
            try
            {
                using (var input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (input.Length < HEADER_SIZE) throw new WrongPasswordException("文件太小，不是有效的加密文件");
                    if (ReadFull(input, header, HEADER_SIZE) != HEADER_SIZE) throw new WrongPasswordException("文件头读取失败");
                    for (int i = 0; i < 8; i++)
                        if (header[i] != MAGIC[i]) throw new WrongPasswordException("魔数不符：该文件不是本工具加密的文件");
                    ushort ver = BitConverter.ToUInt16(header, 8);
                    if (ver != FORMAT_VERSION) throw new WrongPasswordException("文件版本不受支持（版本 " + ver + "）");
                    var salt = new byte[16]; Array.Copy(header, 10, salt, 0, 16);
                    var iv = new byte[16]; Array.Copy(header, 26, iv, 0, 16);
                    byte[] key = DeriveKey(pwd, salt);
                    using (var aes = new RijndaelManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7, KeySize = 256, BlockSize = 128, Key = key, IV = iv })
                    using (var cs = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                    {
                        var buf = new byte[1024 * 1024];
                        int n; long total = Math.Max(1, input.Length - HEADER_SIZE);
                        while ((n = cs.Read(buf, 0, buf.Length)) > 0)
                        {
                            token.ThrowIfCancellationRequested();
                            output.Write(buf, 0, n);
                            Report(input.Position - HEADER_SIZE, total, prefix);
                        }
                    }
                }
            }
            catch (CryptographicException)
            {
                throw new WrongPasswordException("密码错误（或文件已损坏），解密失败");
            }
            catch (OperationCanceledException) { throw; }
            catch (WrongPasswordException) { throw; }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException();
                throw new WrongPasswordException("解密失败：" + ex.Message);
            }
            FinishMove(tmp, target);
        }

        static int ReadFull(Stream s, byte[] buf, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = s.Read(buf, read, count - read);
                if (n <= 0) break;
                read += n;
            }
            return read;
        }

        void FinishMove(string tmp, string target)
        {
            try
            {
                if (File.Exists(target)) File.Delete(target);
            }
            catch (Exception ex) { throw new IOException("无法覆盖目标文件（可能被占用）：" + ex.Message); }
            File.Move(tmp, target);
        }
    }

    // 用于区分“密码/格式错误”与其他 IO 异常
    public class WrongPasswordException : Exception
    {
        public WrongPasswordException(string msg) : base(msg) { }
    }
}
