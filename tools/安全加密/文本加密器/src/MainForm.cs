using System;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace TextEncrypter
{
    public class MainForm : Form
    {
        // 密文格式：GHTXT1:Base64( 16字节盐 + 16字节IV + AES-256-CBC密文 )
        const string PREFIX = "GHTXT1:";
        const int ITERATIONS = 50000;

        TextBox txtInput, txtOutput, txtPwd;
        Button btnEnc, btnDec, btnCopy, btnPaste, btnClear;
        Label lblStats;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "文本加密器";
            MinimumSize = new Size(680, 560);
            Size = new Size(680, 560);
            StartPosition = FormStartPosition.CenterScreen;

            var lblIn = new Label { Text = "原文输入：", Location = new Point(12, 12), AutoSize = true };
            txtInput = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new Point(12, 32), Size = new Size(640, 160) };

            var lblPwd = new Label { Text = "密码：", Location = new Point(12, 202), AutoSize = true };
            txtPwd = new TextBox { Location = new Point(70, 198), Width = 420, PasswordChar = '★' };
            btnEnc = new Button { Text = "加密", Location = new Point(500, 196), Size = new Size(70, 26) };
            btnDec = new Button { Text = "解密", Location = new Point(576, 196), Size = new Size(70, 26) };
            btnEnc.Click += (s, e) => DoEncrypt();
            btnDec.Click += (s, e) => DoDecrypt();

            var lblOut = new Label { Text = "输出（Base64 密文）：", Location = new Point(12, 234), AutoSize = true };
            txtOutput = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Location = new Point(12, 254), Size = new Size(640, 160) };

            btnCopy = new Button { Text = "复制结果", Location = new Point(12, 424), Size = new Size(90, 28) };
            btnPaste = new Button { Text = "粘贴原文", Location = new Point(110, 424), Size = new Size(90, 28) };
            btnClear = new Button { Text = "清空全部", Location = new Point(208, 424), Size = new Size(90, 28) };
            btnCopy.Click += (s, e) => { if (txtOutput.Text.Length > 0) { Clipboard.SetText(txtOutput.Text); lblStats.Text = "已复制到剪贴板"; } };
            btnPaste.Click += (s, e) => { if (Clipboard.ContainsText()) txtInput.Text = Clipboard.GetText(); UpdateStats(); };
            btnClear.Click += (s, e) => { txtInput.Clear(); txtOutput.Clear(); txtPwd.Clear(); UpdateStats(); };

            lblStats = new Label { Text = "统计：原文 0 字符 / 密文 0 字符", Location = new Point(310, 430), AutoSize = true, ForeColor = Color.DimGray };
            txtInput.TextChanged += (s, e) => UpdateStats();

            Controls.AddRange(new Control[] { lblIn, txtInput, lblPwd, txtPwd, btnEnc, btnDec, lblOut, txtOutput, btnCopy, btnPaste, btnClear, lblStats });
        }

        void UpdateStats()
        {
            lblStats.Text = "统计：原文 " + txtInput.Text.Length + " 字符 / 密文 " + txtOutput.Text.Length + " 字符";
        }

        byte[] DeriveKey(string pwd, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(pwd, salt, ITERATIONS, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        void DoEncrypt()
        {
            string plain = txtInput.Text;
            string pwd = txtPwd.Text;
            if (plain.Length == 0) { MessageBox.Show("请输入要加密的文本", "提示"); return; }
            if (pwd.Length == 0) { MessageBox.Show("请输入密码", "提示"); return; }
            try
            {
                byte[] salt = new byte[16], iv = new byte[16];
                using (var rng = RandomNumberGenerator.Create()) { rng.GetBytes(salt); rng.GetBytes(iv); }
                byte[] key = DeriveKey(pwd, salt);
                byte[] cipher;
                using (var aes = new RijndaelManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7, KeySize = 256, BlockSize = 128, Key = key, IV = iv })
                using (var enc = aes.CreateEncryptor())
                    cipher = enc.TransformFinalBlock(Encoding.UTF8.GetBytes(plain), 0, Encoding.UTF8.GetByteCount(plain));

                var payload = new byte[32 + cipher.Length];
                Array.Copy(salt, 0, payload, 0, 16);
                Array.Copy(iv, 0, payload, 16, 16);
                Array.Copy(cipher, 0, payload, 32, cipher.Length);
                txtOutput.Text = PREFIX + Convert.ToBase64String(payload);
                UpdateStats();
                lblStats.Text = "加密完成 " + lblStats.Text;
            }
            catch (Exception ex)
            {
                MessageBox.Show("加密失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void DoDecrypt()
        {
            string data = txtInput.Text.Trim();
            string pwd = txtPwd.Text;
            if (data.Length == 0) { MessageBox.Show("请把密文粘贴到上方输入框", "提示"); return; }
            if (pwd.Length == 0) { MessageBox.Show("请输入密码", "提示"); return; }
            if (!data.StartsWith(PREFIX, StringComparison.Ordinal))
            {
                MessageBox.Show("密文格式不符：缺少 \"GHTXT1:\" 前缀，不是本工具生成的密文", "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            byte[] payload;
            try { payload = Convert.FromBase64String(data.Substring(PREFIX.Length)); }
            catch
            {
                MessageBox.Show("Base64 解码失败：密文内容不完整或已被修改", "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (payload.Length < 33)
            {
                MessageBox.Show("密文太短，内容不完整", "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                var salt = new byte[16]; Array.Copy(payload, 0, salt, 0, 16);
                var iv = new byte[16]; Array.Copy(payload, 16, iv, 0, 16);
                byte[] key = DeriveKey(pwd, salt);
                byte[] plain;
                using (var aes = new RijndaelManaged { Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7, KeySize = 256, BlockSize = 128, Key = key, IV = iv })
                using (var dec = aes.CreateDecryptor())
                    plain = dec.TransformFinalBlock(payload, 32, payload.Length - 32);
                txtOutput.Text = Encoding.UTF8.GetString(plain);
                UpdateStats();
                lblStats.Text = "解密成功 " + lblStats.Text;
            }
            catch (CryptographicException)
            {
                // 密码错误时输出框保持原样
                MessageBox.Show("密码错误（或密文已损坏），解密失败", "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("解密失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
