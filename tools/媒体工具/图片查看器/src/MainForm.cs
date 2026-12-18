using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class MainForm : Form
{
    static readonly string[] Exts = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".tif" };

    readonly Panel _canvas;
    readonly PictureBox _box;
    readonly ToolStrip _toolbar;
    readonly StatusStrip _status;
    readonly ToolStripStatusLabel _lblFile, _lblDim, _lblBytes, _lblZoom;
    readonly ToolStripButton _btnAnim;

    Image _image;   // 当前图像（内存流解码，不锁定源文件）
    Stream _stream; // 与图像同生命周期的内存流
    string _path;
    List<string> _files = new List<string>();
    int _index = -1;
    double _zoom = 1.0;
    bool _playing, _animEnabled, _fullScreen, _panning;
    FormBorderStyle _prevBorder;
    FormWindowState _prevState;
    Point _panStartMouse, _panStartOrigin;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "图片查看器";
        Font = new Font("Microsoft YaHei UI", 9F);
        Size = new Size(1080, 720);
        MinimumSize = new Size(560, 380);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _canvas = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(40, 40, 46), AllowDrop = true };
        _box = new PictureBox { SizeMode = PictureBoxSizeMode.StretchImage, AllowDrop = true };
        _box.Paint += Box_Paint;
        _box.MouseDown += Box_MouseDown;
        _box.MouseMove += Box_MouseMove;
        _box.MouseUp += Box_MouseUp;
        _box.MouseDoubleClick += (s, e) => ToggleFullScreen();
        _box.MouseEnter += (s, e) => _canvas.Focus();
        _canvas.MouseEnter += (s, e) => _canvas.Focus();
        _canvas.MouseWheel += Wheel;
        _box.MouseWheel += Wheel;
        _canvas.Resize += (s, e) => { if (_image != null && FullyVisible()) CenterImage(); };
        _canvas.Controls.Add(_box);
        _canvas.DragEnter += Form_DragEnter;
        _canvas.DragDrop += Form_DragDrop;
        _box.DragEnter += Form_DragEnter;
        _box.DragDrop += Form_DragDrop;

        _toolbar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden, Font = Font };
        var items = new List<ToolStripItem>
        {
            Btn("打开", (s, e) => OpenFileDlg()),
            Btn("打开文件夹", (s, e) => OpenFolderDlg()),
            new ToolStripSeparator(),
            Btn("上一张", (s, e) => Nav(-1)),
            Btn("下一张", (s, e) => Nav(1)),
            new ToolStripSeparator(),
            Btn("缩小", (s, e) => ZoomAt(ViewportCenter(), 0.8)),
            Btn("放大", (s, e) => ZoomAt(ViewportCenter(), 1.25)),
            Btn("适应窗口", (s, e) => FitWindow()),
            Btn("实际大小", (s, e) => SetZoomPlain(1.0)),
            new ToolStripSeparator(),
            Btn("左转90°", (s, e) => Rotate(false)),
            Btn("右转90°", (s, e) => Rotate(true)),
        };
        _btnAnim = Btn("暂停动画", (s, e) => ToggleAnim());
        _btnAnim.Enabled = false;
        items.Add(_btnAnim);
        items.Add(new ToolStripSeparator());
        items.Add(Btn("全屏", (s, e) => ToggleFullScreen()));
        _toolbar.Items.AddRange(items.ToArray());

        _status = new StatusStrip { Dock = DockStyle.Bottom, Font = Font };
        _lblFile = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, Text = "未打开图片" };
        _lblDim = new ToolStripStatusLabel();
        _lblBytes = new ToolStripStatusLabel();
        _lblZoom = new ToolStripStatusLabel();
        _status.Items.AddRange(new ToolStripItem[] { _lblFile, _lblDim, _lblBytes, _lblZoom });

        Controls.Add(_canvas);
        Controls.Add(_toolbar);
        Controls.Add(_status);

        AllowDrop = true;
        DragEnter += Form_DragEnter;
        DragDrop += Form_DragDrop;
        KeyDown += Form_KeyDown;
        FormClosing += (s, e) => Cleanup();
        Shown += (s, e) => _canvas.Focus();
    }

    ToolStripButton Btn(string text, EventHandler onClick)
    {
        var b = new ToolStripButton { Text = text, DisplayStyle = ToolStripItemDisplayStyle.Text };
        b.Click += onClick;
        return b;
    }

    // ---------- 打开与浏览 ----------

    void OpenFileDlg()
    {
        using (var dlg = new OpenFileDialog { Title = "打开图片", Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.tif|所有文件|*.*" })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadFile(dlg.FileName);
        }
    }

    void OpenFolderDlg()
    {
        using (var dlg = new FolderBrowserDialog { Description = "选择要浏览的图片文件夹" })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            var list = new List<string>();
            try
            {
                list.AddRange(Directory.GetFiles(dlg.SelectedPath)
                    .Where(f => IsSupported(f))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取文件夹失败：" + ex.Message, "图片查看器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (list.Count == 0)
            {
                MessageBox.Show("文件夹中没有支持的图片（png/jpg/jpeg/bmp/gif/ico/tif）。", "图片查看器",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _files = list;
            _index = 0;
            LoadFile(_files[0]);
        }
    }

    static bool IsSupported(string f)
    {
        return Exts.Contains(Path.GetExtension(f).ToLowerInvariant());
    }

    void LoadFile(string path)
    {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (Exception ex)
        {
            MessageBox.Show("无法读取文件：\r\n" + ex.Message, "图片查看器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Image img = null;
        MemoryStream ms = null;
        try
        {
            ms = new MemoryStream(bytes);
            img = Image.FromStream(ms);
        }
        catch (Exception ex)
        {
            if (img != null) img.Dispose();
            if (ms != null) ms.Dispose();
            MessageBox.Show("无法解码图片：\r\n" + ex.Message, "图片查看器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Cleanup();
        _image = img;
        _stream = ms;
        _path = path;
        _box.Image = img;
        EnsureList(path);
        bool anim = false;
        try { anim = ImageAnimator.CanAnimate(img); } catch { }
        _animEnabled = anim;
        _btnAnim.Enabled = anim;
        _btnAnim.Text = anim ? "暂停动画" : "播放动画";
        if (anim) StartAnim();
        FitWindow();
    }

    void EnsureList(string path)
    {
        int idx = _files.FindIndex(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0) { _index = idx; return; }
        var list = new List<string>();
        try
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                list.AddRange(Directory.GetFiles(dir).Where(IsSupported).OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
        }
        catch { }
        if (!list.Any(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase))) list.Insert(0, path);
        _files = list;
        _index = _files.FindIndex(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
    }

    void Nav(int delta)
    {
        if (_files.Count == 0) return;
        _index = ((_index + delta) % _files.Count + _files.Count) % _files.Count;
        LoadFile(_files[_index]);
    }

    void Form_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
    }

    void Form_DragDrop(object sender, DragEventArgs e)
    {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files == null || files.Length == 0) return;
        foreach (var f in files)
        {
            if (File.Exists(f) && IsSupported(f)) { LoadFile(f); return; }
        }
        MessageBox.Show("拖入的文件不是支持的图片格式（png/jpg/jpeg/bmp/gif/ico/tif）。", "图片查看器",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ---------- 缩放 / 平移 ----------

    Point ViewportCenter() { return new Point(_canvas.ClientSize.Width / 2, _canvas.ClientSize.Height / 2); }

    void Wheel(object sender, MouseEventArgs e)
    {
        if (_image == null) return;
        var c = (Control)sender;
        Point p = _canvas.PointToClient(c.PointToScreen(e.Location));
        ZoomAt(p, e.Delta > 0 ? 1.25 : 0.8);
        var h = e as HandledMouseEventArgs;
        if (h != null) h.Handled = true; // 阻止面板继续滚动
    }

    void ZoomAt(Point cursor, double factor)
    {
        if (_image == null) return;
        double old = _zoom;
        double z = Math.Max(0.1, Math.Min(8.0, old * factor));
        if (Math.Abs(z - old) < 0.0001) return;
        // 以光标位置为中心缩放：保持光标下的图像点不动
        double ix = cursor.X - _box.Left;
        double iy = cursor.Y - _box.Top;
        double k = z / old;
        _zoom = z;
        _box.Size = ScaledSize();
        _box.Location = new Point((int)Math.Round(cursor.X - ix * k), (int)Math.Round(cursor.Y - iy * k));
        UpdateStatus();
    }

    void SetZoomPlain(double z)
    {
        if (_image == null) return;
        _zoom = Math.Max(0.1, Math.Min(8.0, z));
        _box.Size = ScaledSize();
        CenterImage();
        UpdateStatus();
    }

    void FitWindow()
    {
        if (_image == null) return;
        double zx = (_canvas.ClientSize.Width - 16.0) / _image.Width;
        double zy = (_canvas.ClientSize.Height - 16.0) / _image.Height;
        double z = Math.Min(zx, zy);
        if (z > 1.0) z = 1.0; // 适应窗口不放大超过原尺寸
        SetZoomPlain(z);
    }

    Size ScaledSize()
    {
        return Size.Round(new SizeF((float)(_image.Width * _zoom), (float)(_image.Height * _zoom)));
    }

    void CenterImage()
    {
        int x = Math.Max(0, (_canvas.ClientSize.Width - _box.Width) / 2);
        int y = Math.Max(0, (_canvas.ClientSize.Height - _box.Height) / 2);
        _box.Location = new Point(x, y);
    }

    bool FullyVisible()
    {
        return _box.Width <= _canvas.ClientSize.Width && _box.Height <= _canvas.ClientSize.Height;
    }

    void Box_Paint(object sender, PaintEventArgs e)
    {
        // PictureBox 先触发 Paint 再绘制图像，此处设置的插值模式对缩放绘制生效
        e.Graphics.InterpolationMode = _zoom >= 1.0 ? InterpolationMode.HighQualityBilinear : InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    void Box_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _panning = true;
            _panStartMouse = Control.MousePosition;
            _panStartOrigin = _box.Location;
            _box.Capture = true;
        }
    }

    void Box_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_panning) return;
        Point cur = Control.MousePosition;
        _box.Location = new Point(_panStartOrigin.X + cur.X - _panStartMouse.X,
                                  _panStartOrigin.Y + cur.Y - _panStartMouse.Y);
    }

    void Box_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _panning) { _panning = false; _box.Capture = false; }
    }

    // ---------- 旋转 / 动画 ----------

    void Rotate(bool clockwise)
    {
        if (_image == null) return;
        StopAnim();
        try
        {
            if (ImageAnimator.CanAnimate(_image))
            {
                // 动图旋转会破坏帧序列，转为当前帧的静态图
                ImageAnimator.UpdateFrames(_image);
                var snap = new Bitmap(_image.Width, _image.Height);
                using (var g = Graphics.FromImage(snap))
                    g.DrawImage(_image, 0, 0, _image.Width, _image.Height);
                var oldImg = _image;
                var oldStream = _stream;
                _image = snap;
                _stream = null;
                _box.Image = snap;
                _animEnabled = false;
                _btnAnim.Enabled = false;
                _btnAnim.Text = "播放动画";
                oldImg.Dispose();
                if (oldStream != null) oldStream.Dispose();
            }
            _image.RotateFlip(clockwise ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
            _box.Size = ScaledSize();
            CenterImage();
            UpdateStatus();
            _box.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show("旋转失败：" + ex.Message, "图片查看器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void StartAnim()
    {
        if (_image == null) return;
        try { ImageAnimator.Animate(_image, OnFrameChanged); _playing = true; } catch { }
    }

    void StopAnim()
    {
        if (_playing && _image != null) { try { ImageAnimator.StopAnimate(_image, OnFrameChanged); } catch { } }
        _playing = false;
    }

    void ToggleAnim()
    {
        if (_image == null || !_animEnabled) return;
        if (_playing) { StopAnim(); _btnAnim.Text = "播放动画"; }
        else { StartAnim(); _btnAnim.Text = "暂停动画"; }
    }

    void OnFrameChanged(object sender, EventArgs e)
    {
        // ImageAnimator 回调来自后台线程，切回 UI 线程推进帧
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) BeginInvoke((Action)FrameTick);
            else FrameTick();
        }
        catch { }
    }

    void FrameTick()
    {
        if (IsDisposed || _image == null || !_playing) return;
        ImageAnimator.UpdateFrames(_image);
        _box.Invalidate();
    }

    // ---------- 全屏 / 快捷键 ----------

    void ToggleFullScreen()
    {
        if (!_fullScreen)
        {
            _prevBorder = FormBorderStyle;
            _prevState = WindowState;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            _fullScreen = true;
        }
        else
        {
            FormBorderStyle = _prevBorder;
            WindowState = _prevState == FormWindowState.Maximized ? FormWindowState.Normal : _prevState;
            _fullScreen = false;
        }
    }

    void Form_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Escape: if (_fullScreen) ToggleFullScreen(); break;
            case Keys.F11: ToggleFullScreen(); break;
            case Keys.Left: Nav(-1); break;
            case Keys.Right: Nav(1); break;
            case Keys.Oemplus: case Keys.Add: ZoomAt(ViewportCenter(), 1.25); break;
            case Keys.OemMinus: case Keys.Subtract: ZoomAt(ViewportCenter(), 0.8); break;
            case Keys.Space: if (_btnAnim.Enabled) ToggleAnim(); break;
            case Keys.D0: if (e.Control) SetZoomPlain(1.0); break;
        }
    }

    // ---------- 状态栏 / 释放 ----------

    void UpdateStatus()
    {
        _lblFile.Text = _path == null ? "未打开图片" : Path.GetFileName(_path);
        _lblDim.Text = _image == null ? "" : _image.Width + "×" + _image.Height + " px";
        long len = -1;
        if (_path != null) { try { len = new FileInfo(_path).Length; } catch { } }
        _lblBytes.Text = len >= 0 ? FormatSize(len) : "";
        _lblZoom.Text = _image == null ? "" : Math.Round(_zoom * 100) + "%";
    }

    static string FormatSize(long b)
    {
        if (b < 1024) return b + " B";
        if (b < 1024 * 1024) return (b / 1024.0).ToString("F1") + " KB";
        return (b / 1048576.0).ToString("F2") + " MB";
    }

    void Cleanup()
    {
        StopAnim();
        _box.Image = null;
        if (_image != null) { _image.Dispose(); _image = null; }
        if (_stream != null) { _stream.Dispose(); _stream = null; }
    }
}
