using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class MainForm : Form
{
    static readonly string[] Exts = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".tif" };

    readonly ListView _list;
    readonly ImageList _icons;
    readonly Panel _preview;
    readonly PictureBox _pic;
    readonly TextBox _txtGap;
    readonly RadioButton _rbH, _rbV;
    readonly CheckBox _chkUniform;
    readonly ComboBox _cmbFormat;
    readonly Button _btnBg;
    readonly Label _lblCount, _lblInfo;

    Color _bg = Color.White;
    Bitmap _result; // 当前预览结果

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "图片拼接器";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1160, 700);
        MinimumSize = new Size(900, 560);

        // 左侧：图片列表
        var left = new Panel { Dock = DockStyle.Left, Width = 400 };
        var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8, 8, 0, 0) };
        btns.Controls.Add(MakeBtn("添加图片", (s, e) => AddDialog()));
        btns.Controls.Add(MakeBtn("移除选中", (s, e) => RemoveSelected()));
        btns.Controls.Add(MakeBtn("上移", (s, e) => MoveSelected(-1)));
        btns.Controls.Add(MakeBtn("下移", (s, e) => MoveSelected(1)));
        btns.Controls.Add(MakeBtn("清空", (s, e) => ClearAll()));
        _icons = new ImageList { ImageSize = new Size(96, 96), ColorDepth = ColorDepth.Depth32Bit };
        _list = new ListView { Dock = DockStyle.Fill, View = View.LargeIcon, LargeImageList = _icons, MultiSelect = true, HideSelection = false };
        _list.ItemSelectionChanged += (s, e) => { };
        left.Controls.Add(_list);
        left.Controls.Add(btns);

        // 右上：拼接选项
        var opts = new Panel { Dock = DockStyle.Top, Height = 158 };
        _rbH = new RadioButton { Text = "横向（并排）", Location = new Point(12, 16), AutoSize = true, Checked = true };
        _rbV = new RadioButton { Text = "纵向（堆叠）", Location = new Point(120, 16), AutoSize = true };
        _chkUniform = new CheckBox { Text = "统一尺寸（横向统一高度，纵向统一宽度，等比缩放）", Location = new Point(12, 44), AutoSize = true };
        opts.Controls.Add(_rbH);
        opts.Controls.Add(_rbV);
        opts.Controls.Add(_chkUniform);
        opts.Controls.Add(new Label { Text = "间隙(px)：", Location = new Point(12, 78), AutoSize = true });
        _txtGap = new TextBox { Location = new Point(78, 74), Width = 55, Text = "0" };
        opts.Controls.Add(_txtGap);
        _btnBg = new Button { Text = "背景色", Location = new Point(150, 72), Size = new Size(80, 26), BackColor = Color.White };
        _btnBg.Click += (s, e) => PickBg();
        opts.Controls.Add(_btnBg);
        opts.Controls.Add(new Label { Text = "输出格式：", Location = new Point(250, 78), AutoSize = true });
        _cmbFormat = new ComboBox { Location = new Point(322, 74), Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFormat.Items.AddRange(new object[] { "png", "jpg" });
        _cmbFormat.SelectedIndex = 0;
        opts.Controls.Add(_cmbFormat);
        var btnPreview = new Button { Text = "预览", Location = new Point(12, 110), Size = new Size(110, 32) };
        btnPreview.Click += (s, e) => DoPreview();
        opts.Controls.Add(btnPreview);
        var btnSave = new Button { Text = "保存为...", Location = new Point(132, 110), Size = new Size(110, 32) };
        btnSave.Click += (s, e) => DoSave();
        opts.Controls.Add(btnSave);
        _lblCount = new Label { Text = "已添加 0 张", Location = new Point(260, 118), AutoSize = true, ForeColor = Color.Gray };
        opts.Controls.Add(_lblCount);

        // 右下：预览区
        _preview = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(40, 40, 46) };
        _pic = new PictureBox { SizeMode = PictureBoxSizeMode.StretchImage };
        _preview.Controls.Add(_pic);
        _lblInfo = new Label
        {
            Text = "",
            BackColor = Color.FromArgb(40, 40, 46),
            ForeColor = Color.Gainsboro,
            AutoSize = true,
            Location = new Point(8, 8)
        };
        _preview.Controls.Add(_lblInfo);
        _lblInfo.BringToFront();

        Controls.Add(_preview);
        Controls.Add(opts);
        Controls.Add(left);

        AllowDrop = true;
        DragEnter += Form_DragEnter;
        DragDrop += Form_DragDrop;
        _list.AllowDrop = true;
        _list.DragEnter += Form_DragEnter;
        _list.DragDrop += Form_DragDrop;
        _preview.AllowDrop = true;
        _preview.DragEnter += Form_DragEnter;
        _preview.DragDrop += Form_DragDrop;
        FormClosing += (s, e) => { if (_result != null) _result.Dispose(); };
    }

    Button MakeBtn(string text, EventHandler onClick)
    {
        var b = new Button { Text = text, AutoSize = true };
        b.Click += onClick;
        return b;
    }

    // ---------- 添加 / 列表操作 ----------

    void AddDialog()
    {
        using (var dlg = new OpenFileDialog { Title = "添加图片", Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.tif", Multiselect = true })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) AddFiles(dlg.FileNames);
        }
    }

    void AddFiles(string[] paths)
    {
        var errs = new List<string>();
        int added = 0;
        foreach (var p in paths)
        {
            if (!File.Exists(p)) continue;
            if (!Exts.Contains(Path.GetExtension(p).ToLowerInvariant())) { errs.Add(Path.GetFileName(p) + "：不支持的格式"); continue; }
            try
            {
                var thumb = MakeThumb(p);
                string key = Guid.NewGuid().ToString();
                _icons.Images.Add(key, thumb);
                _list.Items.Add(new ListViewItem(Path.GetFileName(p)) { Tag = p, ImageKey = key });
                added++;
            }
            catch (Exception ex)
            {
                errs.Add(Path.GetFileName(p) + "：" + ex.Message);
            }
        }
        UpdateCount();
        if (errs.Count > 0)
            MessageBox.Show("部分文件未添加：\r\n" + string.Join("\r\n", errs.Take(8).ToArray()), "图片拼接器",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // 缩略图：等比缩到 96×96 盒内居中
    Bitmap MakeThumb(string path)
    {
        using (var img = LoadBitmap(path))
        {
            double k = Math.Min(96.0 / img.Width, 96.0 / img.Height);
            int w = Math.Max(1, (int)Math.Round(img.Width * k));
            int h = Math.Max(1, (int)Math.Round(img.Height * k));
            var t = new Bitmap(96, 96);
            using (var g = Graphics.FromImage(t))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, (96 - w) / 2, (96 - h) / 2, w, h);
            }
            return t;
        }
    }

    void RemoveSelected()
    {
        foreach (ListViewItem it in _list.SelectedItems)
        {
            _icons.Images.RemoveByKey(it.ImageKey);
            it.Remove();
        }
        UpdateCount();
    }

    void MoveSelected(int delta)
    {
        var sel = _list.SelectedItems.Cast<ListViewItem>().OrderBy(i => i.Index).ToList();
        if (sel.Count == 0) return;
        // 逐项移动（多选按当前顺序整体平移）
        if (delta < 0)
        {
            foreach (var it in sel)
            {
                int idx = it.Index;
                if (idx > 0) { _list.Items.RemoveAt(idx); _list.Items.Insert(idx - 1, it); it.Selected = true; }
            }
        }
        else
        {
            for (int j = sel.Count - 1; j >= 0; j--)
            {
                var it = sel[j];
                int idx = it.Index;
                if (idx < _list.Items.Count - 1) { _list.Items.RemoveAt(idx); _list.Items.Insert(idx + 1, it); it.Selected = true; }
            }
        }
    }

    void ClearAll()
    {
        _list.Items.Clear();
        _icons.Images.Clear();
        UpdateCount();
    }

    void UpdateCount()
    {
        _lblCount.Text = "已添加 " + _list.Items.Count + " 张";
    }

    void PickBg()
    {
        using (var dlg = new ColorDialog { FullOpen = true, Color = _bg })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _bg = dlg.Color;
                _btnBg.BackColor = _bg;
            }
        }
    }

    void Form_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
    }

    void Form_DragDrop(object sender, DragEventArgs e)
    {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files != null && files.Length > 0) AddFiles(files);
    }

    // ---------- 拼接 ----------

    void DoPreview()
    {
        if (_list.Items.Count < 2)
        {
            MessageBox.Show("请先添加至少两张图片。", "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        int gap = ParseInt(_txtGap.Text);
        if (gap < 0 || gap > 5000)
        {
            MessageBox.Show("间隙需为 0-5000 的整数（像素）。", "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var paths = _list.Items.Cast<ListViewItem>().Select(i => (string)i.Tag).ToList();
        UseWaitCursor = true;
        try
        {
            var bmp = Merge(paths, _rbH.Checked, _chkUniform.Checked, gap, _bg);
            var old = _result;
            _result = bmp;
            _pic.Image = bmp;
            FitPreview();
            if (old != null) old.Dispose();
            _lblInfo.Text = "预览：" + bmp.Width + "×" + bmp.Height + " px";
        }
        catch (Exception ex)
        {
            MessageBox.Show("拼接失败：\r\n" + ex.Message, "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    // 核心拼接：先读尺寸算布局，再逐张绘制
    static Bitmap Merge(List<string> paths, bool horizontal, bool uniform, int gap, Color bg)
    {
        var sizes = new List<Size>();
        foreach (var p in paths)
        {
            using (var img = LoadBitmap(p)) sizes.Add(new Size(img.Width, img.Height));
        }
        int n = sizes.Count;
        if (n == 0) throw new Exception("没有可拼接的图片。");

        var draw = new List<Size>(n);
        int W, H;
        if (horizontal)
        {
            int targetH = uniform ? sizes.Max(s => s.Height) : 0;
            foreach (var s in sizes)
            {
                if (uniform)
                {
                    double k = (double)targetH / s.Height;
                    draw.Add(new Size(Math.Max(1, (int)Math.Round(s.Width * k)), targetH));
                }
                else draw.Add(s);
            }
            W = draw.Sum(s => s.Width) + gap * (n - 1);
            H = uniform ? targetH : sizes.Max(s => s.Height);
        }
        else
        {
            int targetW = uniform ? sizes.Max(s => s.Width) : 0;
            foreach (var s in sizes)
            {
                if (uniform)
                {
                    double k = (double)targetW / s.Width;
                    draw.Add(new Size(targetW, Math.Max(1, (int)Math.Round(s.Height * k))));
                }
                else draw.Add(s);
            }
            W = uniform ? targetW : sizes.Max(s => s.Width);
            H = draw.Sum(s => s.Height) + gap * (n - 1);
        }
        if (W > 20000 || H > 20000)
            throw new Exception("拼接结果尺寸为 " + W + "×" + H + "，超过 20000px 上限，请减少图片数量或分批处理。");
        if ((long)W * H > 150000000L)
            throw new Exception("拼接结果过大（约 " + ((long)W * H * 4 / 1048576) + "MB 内存），请分批处理。");

        var bmp = new Bitmap(Math.Max(1, W), Math.Max(1, H), PixelFormat.Format32bppArgb);
        try
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(bg);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                int pos = 0;
                for (int i = 0; i < n; i++)
                {
                    var ds = draw[i];
                    int x, y;
                    if (horizontal) { x = pos; y = (bmp.Height - ds.Height) / 2; pos += ds.Width + gap; }
                    else { x = (bmp.Width - ds.Width) / 2; y = pos; pos += ds.Height + gap; }
                    using (var img = LoadBitmap(paths[i]))
                        g.DrawImage(img, new Rectangle(x, y, ds.Width, ds.Height));
                }
            }
            return bmp;
        }
        catch
        {
            bmp.Dispose();
            throw;
        }
    }

    void FitPreview()
    {
        if (_result == null) return;
        double k = Math.Min(Math.Min((_preview.ClientSize.Width - 16.0) / _result.Width, (_preview.ClientSize.Height - 16.0) / _result.Height), 1.0);
        if (k <= 0) k = 1;
        _pic.Size = Size.Round(new SizeF((float)(_result.Width * k), (float)(_result.Height * k)));
        _pic.Location = new Point(
            Math.Max(0, (_preview.ClientSize.Width - _pic.Width) / 2),
            Math.Max(0, (_preview.ClientSize.Height - _pic.Height) / 2));
    }

    void DoSave()
    {
        if (_result == null)
        {
            MessageBox.Show("请先点击「预览」生成拼接结果。", "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        bool isPng = _cmbFormat.SelectedIndex == 0;
        using (var dlg = new SaveFileDialog
        {
            Title = "保存拼接结果",
            Filter = isPng ? "PNG|*.png" : "JPEG|*.jpg;*.jpeg",
            FileName = "merged." + (isPng ? "png" : "jpg")
        })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                if (isPng) _result.Save(dlg.FileName, ImageFormat.Png);
                else SaveJpeg(_result, dlg.FileName, 90L);
                MessageBox.Show("已保存：" + dlg.FileName, "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：\r\n" + ex.Message, "图片拼接器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // ---------- 辅助 ----------

    static int ParseInt(string s)
    {
        int v;
        int.TryParse(s.Trim(), out v);
        return v;
    }

    static Bitmap LoadBitmap(string path)
    {
        // 先读入内存再解码，避免锁定源文件；内存流由 Bitmap 内部持有，随 Bitmap 一起释放
        return new Bitmap(new MemoryStream(File.ReadAllBytes(path)));
    }

    static void SaveJpeg(Image img, string path, long quality)
    {
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using (var ep = new EncoderParameters(1))
        {
            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
            img.Save(path, codec, ep);
        }
    }
}
