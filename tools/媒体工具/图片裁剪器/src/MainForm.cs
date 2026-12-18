using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

class MainForm : Form
{
    readonly CropCanvas _canvas;
    Image _img;
    Stream _stream;
    string _path;

    TextBox _txtX, _txtY, _txtW, _txtH, _txtBatchDir, _txtBatchExts, _txtCropOut;
    Label _lblSel, _lblStats;
    CheckBox _chkRecurse, _chkTopLeft;
    Button _btnBatchRun, _btnBatchStop;
    ProgressBar _prog;
    ListBox _lstFail;

    CancellationTokenSource _cts;
    bool _running;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "图片裁剪器";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1150, 740);
        MinimumSize = new Size(980, 660);

        _canvas = new CropCanvas { Dock = DockStyle.Fill };
        _canvas.SelChanged += UpdateSelUi;

        var right = new Panel { Dock = DockStyle.Right, Width = 322 };
        BuildRightPanel(right);

        Controls.Add(_canvas);
        Controls.Add(right);

        AllowDrop = true;
        _canvas.AllowDrop = true;
        DragEnter += Form_DragEnter;
        DragDrop += Form_DragDrop;
        _canvas.DragEnter += Form_DragEnter;
        _canvas.DragDrop += Form_DragDrop;
        FormClosing += (s, e) => { if (_cts != null) _cts.Cancel(); DisposeCurrent(); };
    }

    void BuildRightPanel(Panel root)
    {
        // 打开
        var gOpen = new GroupBox { Text = "图片", Location = new Point(8, 8), Size = new Size(302, 62) };
        var btnOpen = new Button { Text = "打开图片...", Location = new Point(12, 22), Size = new Size(110, 28) };
        btnOpen.Click += (s, e) => OpenImageDlg();
        gOpen.Controls.Add(btnOpen);
        gOpen.Controls.Add(new Label { Text = "也可直接拖入文件", Location = new Point(134, 28), AutoSize = true, ForeColor = Color.Gray });

        // 选区
        var gSel = new GroupBox { Text = "选区（图像像素）", Location = new Point(8, 76), Size = new Size(302, 152) };
        gSel.Controls.Add(new Label { Text = "X", Location = new Point(14, 29), AutoSize = true });
        _txtX = new TextBox { Location = new Point(32, 25), Width = 60, Text = "0" };
        gSel.Controls.Add(_txtX);
        gSel.Controls.Add(new Label { Text = "Y", Location = new Point(104, 29), AutoSize = true });
        _txtY = new TextBox { Location = new Point(122, 25), Width = 60, Text = "0" };
        gSel.Controls.Add(_txtY);
        var btnApply = new Button { Text = "应用", Location = new Point(196, 24), Size = new Size(94, 26) };
        btnApply.Click += (s, e) => ApplySel();
        gSel.Controls.Add(btnApply);

        gSel.Controls.Add(new Label { Text = "宽", Location = new Point(14, 61), AutoSize = true });
        _txtW = new TextBox { Location = new Point(32, 57), Width = 60, Text = "0" };
        gSel.Controls.Add(_txtW);
        gSel.Controls.Add(new Label { Text = "高", Location = new Point(104, 61), AutoSize = true });
        _txtH = new TextBox { Location = new Point(122, 57), Width = 60, Text = "0" };
        gSel.Controls.Add(_txtH);
        var btnAll = new Button { Text = "全选", Location = new Point(14, 90), Size = new Size(86, 26) };
        btnAll.Click += (s, e) => { if (_img != null) { _canvas.Sel = new Rectangle(0, 0, _img.Width, _img.Height); _canvas.Invalidate(); UpdateSelUi(); } };
        gSel.Controls.Add(btnAll);
        var btnReset = new Button { Text = "重置选区", Location = new Point(110, 90), Size = new Size(86, 26) };
        btnReset.Click += (s, e) => { _canvas.Sel = Rectangle.Empty; _canvas.Invalidate(); UpdateSelUi(); };
        gSel.Controls.Add(btnReset);
        _lblSel = new Label { Location = new Point(14, 124), Size = new Size(276, 20), Text = "选区：无", ForeColor = Color.Gray };
        gSel.Controls.Add(_lblSel);

        // 保存
        var gSave = new GroupBox { Text = "单张裁剪", Location = new Point(8, 234), Size = new Size(302, 62) };
        var btnCropSave = new Button { Text = "裁剪并另存...", Location = new Point(12, 22), Size = new Size(278, 30) };
        btnCropSave.Click += (s, e) => CropSave();
        gSave.Controls.Add(btnCropSave);

        // 批量
        var gBatch = new GroupBox { Text = "批量裁剪（按当前选区比例）", Location = new Point(8, 302), Size = new Size(302, 428) };
        gBatch.Controls.Add(new Label { Text = "目录：", Location = new Point(12, 24), AutoSize = true });
        _txtBatchDir = new TextBox { Location = new Point(12, 44), Width = 208 };
        gBatch.Controls.Add(_txtBatchDir);
        var btnBrowse = new Button { Text = "浏览", Location = new Point(228, 42), Size = new Size(62, 25) };
        btnBrowse.Click += (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog { Description = "选择图片文件夹" })
                if (dlg.ShowDialog(this) == DialogResult.OK) _txtBatchDir.Text = dlg.SelectedPath;
        };
        gBatch.Controls.Add(btnBrowse);

        _chkRecurse = new CheckBox { Text = "包含子文件夹", Location = new Point(12, 76), AutoSize = true };
        gBatch.Controls.Add(_chkRecurse);
        _chkTopLeft = new CheckBox { Text = "左上对齐（默认中心）", Location = new Point(140, 76), AutoSize = true };
        gBatch.Controls.Add(_chkTopLeft);

        gBatch.Controls.Add(new Label { Text = "扩展名：", Location = new Point(12, 104), AutoSize = true });
        _txtBatchExts = new TextBox { Location = new Point(12, 122), Width = 278, Text = "png;jpg;jpeg;bmp" };
        gBatch.Controls.Add(_txtBatchExts);
        gBatch.Controls.Add(new Label { Text = "输出子目录：", Location = new Point(12, 152), AutoSize = true });
        _txtCropOut = new TextBox { Location = new Point(12, 170), Width = 150, Text = "cropped" };
        gBatch.Controls.Add(_txtCropOut);

        _btnBatchRun = new Button { Text = "批量裁剪", Location = new Point(12, 206), Size = new Size(120, 30) };
        _btnBatchRun.Click += (s, e) => StartBatch();
        gBatch.Controls.Add(_btnBatchRun);
        _btnBatchStop = new Button { Text = "取消", Location = new Point(142, 206), Size = new Size(80, 30), Enabled = false };
        _btnBatchStop.Click += (s, e) => { if (_cts != null) _cts.Cancel(); };
        gBatch.Controls.Add(_btnBatchStop);
        _prog = new ProgressBar { Location = new Point(12, 244), Size = new Size(278, 20) };
        gBatch.Controls.Add(_prog);
        _lblStats = new Label { Location = new Point(12, 268), Size = new Size(278, 20), Text = "成功 0 / 跳过 0 / 失败 0" };
        gBatch.Controls.Add(_lblStats);
        gBatch.Controls.Add(new Label { Text = "失败清单：", Location = new Point(12, 292), AutoSize = true, ForeColor = Color.Gray });
        _lstFail = new ListBox { Location = new Point(12, 310), Size = new Size(278, 106), IntegralHeight = false };
        gBatch.Controls.Add(_lstFail);

        root.Controls.AddRange(new Control[] { gOpen, gSel, gSave, gBatch });
    }

    // ---------- 打开图片 ----------

    void OpenImageDlg()
    {
        using (var dlg = new OpenFileDialog { Title = "打开图片", Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.tif|所有文件|*.*" })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadImage(dlg.FileName);
        }
    }

    void LoadImage(string path)
    {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (Exception ex)
        {
            MessageBox.Show("无法读取文件：\r\n" + ex.Message, "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Bitmap img = null;
        MemoryStream ms = null;
        try
        {
            ms = new MemoryStream(bytes);
            img = new Bitmap(ms);
        }
        catch (Exception ex)
        {
            if (img != null) img.Dispose();
            if (ms != null) ms.Dispose();
            MessageBox.Show("无法解码图片：\r\n" + ex.Message, "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DisposeCurrent();
        _img = img;
        _stream = ms;
        _path = path;
        _canvas.Img = img;
        _canvas.FitImage();
        Text = "图片裁剪器 - " + Path.GetFileName(path);
    }

    void DisposeCurrent()
    {
        _canvas.Img = null;
        if (_img != null) { _img.Dispose(); _img = null; }
        if (_stream != null) { _stream.Dispose(); _stream = null; }
        _path = null;
    }

    void Form_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
    }

    void Form_DragDrop(object sender, DragEventArgs e)
    {
        var files = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (files == null || files.Length == 0) return;
        string[] exts = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".tif" };
        foreach (var f in files)
        {
            if (File.Exists(f) && exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
            {
                LoadImage(f);
                return;
            }
        }
        MessageBox.Show("拖入的文件不是支持的图片格式。", "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ---------- 选区 ----------

    void UpdateSelUi()
    {
        if (_canvas.HasSel)
        {
            var s = _canvas.Sel;
            _lblSel.Text = "x:" + s.X + "  y:" + s.Y + "  宽:" + s.Width + "  高:" + s.Height;
            if (!_txtX.Focused) _txtX.Text = s.X.ToString();
            if (!_txtY.Focused) _txtY.Text = s.Y.ToString();
            if (!_txtW.Focused) _txtW.Text = s.Width.ToString();
            if (!_txtH.Focused) _txtH.Text = s.Height.ToString();
        }
        else
        {
            _lblSel.Text = "选区：无";
        }
    }

    static int Parse(string s)
    {
        int v;
        int.TryParse(s.Trim(), out v);
        return v;
    }

    void ApplySel()
    {
        if (_img == null) return;
        int x = Math.Max(0, Math.Min(Parse(_txtX.Text), _img.Width - 1));
        int y = Math.Max(0, Math.Min(Parse(_txtY.Text), _img.Height - 1));
        int w = Math.Max(1, Math.Min(Parse(_txtW.Text), _img.Width - x));
        int h = Math.Max(1, Math.Min(Parse(_txtH.Text), _img.Height - y));
        _canvas.Sel = new Rectangle(x, y, w, h);
        _canvas.Invalidate();
        UpdateSelUi();
    }

    // ---------- 单张裁剪保存 ----------

    void CropSave()
    {
        if (_img == null)
        {
            MessageBox.Show("请先打开一张图片。", "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!_canvas.HasSel)
        {
            MessageBox.Show("请先在图上拖出选区。", "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string stem = _path == null ? "image" : Path.GetFileNameWithoutExtension(_path);
        using (var dlg = new SaveFileDialog
        {
            Title = "裁剪并另存",
            Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp",
            FileName = stem + "_crop.png"
        })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var r = _canvas.Sel;
                r.Intersect(new Rectangle(0, 0, _img.Width, _img.Height));
                if (r.Width < 1 || r.Height < 1) throw new Exception("选区无效。");
                SaveCroppedRegion(_img, r, dlg.FileName);
                MessageBox.Show("已保存：" + dlg.FileName, "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：\r\n" + ex.Message, "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // 1:1 精确复制指定区域
    static void SaveCroppedRegion(Image src, Rectangle rect, string path)
    {
        using (var crop = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(crop))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, new Rectangle(0, 0, rect.Width, rect.Height), rect, GraphicsUnit.Pixel);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg") SaveJpeg(crop, path, 90L);
            else if (ext == ".bmp") crop.Save(path, ImageFormat.Bmp);
            else crop.Save(path, ImageFormat.Png);
        }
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

    // ---------- 批量裁剪 ----------

    class BatchSettings
    {
        public string Input, OutRoot;
        public bool Recurse, Overwrite, TopLeft;
        public HashSet<string> Exts;
        public double Ratio;
    }

    void StartBatch()
    {
        if (_running) return;
        if (!_canvas.HasSel)
        {
            MessageBox.Show("请先在图上拖出选区，批量裁剪将使用该选区的宽高比。", "图片裁剪器",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string dir = _txtBatchDir.Text.Trim();
        if (dir.Length == 0 || !Directory.Exists(dir))
        {
            MessageBox.Show("请选择有效的输入目录。", "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string sub = _txtCropOut.Text.Trim();
        if (sub.Length == 0) sub = "cropped";
        if (sub == "." || sub.IndexOf(':') >= 0 || sub.StartsWith("\\\\") || sub.Contains(".."))
        {
            MessageBox.Show("输出子目录请使用相对子目录名（如 cropped）。", "图片裁剪器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var sel = _canvas.Sel; // 先拷贝出值，避免 lambda 内访问结构体字段的警告
        var st = new BatchSettings
        {
            Input = dir,
            Recurse = _chkRecurse.Checked,
            TopLeft = _chkTopLeft.Checked,
            Overwrite = false,
            OutRoot = Path.Combine(dir, sub),
            Ratio = (double)sel.Width / sel.Height,
            Exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        };
        foreach (var e in _txtBatchExts.Text.Split(new[] { ';', '，', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ext = e.Trim().ToLowerInvariant();
            if (ext.Length == 0) continue;
            if (!ext.StartsWith(".")) ext = "." + ext;
            st.Exts.Add(ext);
        }

        // 覆盖输出文件属高风险操作，需确认
        if (Directory.Exists(st.OutRoot) && Directory.EnumerateFiles(st.OutRoot).Any())
        {
            var ans = MessageBox.Show(this, "输出目录已存在文件，批量裁剪将覆盖同名输出文件。是否继续？", "图片裁剪器",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (ans != DialogResult.Yes) return;
            st.Overwrite = true;
        }

        _cts = new CancellationTokenSource();
        _running = true;
        _btnBatchRun.Enabled = false;
        _btnBatchStop.Enabled = true;
        _lstFail.Items.Clear();
        var token = _cts.Token;

        Task.Run(() =>
        {
            int ok = 0, skip = 0, fail = 0, total = 0;
            var fails = new List<string>();
            try
            {
                var files = new List<string>();
                string outRootNorm = Path.GetFullPath(st.OutRoot).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                Collect(dir, st.Exts, st.Recurse, outRootNorm, files);
                files.Sort(StringComparer.OrdinalIgnoreCase);
                total = files.Count;
                Ui(() => { _prog.Value = 0; _prog.Maximum = Math.Max(1, total); });
                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    string src = files[i];
                    Ui(() => { _prog.Value = i; });
                    try
                    {
                        var r = BatchOne(src, st);
                        if (r == 0) ok++;
                        else skip++;
                    }
                    catch (Exception ex)
                    {
                        fail++;
                        fails.Add(src + "：" + ex.Message);
                    }
                    int okc = ok, skc = skip, flc = fail, done = i + 1;
                    Ui(() =>
                    {
                        _prog.Value = done;
                        _lblStats.Text = "成功 " + okc + " / 跳过 " + skc + " / 失败 " + flc;
                    });
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                fails.Add("枚举目录失败：" + ex.Message);
            }
            string report = token.IsCancellationRequested ? "已取消。" : "批量裁剪完成。";
            report += "\r\n\r\n共扫描 " + total + " 个文件\r\n成功：" + ok + "\r\n跳过：" + skip + "\r\n失败：" + fail +
                      "\r\n\r\n输出目录：" + st.OutRoot;
            if (fails.Count > 0) report += "\r\n\r\n失败明细（前 10 条）：\r\n" + string.Join("\r\n", fails.Take(10).ToArray());
            var failCopy = fails.ToArray();
            Ui(() =>
            {
                _lstFail.Items.AddRange(failCopy);
                _running = false;
                _btnBatchRun.Enabled = true;
                _btnBatchStop.Enabled = false;
                _prog.Value = 0;
                MessageBox.Show(this, report, "图片裁剪器", MessageBoxButtons.OK,
                    fails.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            });
        }, token);
    }

    // 返回 0 成功 / 1 跳过
    int BatchOne(string src, BatchSettings st)
    {
        string rel = src.Substring(st.Input.Length).TrimStart('\\', '/');
        string relDir = Path.GetDirectoryName(rel);
        string outDir = string.IsNullOrEmpty(relDir) ? st.OutRoot : Path.Combine(st.OutRoot, relDir);
        string outPath = Path.Combine(outDir, Path.GetFileName(src));
        if (string.Equals(Path.GetFullPath(outPath), Path.GetFullPath(src), StringComparison.OrdinalIgnoreCase)) return 1;
        if (File.Exists(outPath) && !st.Overwrite) return 1;

        byte[] bytes = File.ReadAllBytes(src);
        Directory.CreateDirectory(outDir);
        using (var ms = new MemoryStream(bytes))
        using (var srcImg = new Bitmap(ms))
        {
            int iw = srcImg.Width, ih = srcImg.Height;
            int cw, ch;
            if ((double)iw / ih >= st.Ratio) { ch = ih; cw = (int)Math.Round(ih * st.Ratio); }
            else { cw = iw; ch = (int)Math.Round(iw / st.Ratio); }
            cw = Math.Max(1, Math.Min(cw, iw));
            ch = Math.Max(1, Math.Min(ch, ih));
            if (cw == iw && ch == ih)
            {
                // 比例与原图一致：原样复制，避免二次编码
                File.WriteAllBytes(outPath, bytes);
                return 0;
            }
            int x = st.TopLeft ? 0 : (iw - cw) / 2;
            int y = st.TopLeft ? 0 : (ih - ch) / 2;
            SaveCroppedRegion(srcImg, new Rectangle(x, y, cw, ch), outPath);
        }
        return 0;
    }

    // 手动递归并对每个目录单独 try，避免个别无权限目录导致整体失败
    static void Collect(string dir, HashSet<string> exts, bool recurse, string outRoot, List<string> acc)
    {
        string full;
        try { full = Path.GetFullPath(dir); } catch { return; }
        if (full.TrimEnd('\\', '/') + Path.DirectorySeparatorChar == outRoot) return;
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir))
                if (exts.Count == 0 || exts.Contains(Path.GetExtension(f))) acc.Add(f);
        }
        catch { }
        if (!recurse) return;
        try
        {
            foreach (var sub in Directory.EnumerateDirectories(dir)) Collect(sub, exts, recurse, outRoot, acc);
        }
        catch { }
    }

    void Ui(Action a)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { Invoke(a); } catch { }
    }
}
