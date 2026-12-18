using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace CompositionGrid
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
            Application.Run(new MainForm());
        }
        private static void ShowError(Exception ex)
        {
            MessageBox.Show("操作失败：\r\n" + (ex == null ? "未知错误" : ex.Message), "构图网格叠加", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Font uiFont = new Font("Microsoft YaHei UI", 9F);
        private readonly ImageView imageView = new ImageView();
        private readonly ComboBox grid = new ComboBox();
        private readonly CheckBox show = new CheckBox();
        private readonly Label status = new Label();
        private readonly Label error = new Label();
        private Image photo;
        private string imagePath;

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            UiSkin.Skin(this);
            Font = uiFont; Text = "构图网格叠加"; ClientSize = new Size(960, 680);
            StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(800, 560);
            BackColor = Color.FromArgb(246, 248, 251);

            var top = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(18, 12, 18, 8), BackColor = Color.White };
            var open = new Button { Text = "打开照片", Location = new Point(18, 15), Size = new Size(105, 34), Font = uiFont };
            open.Click += OpenPhoto;
            var title = new Label { Text = "构图网格叠加", AutoSize = true, Location = new Point(145, 10), Font = new Font(uiFont.FontFamily, 15F, FontStyle.Bold) };
            var hint = new Label { Text = "预览仅缩放显示，导出时保留原图分辨率", AutoSize = true, Location = new Point(145, 40), ForeColor = Color.Gray };
            grid.Location = new Point(520, 15); grid.Width = 150; grid.DropDownStyle = ComboBoxStyle.DropDownList;
            grid.Items.AddRange(new object[] { "三分法", "黄金分割", "中心十字", "对角线" }); grid.SelectedIndex = 0;
            grid.SelectedIndexChanged += (s, e) => { imageView.GridKind = grid.SelectedIndex; imageView.Invalidate(); };
            show.Text = "显示网格"; show.Checked = true; show.Location = new Point(690, 20); show.AutoSize = true;
            show.CheckedChanged += (s, e) => { imageView.ShowGrid = show.Checked; imageView.Invalidate(); };
            var export = new Button { Text = "导出 PNG", Location = new Point(810, 15), Size = new Size(120, 34), Font = uiFont };
            export.Click += ExportPng;
            top.Controls.AddRange(new Control[] { open, title, hint, grid, show, export });
            Controls.Add(top);

            imageView.Dock = DockStyle.Fill; imageView.BackColor = Color.FromArgb(35, 40, 47);
            Controls.Add(imageView);
            status.Dock = DockStyle.Bottom; status.Height = 32; status.Text = "请打开一张照片开始预览"; status.TextAlign = ContentAlignment.MiddleLeft; status.Padding = new Padding(14, 0, 0, 0);
            status.BackColor = Color.White; Controls.Add(status);
            error.Dock = DockStyle.Bottom; error.Height = 26; error.ForeColor = Color.Red; error.Padding = new Padding(14, 0, 0, 0); Controls.Add(error);
            imageView.BringToFront(); // 修正 Dock 顺序：Fill 区域最后参与布局
            AllowDrop = true; DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) => { var files = e.Data.GetData(DataFormats.FileDrop) as string[]; if (files != null && files.Length > 0) LoadPhoto(files[0]); };
        }

        private void ButtonStyle(Button b) { b.FlatStyle = FlatStyle.System; b.Font = uiFont; }

        private void OpenPhoto(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog { Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|所有文件|*.*", Title = "选择照片" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                LoadPhoto(dlg.FileName);
            }
        }

        private void LoadPhoto(string path)
        {
            error.Text = "";
            Image next = null;
            try
            {
                using (var source = Image.FromFile(path)) next = new Bitmap(source);
                var old = photo; photo = next; imagePath = path;
                imageView.Image = photo; imageView.GridKind = grid.SelectedIndex; imageView.ShowGrid = show.Checked;
                imageView.Invalidate();
                if (old != null) old.Dispose();
                status.Text = string.Format("{0}　｜　{1} × {2} px", Path.GetFileName(path), photo.Width, photo.Height);
            }
            catch (Exception ex)
            {
                if (next != null) next.Dispose();
                error.Text = "无法打开图片：" + ex.Message;
            }
        }

        private void ExportPng(object sender, EventArgs e)
        {
            if (photo == null) { error.Text = "请先打开照片。"; return; }
            error.Text = "";
            using (var dlg = new SaveFileDialog { Filter = "PNG 图片|*.png", FileName = Path.GetFileNameWithoutExtension(imagePath) + "_grid.png", Title = "导出带网格图片" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    using (var output = new Bitmap(photo.Width, photo.Height, PixelFormat.Format32bppArgb))
                    using (var g = Graphics.FromImage(output))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImageUnscaled(photo, 0, 0, photo.Width, photo.Height);
                        g.CompositingMode = CompositingMode.SourceOver;
                        if (show.Checked) GridPainter.Draw(g, new Rectangle(0, 0, photo.Width, photo.Height), grid.SelectedIndex, Math.Max(1, photo.Width / 900));
                        output.Save(dlg.FileName, ImageFormat.Png);
                    }
                    status.Text = "已导出：" + dlg.FileName;
                }
                catch (Exception ex) { error.Text = "导出失败：" + ex.Message; }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (photo != null) photo.Dispose();
            uiFont.Dispose();
            base.OnFormClosed(e);
        }
    }

    internal sealed class ImageView : Panel
    {
        public Image Image;
        public int GridKind;
        public bool ShowGrid = true;

        public ImageView()
        {
            DoubleBuffered = true; ResizeRedraw = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackgroundImageLayout = ImageLayout.None;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics; g.Clear(BackColor);
            if (Image == null)
            {
                TextRenderer.DrawText(g, "将照片拖到此处，或点击顶部“打开照片”", Font, ClientRectangle,
                    Color.FromArgb(185, 190, 198), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            var area = ClientRectangle;
            double scale = Math.Min((double)area.Width / Image.Width, (double)area.Height / Image.Height);
            int w = Math.Max(1, (int)Math.Round(Image.Width * scale));
            int h = Math.Max(1, (int)Math.Round(Image.Height * scale));
            var target = new Rectangle((area.Width - w) / 2, (area.Height - h) / 2, w, h);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(Image, target);
            using (var shadow = new Pen(Color.FromArgb(100, Color.Black))) g.DrawRectangle(shadow, target);
            if (ShowGrid) GridPainter.Draw(g, target, GridKind, 1.5F);
        }
    }

    internal static class GridPainter
    {
        public static void Draw(Graphics g, Rectangle r, int kind, float width)
        {
            if (r.Width < 2 || r.Height < 2) return;
            using (var pen = new Pen(Color.FromArgb(220, Color.White), width))
            using (var shadow = new Pen(Color.FromArgb(120, Color.Black), width + 1.4F))
            {
                Action<float, float, float, float> line = (x1, y1, x2, y2) =>
                {
                    g.DrawLine(shadow, x1, y1, x2, y2); g.DrawLine(pen, x1, y1, x2, y2);
                };
                if (kind == 0)
                {
                    line(r.Left + r.Width / 3f, r.Top, r.Left + r.Width / 3f, r.Bottom);
                    line(r.Left + 2 * r.Width / 3f, r.Top, r.Left + 2 * r.Width / 3f, r.Bottom);
                    line(r.Left, r.Top + r.Height / 3f, r.Right, r.Top + r.Height / 3f);
                    line(r.Left, r.Top + 2 * r.Height / 3f, r.Right, r.Top + 2 * r.Height / 3f);
                }
                else if (kind == 1)
                {
                    line(r.Left + r.Width * 0.382f, r.Top, r.Left + r.Width * 0.382f, r.Bottom);
                    line(r.Left + r.Width * 0.618f, r.Top, r.Left + r.Width * 0.618f, r.Bottom);
                    line(r.Left, r.Top + r.Height * 0.382f, r.Right, r.Top + r.Height * 0.382f);
                    line(r.Left, r.Top + r.Height * 0.618f, r.Right, r.Top + r.Height * 0.618f);
                }
                else if (kind == 2)
                {
                    line(r.Left + r.Width / 2f, r.Top, r.Left + r.Width / 2f, r.Bottom);
                    line(r.Left, r.Top + r.Height / 2f, r.Right, r.Top + r.Height / 2f);
                    float size = Math.Min(r.Width, r.Height) * 0.035f;
                    line(r.Left + r.Width / 2f - size, r.Top + r.Height / 2f, r.Left + r.Width / 2f + size, r.Top + r.Height / 2f);
                    line(r.Left + r.Width / 2f, r.Top + r.Height / 2f - size, r.Left + r.Width / 2f, r.Top + r.Height / 2f + size);
                }
                else
                {
                    line(r.Left, r.Top, r.Right, r.Bottom); line(r.Right, r.Top, r.Left, r.Bottom);
                }
            }
        }
    }
}
