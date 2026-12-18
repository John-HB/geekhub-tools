using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ImageConverter
{
    public class MainForm : Form
    {
        private readonly TextBox txtDir = new TextBox();
        private readonly Button btnBrowse = new Button();
        private readonly CheckBox chkRecursive = new CheckBox();
        private readonly TextBox txtExt = new TextBox();
        private readonly RadioButton rbJpg = new RadioButton();
        private readonly RadioButton rbPng = new RadioButton();
        private readonly RadioButton rbBmp = new RadioButton();
        private readonly TrackBar tbQuality = new TrackBar();
        private readonly Label lblQuality = new Label();
        private readonly TextBox txtOut = new TextBox();
        private readonly CheckBox chkOverwrite = new CheckBox();
        private readonly Button btnStart = new Button();
        private readonly Button btnCancel = new Button();
        private readonly ProgressBar pb = new ProgressBar();
        private readonly Label lblCount = new Label();
        private readonly ListBox lstFail = new ListBox();
        private readonly Label lblFail = new Label();

        private CancellationTokenSource cts;
        private volatile bool closed;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "图片批量转换";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(856, 520);
            MinimumSize = new Size(760, 460);
            StartPosition = FormStartPosition.CenterScreen;

            var lblDir = new Label { Text = "目录：", AutoSize = true, Location = new Point(12, 16) };
            txtDir.SetBounds(60, 13, 500, 23);
            btnBrowse.Text = "浏览...";
            btnBrowse.SetBounds(566, 12, 64, 25);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { Description = "选择包含图片的目录" })
                {
                    if (Directory.Exists(txtDir.Text)) fbd.SelectedPath = txtDir.Text;
                    if (fbd.ShowDialog(this) == DialogResult.OK) txtDir.Text = fbd.SelectedPath;
                }
            };
            chkRecursive.Text = "包含子目录";
            chkRecursive.SetBounds(638, 14, 120, 24);

            var lblExt = new Label { Text = "扩展名过滤：", AutoSize = true, Location = new Point(12, 47) };
            txtExt.SetBounds(90, 44, 220, 23);
            txtExt.Text = ".png, .jpg, .jpeg, .bmp, .gif";
            var lblFmt = new Label { Text = "目标格式：", AutoSize = true, Location = new Point(330, 47) };
            rbJpg.Text = "JPG";
            rbJpg.SetBounds(400, 45, 58, 24);
            rbJpg.Checked = true;
            rbPng.Text = "PNG";
            rbPng.SetBounds(462, 45, 58, 24);
            rbBmp.Text = "BMP";
            rbBmp.SetBounds(524, 45, 58, 24);
            rbJpg.CheckedChanged += (s, e) => tbQuality.Enabled = rbJpg.Checked;

            var lblQ = new Label { Text = "JPG 质量：", AutoSize = true, Location = new Point(12, 81) };
            tbQuality.Minimum = 1;
            tbQuality.Maximum = 100;
            tbQuality.Value = 85;
            tbQuality.TickFrequency = 10;
            tbQuality.SetBounds(88, 74, 180, 30);
            tbQuality.Scroll += (s, e) => lblQuality.Text = tbQuality.Value.ToString();
            lblQuality.AutoSize = true;
            lblQuality.SetBounds(276, 81, 40, 18);
            lblQuality.Text = "85";
            var lblOut = new Label { Text = "输出子目录：", AutoSize = true, Location = new Point(330, 81) };
            txtOut.SetBounds(410, 78, 120, 23);
            txtOut.Text = "converted";
            chkOverwrite.Text = "覆盖已有输出文件";
            chkOverwrite.SetBounds(540, 80, 150, 24);

            btnStart.Text = "开始转换";
            btnStart.SetBounds(12, 116, 100, 28);
            btnStart.Click += BtnStart_Click;
            btnCancel.Text = "取消";
            btnCancel.SetBounds(120, 116, 70, 28);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => { try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
            pb.SetBounds(210, 121, 400, 20);
            lblCount.AutoSize = true;
            lblCount.SetBounds(620, 121, 230, 18);
            lblCount.Text = "就绪";

            lblFail.Text = "失败 / 跳过清单：";
            lblFail.AutoSize = true;
            lblFail.SetBounds(12, 152, 300, 18);
            lstFail.SetBounds(12, 170, 832, 330);
            lstFail.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lstFail.IntegralHeight = false;

            Controls.AddRange(new Control[]
            {
                lblDir, txtDir, btnBrowse, chkRecursive, lblExt, txtExt, lblFmt, rbJpg, rbPng, rbBmp,
                lblQ, tbQuality, lblQuality, lblOut, txtOut, chkOverwrite,
                btnStart, btnCancel, pb, lblCount, lblFail, lstFail
            });

            FormClosing += (s, e) => { closed = true; try { cts?.Cancel(); } catch (ObjectDisposedException) { } };
        }

        private static HashSet<string> ParseExts(string text)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return set;
            foreach (var part in text.Split(new[] { ',', ';', ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var e = part.Trim().TrimStart('*').TrimStart('.').Trim();
                if (e.Length > 0) set.Add("." + e);
            }
            return set;
        }

        private static string FormatSize(long b)
        {
            if (b < 1024) return b + " B";
            if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / 1024.0 / 1024).ToString("0.##") + " MB";
            return (b / 1024.0 / 1024 / 1024).ToString("0.##") + " GB";
        }

        private static void Collect(string dir, bool recursive, HashSet<string> exts, List<string> acc)
        {
            string[] files = new string[0], subs = new string[0];
            try { files = Directory.GetFiles(dir); }
            catch (UnauthorizedAccessException) { return; }
            catch (IOException) { return; }
            foreach (var p in files)
                if (exts.Count == 0 || exts.Contains(Path.GetExtension(p)))
                    acc.Add(p);
            if (recursive)
            {
                try { subs = Directory.GetDirectories(dir); }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
                foreach (var sub in subs)
                    Collect(sub, true, exts, acc);
            }
        }

        private void Ui(Action a)
        {
            if (closed || IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private static void SaveJpeg(Image img, string path, int quality)
        {
            var codec = ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.MimeType == "image/jpeg");
            if (codec == null) throw new Exception("系统缺少 JPEG 编码器");
            using (var ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);
                img.Save(path, codec, ep);
            }
        }

        private static void ConvertOne(string src, string target, string fmt, int quality)
        {
            // 先读入内存再解码，避免 Image 对象锁定源文件
            using (var ms = new MemoryStream(File.ReadAllBytes(src)))
            using (var img = Image.FromStream(ms))
            {
                var dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                if (fmt == "jpg")
                {
                    // JPG 无透明通道：统一铺白底重绘（GIF 取默认第一帧）
                    using (var bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format24bppRgb))
                    {
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.Clear(Color.White);
                            g.DrawImage(img, new Rectangle(0, 0, img.Width, img.Height));
                        }
                        SaveJpeg(bmp, target, quality);
                    }
                }
                else
                {
                    img.Save(target, fmt == "png" ? ImageFormat.Png : ImageFormat.Bmp);
                }
            }
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0 || !Directory.Exists(dir))
            {
                MessageBox.Show("目录不存在或不可访问：" + dir, "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var exts = ParseExts(txtExt.Text);
            if (exts.Count == 0)
            {
                MessageBox.Show("扩展名过滤为空，请填写要转换的图片扩展名。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var files = new List<string>();
            Collect(dir, chkRecursive.Checked, exts, files);
            if (files.Count == 0)
            {
                MessageBox.Show("未找到匹配的图片文件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string fmt = rbJpg.Checked ? "jpg" : rbPng.Checked ? "png" : "bmp";
            int quality = tbQuality.Value;
            string outSub = txtOut.Text.Trim();

            lstFail.Items.Clear();
            pb.Minimum = 0;
            pb.Maximum = files.Count;
            pb.Value = 0;
            btnStart.Enabled = false;
            btnCancel.Enabled = true;
            lblCount.Text = string.Format("完成 0 / 失败 0 / 跳过 0 / 共 {0}", files.Count);

            cts = new CancellationTokenSource();
            var token = cts.Token;
            bool overwrite = chkOverwrite.Checked;
            int ok = 0, fail = 0, skip = 0;

            Task.Run(() =>
            {
                foreach (var src in files)
                {
                    if (token.IsCancellationRequested || closed) break;
                    try
                    {
                        string srcDir = Path.GetDirectoryName(src);
                        string targetDir = outSub.Length == 0
                            ? srcDir
                            : (Path.IsPathRooted(outSub) ? outSub : Path.Combine(srcDir, outSub));
                        string target = Path.Combine(targetDir, Path.GetFileNameWithoutExtension(src) + "." + fmt);
                        if (string.Equals(target, src, StringComparison.OrdinalIgnoreCase))
                        {
                            skip++;
                            Ui(() => lstFail.Items.Add(src + "：源与输出位置相同，已跳过"));
                        }
                        else if (File.Exists(target) && !overwrite)
                        {
                            skip++;
                            Ui(() => lstFail.Items.Add(src + "：输出文件已存在，已跳过"));
                        }
                        else
                        {
                            ConvertOne(src, target, fmt, quality);
                            ok++;
                        }
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        string reason = ex is OutOfMemoryException
                            ? "图片损坏或格式不支持"
                            : (ex is IOException || ex is UnauthorizedAccessException)
                                ? "文件被占用或无访问权限：" + ex.Message
                                : ex.Message;
                        Ui(() => lstFail.Items.Add(src + "：" + reason));
                    }
                    Ui(() =>
                    {
                        if (pb.Value < pb.Maximum) pb.Value++;
                        lblCount.Text = string.Format("完成 {0} / 失败 {1} / 跳过 {2} / 共 {3}", ok, fail, skip, files.Count);
                    });
                }
                bool cancelled = token.IsCancellationRequested;
                Ui(() =>
                {
                    btnStart.Enabled = true;
                    btnCancel.Enabled = false;
                    lblCount.Text = string.Format("完成 {0} / 失败 {1} / 跳过 {2} / 共 {3}", ok, fail, skip, files.Count)
                                    + (cancelled ? "（已取消）" : "（完成）");
                });
            });
        }
    }
}
