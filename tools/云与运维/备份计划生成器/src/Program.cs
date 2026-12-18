using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace BackupPlan
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show("操作失败：" + e.Exception.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show("程序异常：" + ((Exception)e.ExceptionObject).Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox source = new TextBox(), target = new TextBox(), remoteUser = new TextBox(), remoteHost = new TextBox();
        private readonly ComboBox frequency = new ComboBox(), targetType = new ComboBox(), scriptType = new ComboBox();
        private readonly TextBox retain = new TextBox(), script = new TextBox();
        private readonly Label error = new Label(), status = new Label();
        private readonly CheckBox ssh = new CheckBox { Text = "SFTP/SSH 参数", Location = new Point(626, 172), AutoSize = true };
        private readonly string settingsFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeekHubTools", "备份计划生成器", "settings.txt");

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Text = "备份计划生成器"; Width = 980; Height = 760; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.WhiteSmoke;
            var title = new Label { Text = "备份计划生成器", Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold), AutoSize = true, Location = new Point(20, 16) };
            var intro = new Label { Text = "只生成 robocopy / rsync 备份脚本，不执行备份，也不保存密码。", AutoSize = true, Location = new Point(20, 50) };
            Add("备份目录", 20, 85, source, 920);
            Add("目标类型", 20, 128, targetType, 210); Add("目标目录 / 远程路径", 248, 128, target, 692);
            Add("脚本类型", 20, 171, scriptType, 210); Add("备份频率", 248, 171, frequency, 210); Add("保留份数", 476, 171, retain, 130);
            var userLabel = new Label { Text = "远程用户", Location = new Point(20, 211), AutoSize = true }; remoteUser.SetBounds(20, 231, 210, 27);
            var hostLabel = new Label { Text = "远程主机", Location = new Point(248, 211), AutoSize = true }; remoteHost.SetBounds(248, 231, 460, 27);
            targetType.Items.AddRange(new object[] { "本地目录", "网络共享（UNC）", "SFTP / SSH 远程" });
            scriptType.Items.AddRange(new object[] { "Windows（robocopy）", "Linux / macOS（rsync）" });
            frequency.Items.AddRange(new object[] { "每日", "每周" });
            targetType.SelectedIndex = 0; scriptType.SelectedIndex = 0; frequency.SelectedIndex = 0; retain.Text = "7";
            error.SetBounds(20, 271, 920, 28); error.ForeColor = Color.Red;
            var generate = new Button { Text = "生成脚本", Location = new Point(20, 307), Size = new Size(120, 33), BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
            var copy = new Button { Text = "复制脚本", Location = new Point(154, 307), Size = new Size(120, 33) };
            var save = new Button { Text = "保存脚本", Location = new Point(288, 307), Size = new Size(120, 33) };
            var report = new Button { Text = "导出说明", Location = new Point(422, 307), Size = new Size(120, 33) };
            script.SetBounds(20, 355, 920, 330); script.Multiline = true; script.ScrollBars = ScrollBars.Both; script.Font = new Font("Consolas", 10F);
            status.SetBounds(20, 694, 920, 25); status.ForeColor = Color.FromArgb(70, 70, 70);
            Controls.AddRange(new Control[] { title, intro, error, generate, copy, save, report, script, status, ssh, userLabel, hostLabel, remoteUser, remoteHost });
            Font = new Font("Microsoft YaHei UI", 9F); foreach (Control c in Controls) if (c != title) c.Font = Font; script.Font = new Font("Consolas", 10F);
            generate.Click += delegate { Generate(); }; copy.Click += Copy; save.Click += SaveScript; report.Click += Export;
            ssh.CheckedChanged += delegate { UpdateTargetType(); }; targetType.SelectedIndexChanged += delegate { UpdateTargetType(); };
            Load += delegate { LoadSettings(); UpdateTargetType(); ApplyFont(); };
        }

        private void ApplyFont() { Font = new Font("Microsoft YaHei UI", 9F); script.Font = new Font("Consolas", 10F); }

        private void UpdateTargetType()
        {
            if (ssh.Checked) targetType.SelectedIndex = 2;
            remoteUser.Enabled = remoteHost.Enabled = targetType.SelectedIndex == 2;
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(settingsFile)) return;
                var f = File.ReadAllLines(settingsFile);
                if (f.Length >= 5) { source.Text = f[0]; target.Text = f[1]; retain.Text = f[2]; frequency.Text = f[3]; targetType.Text = f[4]; }
                if (f.Length >= 7) { remoteUser.Text = f[5]; remoteHost.Text = f[6]; }
            }
            catch { }
        }

        private bool CheckInput()
        {
            error.Text = ""; int count;
            if (string.IsNullOrWhiteSpace(source.Text) || string.IsNullOrWhiteSpace(target.Text)) { error.Text = "备份目录和目标路径不能为空。"; return false; }
            if (!int.TryParse(retain.Text, out count) || count < 1 || count > 999) { error.Text = "保留份数须为 1～999 的整数。"; return false; }
            if (targetType.SelectedIndex == 2 && (string.IsNullOrWhiteSpace(remoteUser.Text) || string.IsNullOrWhiteSpace(remoteHost.Text))) { error.Text = "SFTP/SSH 目标需要填写远程用户和主机。"; return false; }
            if (targetType.SelectedIndex == 0 && source.Text.Trim().Equals(target.Text.Trim(), StringComparison.OrdinalIgnoreCase)) { error.Text = "源目录和目标目录不能相同。"; return false; }
            return true;
        }

        private string Quote(string s) { return "\"" + s.Trim().Trim('"').Replace("\"", "\\\"") + "\""; }
        private string RemoteTarget() { return remoteUser.Text.Trim() + "@" + remoteHost.Text.Trim() + ":" + target.Text.Trim(); }

        private void Generate()
        {
            if (!CheckInput()) { script.Text = ""; return; }
            string when = frequency.SelectedIndex == 0 ? "每天" : "每周日";
            string stamp = frequency.SelectedIndex == 0 ? "yyyyMMdd_HHmmss" : "yyyyMMdd";
            string name = "backup_" + DateTime.Now.ToString(stamp);
            if (scriptType.SelectedIndex == 0)
            {
                if (targetType.SelectedIndex == 2) { error.Text = "Windows 本机脚本不支持 SFTP，请改用 rsync 或网络共享目标。"; return; }
                script.Text = "@echo off\r\nchcp 65001 >nul\r\nrem 备份计划：" + when + "执行，仅生成不自动运行\r\n" +
                    "setlocal\r\nset SRC=" + source.Text.Trim() + "\r\nset DST=" + target.Text.Trim() + "\r\nset STAMP=%date:~0,4%%date:~5,2%%date:~8,2%_%time:~0,2%%time:~3,2%%time:~6,2%\r\n" +
                    "set STAMP=%STAMP: =0%\r\nset DEST=%DST%\\backup_%STAMP%\r\n" +
                    "if not exist \"%DEST%\" mkdir \"%DEST%\"\r\nrobocopy \"%SRC%\" \"%DEST%\" /E /COPY:DAT /DCOPY:DAT /R:2 /W:5 /NFL /NDL /NP\r\n" +
                    "if errorlevel 8 (echo [ERROR] 备份失败 & exit /b 1)\r\n" +
                    "powershell -NoProfile -Command \"Get-ChildItem -LiteralPath '%DST%' -Directory -Filter 'backup_*' | Sort-Object LastWriteTime -Descending | Select-Object -Skip " + retain.Text + " | Remove-Item -Recurse -Force\"\r\necho [OK] 备份完成：%DEST%\r\nendlocal\r\n";
            }
            else
            {
                string dest = targetType.SelectedIndex == 2 ? RemoteTarget() : target.Text.Trim();
                string stampExpr = frequency.SelectedIndex == 0 ? "date +%Y%m%d_%H%M%S" : "date +%Y%m%d";
                string remoteClean = targetType.SelectedIndex == 2 ? "\nssh " + remoteUser.Text.Trim() + "@" + remoteHost.Text.Trim() + " \"find " + target.Text.Trim() + " -maxdepth 1 -type d -name 'backup_*' -printf '%T@ %p\\n' | sort -nr | tail -n +" + (int.Parse(retain.Text) + 1) + " | cut -d' ' -f2- | xargs -r rm -rf --\"" : "\nfind " + target.Text.Trim() + " -maxdepth 1 -type d -name 'backup_*' -printf '%T@ %p\\n' | sort -nr | tail -n +" + (int.Parse(retain.Text) + 1) + " | cut -d' ' -f2- | xargs -r rm -rf --";
                script.Text = "#!/usr/bin/env bash\r\nset -euo pipefail\r\n# 备份计划：" + when + "执行；远程登录请预先配置 SSH 密钥。\r\nSRC=" + Quote(source.Text) + "\r\nDEST_ROOT=" + Quote(dest) + "\r\nDEST=\"$DEST_ROOT/backup_$(" + stampExpr + ")\"\r\n" +
                    (targetType.SelectedIndex == 2 ? "ssh " + remoteUser.Text.Trim() + "@" + remoteHost.Text.Trim() + " \"mkdir -p -- " + Quote(target.Text) + "\"\r\n" : "mkdir -p -- \"$DEST\"\r\n") +
                    "rsync -a --delete --protect-args \"$SRC/\" \"$DEST/\"\r\n" + remoteClean + "\r\necho \"[OK] 备份完成：$DEST\"\r\n";
            }
            error.Text = ""; status.Text = "脚本已生成（" + when + "，保留 " + retain.Text + " 份）。请检查路径与权限后再手动运行。";
            SaveSettings();
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
                File.WriteAllLines(settingsFile, new[] { source.Text.Trim(), target.Text.Trim(), retain.Text.Trim(), frequency.Text, targetType.Text, remoteUser.Text.Trim(), remoteHost.Text.Trim() }, Encoding.UTF8);
            }
            catch { }
        }

        private void Copy(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(script.Text)) { MessageBox.Show("请先生成脚本。", "提示"); return; }
            Clipboard.SetText(script.Text); status.Text = "脚本已复制到剪贴板。";
        }

        private void SaveScript(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(script.Text)) { MessageBox.Show("请先生成脚本。", "提示"); return; }
            bool bat = scriptType.SelectedIndex == 0;
            using (var dialog = new SaveFileDialog { Filter = bat ? "批处理 (*.bat)|*.bat" : "Shell 脚本 (*.sh)|*.sh", FileName = bat ? "backup_plan.bat" : "backup_plan.sh" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllText(dialog.FileName, script.Text, bat ? Encoding.Default : new UTF8Encoding(false)); status.Text = "已保存：" + dialog.FileName; }
                catch (Exception ex) { MessageBox.Show("保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void Export(object sender, EventArgs e)
        {
            if (!CheckInput()) return;
            using (var dialog = new SaveFileDialog { Filter = "文本报告 (*.txt)|*.txt", FileName = "备份计划说明.txt" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = "备份计划说明\r\n源目录：" + source.Text + "\r\n目标类型：" + targetType.Text + "\r\n目标：" + target.Text + "\r\n频率：" + frequency.Text + "\r\n保留份数：" + retain.Text + "\r\n脚本类型：" + scriptType.Text + "\r\n\r\n" + script.Text;
                    File.WriteAllText(dialog.FileName, text, Encoding.UTF8); status.Text = "说明已导出。";
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void Add(string text, int x, int y, Control box, int width)
        { var l = new Label { Text = text, Location = new Point(x, y - 22), AutoSize = true }; box.SetBounds(x, y, width, 27); Controls.Add(l); Controls.Add(box); }
    }
}
