using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace LongImageSplitter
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
        private TextBox txtPath;
        private NumericUpDown numHeight, numOverlap;
        private RadioButton rdoPad, rdoScale;
        private PictureBox picPreview;
        private ListBox lstFiles;
        private Label lblInfo, lblErr;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Text = "长图切割";
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(820, 640);
            StartPosition = FormStartPosition.CenterScreen;

            var btnPick = new Button();
            btnPick.Text = "选择长图…";
            btnPick.SetBounds(14, 16, 100, 28);
            btnPick.Parent = this;
            btnPick.Click += OnPick;

            txtPath = new TextBox();
            txtPath.ReadOnly = true;
            txtPath.SetBounds(122, 19, 380, 26);
            txtPath.Parent = this;

            var lblH = new Label();
            lblH.Text = "目标高度(px)：";
            lblH.SetBounds(14, 56, 96, 24);
            lblH.Parent = this;
            numHeight = new NumericUpDown();
            numHeight.Minimum = 100;
            numHeight.Maximum = 20000;
            numHeight.Value = 1920;
            numHeight.SetBounds(110, 52, 90, 26);
            numHeight.Parent = this;

            var lblO = new Label();
            lblO.Text = "重叠像素(px)：";
            lblO.SetBounds(230, 56, 96, 24);
            lblO.Parent = this;
            numOverlap = new NumericUpDown();
            numOverlap.Minimum = 0;
            numOverlap.Maximum = 500;
            numOverlap.Value = 0;
            numOverlap.SetBounds(326, 52, 90, 26);
            numOverlap.Parent = this;
            var lblOTip = new Label();
            lblOTip.Text = "相邻两段重复的行数，方便阅读衔接";
            lblOTip.ForeColor = Color.Gray;
            lblOTip.SetBounds(424, 56, 260, 24);
            lblOTip.Parent = this;

            var lblLast = new Label();
            lblLast.Text = "最后一张不足时：";
            lblLast.SetBounds(14, 92, 110, 24);
            lblLast.Parent = this;
            rdoPad = new RadioButton();
            rdoPad.Text = "留白（保持原宽）";
            rdoPad.Checked = true;
            rdoPad.SetBounds(124, 90, 140, 24);
            rdoPad.Parent = this;
            rdoScale = new RadioButton();
            rdoScale.Text = "缩放到目标高度";
            rdoScale.SetBounds(270, 90, 140, 24);
            rdoScale.Parent = this;

            var btnCut = new Button();
            btnCut.Text = "开始切割";
            btnCut.BackColor = Color.FromArgb(215, 235, 215);
            btnCut.SetBounds(600, 52, 110, 32);
            btnCut.Parent = this;
            btnCut.Click += OnCut;

            lblErr = new Label();
            lblErr.ForeColor = Color.Red;
            lblErr.SetBounds(14, 122, 700, 24);
            lblErr.Parent = this;

            picPreview = new PictureBox();
            picPreview.SizeMode = PictureBoxSizeMode.Zoom;
            picPreview.BorderStyle = BorderStyle.FixedSingle;
            picPreview.BackColor = Color.FromArgb(245, 245, 245);
            picPreview.SetBounds(14, 150, 420, 460);
            picPreview.Parent = this;

            lstFiles = new ListBox();
            lstFiles.SetBounds(446, 150, 360, 430);
            lstFiles.HorizontalScrollbar = true;
            lstFiles.Parent = this;

            lblInfo = new Label();
            lblInfo.SetBounds(446, 586, 360, 40);
            lblInfo.ForeColor = Color.DimGray;
            lblInfo.Text = "输出到所选图片所在目录的 split/ 子目录，PNG 格式。";
            lblInfo.Parent = this;
        }

        private void OnPick(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择要切割的长图";
                dlg.Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件 (*.*)|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    txtPath.Text = dlg.FileName;
            }
        }

        private void OnCut(object sender, EventArgs e)
        {
            string path = txtPath.Text.Trim();
            if (path.Length == 0 || !File.Exists(path))
            {
                lblErr.Text = "请先选择一张图片";
                return;
            }
            int target = (int)numHeight.Value;
            int overlap = (int)numOverlap.Value;
            if (target <= overlap)
            {
                lblErr.Text = "目标高度必须大于重叠像素";
                return;
            }
            lblErr.Text = "";

            Image src = null;
            try
            {
                src = Image.FromFile(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法读取图片：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                using (src)
                {
                    int w = src.Width;
                    int h = src.Height;
                    if (h <= target)
                    {
                        lblErr.Text = "图片高度（" + h + "px）不大于目标高度，无需切割";
                        return;
                    }

                    // 计算每段的起始位置
                    var ranges = new List<Point>(); // Y=起点, 高度存 Y 字段外的列表
                    int step = target - overlap;
                    int start = 0;
                    while (start < h)
                    {
                        int ph = Math.Min(target, h - start);
                        ranges.Add(new Point(start, ph));
                        if (start + ph >= h) break;
                        start += step;
                    }

                    string outDir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".", "split");
                    Directory.CreateDirectory(outDir);

                    var outputs = new List<string>();
                    for (int i = 0; i < ranges.Count; i++)
                    {
                        int y = ranges[i].X;
                        int ph = ranges[i].Y;
                        bool isLast = (i == ranges.Count - 1);
                        Bitmap piece;
                        Rectangle srcRect = new Rectangle(0, y, w, ph);

                        if (isLast && ph < target && rdoScale.Checked)
                        {
                            // 等比缩放到目标高度
                            int newW = Math.Max(1, (int)Math.Round(w * (double)target / ph));
                            piece = new Bitmap(newW, target);
                            using (Graphics g = Graphics.FromImage(piece))
                            {
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.DrawImage(src, new Rectangle(0, 0, newW, target), srcRect, GraphicsUnit.Pixel);
                            }
                        }
                        else
                        {
                            // 统一输出目标高度，最后一段不足时下方留白
                            piece = new Bitmap(w, target);
                            using (Graphics g = Graphics.FromImage(piece))
                            {
                                g.Clear(Color.White);
                                g.DrawImage(src, new Rectangle(0, 0, w, ph), srcRect, GraphicsUnit.Pixel);
                            }
                        }

                        string outFile = Path.Combine(outDir, "piece_" + (i + 1).ToString("00") + ".png");
                        piece.Save(outFile, ImageFormat.Png);
                        piece.Dispose();
                        outputs.Add(outFile);
                    }

                    lstFiles.Items.Clear();
                    foreach (string s in outputs) lstFiles.Items.Add(s);

                    // 预览第一张（先释放旧的预览图）
                    if (picPreview.Image != null)
                    {
                        Image old = picPreview.Image;
                        picPreview.Image = null;
                        old.Dispose();
                    }
                    picPreview.Image = Image.FromFile(outputs[0]);

                    lblInfo.Text = "已切割 " + outputs.Count + " 张（原图 " + w + "×" + h + "px，每段 " + target +
                        "px，重叠 " + overlap + "px）\r\n输出目录：" + outDir;
                }
            }
            catch (OutOfMemoryException)
            {
                MessageBox.Show("图片过大，GDI+ 无法处理，请尝试缩小原图后重试。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("切割失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
