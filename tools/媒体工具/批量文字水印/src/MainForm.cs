using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

class MainForm : Form
{
    // 输入
    TextBox _txtDir, _txtExts, _txtSub;
    CheckBox _chkRecurse, _chkOverwrite;
    // 水印
    TextBox _txtText, _txtFontSize, _txtMargin, _txtTileGap;
    ComboBox _cmbFont, _cmbPos;
    CheckBox _chkBold, _chkTile;
    Button _btnColor;
    TrackBar _trkAlpha;
    Label _lblAlphaVal;
    // 运行
    Button _btnStart, _btnStop;
    ProgressBar _prog;
    Label _lblProg, _lblStats;
    ListBox _lstFail;

    Color _color = Color.White;
    CancellationTokenSource _cts;
    bool _running;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "批量文字水印";
        Font = new Font("Microsoft YaHei UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(740, 680);

        // 输入
        var gIn = new GroupBox { Text = "输入", Location = new Point(10, 10), Size = new Size(720, 112) };
        gIn.Controls.Add(new Label { Text = "目录：", Location = new Point(12, 30), AutoSize = true });
        _txtDir = new TextBox { Location = new Point(62, 26), Width = 540 };
        gIn.Controls.Add(_txtDir);
        var btnBrowse = new Button { Text = "浏览...", Location = new Point(614, 24), Width = 88 };
        btnBrowse.Click += (s, e) => BrowseDir();
        gIn.Controls.Add(btnBrowse);
        _chkRecurse = new CheckBox { Text = "包含子文件夹", Location = new Point(62, 56), AutoSize = true };
        gIn.Controls.Add(_chkRecurse);
        gIn.Controls.Add(new Label { Text = "扩展名：", Location = new Point(12, 85), AutoSize = true });
        _txtExts = new TextBox { Location = new Point(62, 81), Width = 300, Text = "png;jpg;jpeg;bmp" };
        gIn.Controls.Add(_txtExts);
        gIn.Controls.Add(new Label { Text = "（分号分隔，留空处理全部）", Location = new Point(370, 85), AutoSize = true, ForeColor = Color.Gray });

        // 水印设置
        var gWm = new GroupBox { Text = "水印设置", Location = new Point(10, 128), Size = new Size(720, 200) };
        gWm.Controls.Add(new Label { Text = "水印文本：", Location = new Point(12, 28), AutoSize = true });
        _txtText = new TextBox { Location = new Point(90, 24), Width = 420 };
        gWm.Controls.Add(_txtText);
        _chkBold = new CheckBox { Text = "加粗", Location = new Point(525, 25), AutoSize = true };
        gWm.Controls.Add(_chkBold);

        gWm.Controls.Add(new Label { Text = "字体：", Location = new Point(12, 58), AutoSize = true });
        _cmbFont = new ComboBox { Location = new Point(90, 54), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFont.Items.AddRange(new object[] { "微软雅黑", "宋体", "黑体", "楷体", "Arial" });
        _cmbFont.SelectedIndex = 0;
        gWm.Controls.Add(_cmbFont);
        gWm.Controls.Add(new Label { Text = "字号(px)：", Location = new Point(262, 58), AutoSize = true });
        _txtFontSize = new TextBox { Location = new Point(335, 54), Width = 55, Text = "24" };
        gWm.Controls.Add(_txtFontSize);
        _btnColor = new Button { Text = "颜色", Location = new Point(405, 52), Size = new Size(70, 26), BackColor = Color.White };
        _btnColor.Click += (s, e) => PickColor();
        gWm.Controls.Add(_btnColor);
        gWm.Controls.Add(new Label { Text = "透明度：", Location = new Point(490, 58), AutoSize = true });
        _trkAlpha = new TrackBar { Location = new Point(548, 50), Size = new Size(130, 30), Minimum = 0, Maximum = 255, Value = 128, TickStyle = TickStyle.None };
        _trkAlpha.ValueChanged += (s, e) => _lblAlphaVal.Text = _trkAlpha.Value.ToString();
        gWm.Controls.Add(_trkAlpha);
        _lblAlphaVal = new Label { Text = "128", Location = new Point(682, 56), AutoSize = true };
        gWm.Controls.Add(_lblAlphaVal);

        gWm.Controls.Add(new Label { Text = "位置：", Location = new Point(12, 92), AutoSize = true });
        _cmbPos = new ComboBox { Location = new Point(90, 88), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbPos.Items.AddRange(new object[] { "左上", "上中", "右上", "左中", "正中", "右中", "左下", "下中", "右下" });
        _cmbPos.SelectedIndex = 8;
        gWm.Controls.Add(_cmbPos);
        _chkTile = new CheckBox { Text = "平铺整图", Location = new Point(210, 89), AutoSize = true };
        gWm.Controls.Add(_chkTile);
        gWm.Controls.Add(new Label { Text = "平铺间隔(px)：", Location = new Point(300, 92), AutoSize = true });
        _txtTileGap = new TextBox { Location = new Point(395, 88), Width = 60, Text = "40" };
        gWm.Controls.Add(_txtTileGap);
        gWm.Controls.Add(new Label { Text = "边距(px)：", Location = new Point(480, 92), AutoSize = true });
        _txtMargin = new TextBox { Location = new Point(550, 88), Width = 60, Text = "20" };
        gWm.Controls.Add(_txtMargin);

        gWm.Controls.Add(new Label
        {
            Text = "提示：水印文本比图片宽时自动缩小字号；平铺模式下九宫格位置设置不生效。",
            Location = new Point(14, 124),
            AutoSize = true,
            ForeColor = Color.Gray
        });

        // 输出
        var gOut = new GroupBox { Text = "输出", Location = new Point(10, 334), Size = new Size(720, 62) };
        gOut.Controls.Add(new Label { Text = "输出子目录：", Location = new Point(12, 28), AutoSize = true });
        _txtSub = new TextBox { Location = new Point(90, 24), Width = 220, Text = "watermarked" };
        gOut.Controls.Add(_txtSub);
        _chkOverwrite = new CheckBox { Text = "覆盖已存在的输出文件", Location = new Point(330, 26), AutoSize = true };
        gOut.Controls.Add(_chkOverwrite);

        // 运行
        _btnStart = new Button { Text = "开始处理", Location = new Point(10, 406), Size = new Size(120, 30) };
        _btnStart.Click += (s, e) => StartBatch();
        _btnStop = new Button { Text = "取消", Location = new Point(140, 406), Size = new Size(90, 30), Enabled = false };
        _btnStop.Click += (s, e) => { if (_cts != null) _cts.Cancel(); };
        _prog = new ProgressBar { Location = new Point(250, 410), Size = new Size(300, 22) };
        _lblProg = new Label { Location = new Point(560, 412), Size = new Size(170, 22), TextAlign = ContentAlignment.MiddleLeft };
        _lblStats = new Label { Location = new Point(12, 444), Size = new Size(716, 22), Text = "成功 0 / 跳过 0 / 失败 0" };
        Controls.Add(new Label { Text = "失败清单：", Location = new Point(12, 472), AutoSize = true, ForeColor = Color.Gray });
        _lstFail = new ListBox { Location = new Point(10, 492), Size = new Size(720, 170), IntegralHeight = false };

        Controls.AddRange(new Control[] { gIn, gWm, gOut, _btnStart, _btnStop, _prog, _lblProg, _lblStats, _lstFail });
        AcceptButton = _btnStart;
    }

    void BrowseDir()
    {
        using (var dlg = new FolderBrowserDialog { Description = "选择图片文件夹" })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) _txtDir.Text = dlg.SelectedPath;
        }
    }

    void PickColor()
    {
        using (var dlg = new ColorDialog { FullOpen = true, Color = _color })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _color = dlg.Color;
                _btnColor.BackColor = _color;
            }
        }
    }

    // ---------- 参数 ----------

    class WmSettings
    {
        public string Input, OutRoot;
        public bool Recurse, Overwrite;
        public HashSet<string> Exts;
        public string Text, FontName;
        public float FontSize;
        public bool Bold;
        public Color Color;
        public int Alpha, Margin, TileGap;
        public int Pos;      // 0..8 九宫格（平铺时忽略）
        public bool Tile;
    }

    void StartBatch()
    {
        if (_running) return;
        WmSettings st;
        string err = Validate(out st);
        if (err != null)
        {
            MessageBox.Show(err, "批量文字水印", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _cts = new CancellationTokenSource();
        _running = true;
        _btnStart.Enabled = false;
        _btnStop.Enabled = true;
        _lstFail.Items.Clear();
        var token = _cts.Token;

        Task.Run(() =>
        {
            int ok = 0, skip = 0, fail = 0, total = 0;
            var fails = new List<string>();
            var skips = new List<string>();
            try
            {
                var files = CollectFiles(st.Input, st.Exts, st.Recurse, st.OutRoot);
                total = files.Count;
                Ui(() => { _prog.Value = 0; _prog.Maximum = Math.Max(1, total); });
                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    string src = files[i];
                    Ui(() => { _prog.Value = i; _lblProg.Text = "处理中：" + Path.GetFileName(src); });
                    try
                    {
                        var r = ProcessOne(src, st);
                        if (r == 0) ok++;
                        else if (r == 1) { skip++; skips.Add(src + "：输出已存在（未勾选覆盖）"); }
                        else { skip++; skips.Add(src + "：输出路径与源文件相同"); }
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
            string report = token.IsCancellationRequested ? "已取消。" : "处理完成。";
            report += "\r\n\r\n共扫描 " + total + " 个文件\r\n成功：" + ok + "\r\n跳过：" + skip + "\r\n失败：" + fail +
                      "\r\n\r\n输出目录：" + st.OutRoot;
            if (skips.Count > 0) report += "\r\n\r\n跳过明细（前 10 条）：\r\n" + string.Join("\r\n", skips.Take(10).ToArray());
            if (fails.Count > 0) report += "\r\n\r\n失败明细（前 10 条）：\r\n" + string.Join("\r\n", fails.Take(10).ToArray());
            var failCopy = fails.ToArray();
            Ui(() =>
            {
                _lblProg.Text = token.IsCancellationRequested ? "已取消" : "完成";
                _lstFail.Items.AddRange(failCopy);
                _running = false;
                _btnStart.Enabled = true;
                _btnStop.Enabled = false;
                _prog.Value = 0;
                MessageBox.Show(this, report, "批量文字水印", MessageBoxButtons.OK,
                    fails.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            });
        }, token);
    }

    string Validate(out WmSettings st)
    {
        st = new WmSettings();
        string dir = _txtDir.Text.Trim();
        if (dir.Length == 0 || !Directory.Exists(dir)) return "请选择有效的输入目录。";
        string text = _txtText.Text;
        if (text.Trim().Length == 0) return "请填写水印文本。";
        float fontSize;
        if (!float.TryParse(_txtFontSize.Text.Trim(), out fontSize) || fontSize < 4 || fontSize > 500) return "字号需为 4-500 的数值。";
        int margin = ParseInt(_txtMargin.Text, 20);
        if (margin < 0 || margin > 1000) return "边距需为 0-1000 的整数。";
        int tileGap = ParseInt(_txtTileGap.Text, 40);
        if (tileGap < 0 || tileGap > 2000) return "平铺间隔需为 0-2000 的整数。";

        string sub = _txtSub.Text.Trim();
        if (sub.Length == 0) sub = "watermarked";
        if (sub == "." || sub.IndexOf(':') >= 0 || sub.StartsWith("\\\\") || sub.Contains(".."))
            return "输出子目录请使用相对子目录名（如 watermarked）。";

        st.Input = dir;
        st.Recurse = _chkRecurse.Checked;
        st.Overwrite = _chkOverwrite.Checked;
        st.OutRoot = Path.Combine(dir, sub);
        st.Exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in _txtExts.Text.Split(new[] { ';', '，', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ext = e.Trim().ToLowerInvariant();
            if (ext.Length == 0) continue;
            if (!ext.StartsWith(".")) ext = "." + ext;
            st.Exts.Add(ext);
        }
        st.Text = text;
        st.FontName = _cmbFont.SelectedItem != null ? _cmbFont.SelectedItem.ToString() : "微软雅黑";
        st.FontSize = fontSize;
        st.Bold = _chkBold.Checked;
        st.Color = _color;
        st.Alpha = _trkAlpha.Value;
        st.Margin = margin;
        st.TileGap = tileGap;
        st.Pos = _cmbPos.SelectedIndex;
        st.Tile = _chkTile.Checked;
        return null;
    }

    static int ParseInt(string s, int def)
    {
        int v;
        return int.TryParse(s.Trim(), out v) ? v : def;
    }

    // ---------- 处理 ----------

    // 返回 0 成功 / 1 跳过（已存在）/ 2 跳过（与源相同）
    int ProcessOne(string src, WmSettings st)
    {
        string rel = src.Substring(st.Input.Length).TrimStart('\\', '/');
        string relDir = Path.GetDirectoryName(rel);
        string outDir = string.IsNullOrEmpty(relDir) ? st.OutRoot : Path.Combine(st.OutRoot, relDir);
        string outPath = Path.Combine(outDir, Path.GetFileName(src));

        if (string.Equals(Path.GetFullPath(outPath), Path.GetFullPath(src), StringComparison.OrdinalIgnoreCase)) return 2;
        if (File.Exists(outPath) && !st.Overwrite) return 1;

        byte[] bytes = File.ReadAllBytes(src);
        Directory.CreateDirectory(outDir);
        bool keepAlpha = IsAlphaFormat(outPath);
        using (var ms = new MemoryStream(bytes))
        using (var srcImg = new Bitmap(ms))
        {
            var outBmp = new Bitmap(srcImg.Width, srcImg.Height, PixelFormat.Format32bppArgb);
            try
            {
                using (var g = Graphics.FromImage(outBmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (!keepAlpha) g.Clear(Color.White); // JPEG/BMP 无透明通道，铺白底
                    g.DrawImage(srcImg, 0, 0, srcImg.Width, srcImg.Height);
                    DrawWatermark(g, outBmp.Width, outBmp.Height, st);
                }
                SaveImage(outBmp, outPath);
            }
            finally
            {
                outBmp.Dispose();
            }
        }
        return 0;
    }

    static bool IsAlphaFormat(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".jpg":
            case ".jpeg":
            case ".bmp":
                return false;
            default:
                return true;
        }
    }

    static void DrawWatermark(Graphics g, int w, int h, WmSettings st)
    {
        var style = st.Bold ? FontStyle.Bold : FontStyle.Regular;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        // 自适应：文本宽于图片时缩小字号（平铺时也要求单条不超过图宽）
        float fontSize = st.FontSize;
        SizeF tsz;
        var availW = Math.Max(8f, w - st.Margin * 2f);
        if (st.Tile) availW = Math.Max(8f, (float)w);
        using (var probe = new Font(st.FontName, fontSize, style, GraphicsUnit.Pixel))
        {
            tsz = g.MeasureString(st.Text, probe);
            while (tsz.Width > availW && fontSize > 6f)
            {
                fontSize = Math.Max(6f, fontSize * availW / tsz.Width * 0.98f);
                using (var f2 = new Font(st.FontName, fontSize, style, GraphicsUnit.Pixel))
                    tsz = g.MeasureString(st.Text, f2);
            }
        }

        using (var font = new Font(st.FontName, fontSize, style, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(Color.FromArgb(st.Alpha, st.Color)))
        {
            int tw = (int)Math.Ceiling(tsz.Width), th = (int)Math.Ceiling(tsz.Height);
            if (st.Tile)
            {
                int stepX = Math.Max(1, tw + st.TileGap);
                int stepY = Math.Max(1, th + st.TileGap);
                for (int y = 0; y < h; y += stepY)
                    for (int x = 0; x < w; x += stepX)
                        g.DrawString(st.Text, font, brush, x, y);
            }
            else
            {
                int col = st.Pos % 3, row = st.Pos / 3;
                int x = col == 0 ? st.Margin : col == 1 ? (w - tw) / 2 : w - tw - st.Margin;
                int y = row == 0 ? st.Margin : row == 1 ? (h - th) / 2 : h - th - st.Margin;
                g.DrawString(st.Text, font, brush, x, y);
            }
        }
    }

    static void SaveImage(Image img, string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        switch (ext)
        {
            case ".jpg":
            case ".jpeg": SaveJpeg(img, path, 90L); break;
            case ".bmp": img.Save(path, ImageFormat.Bmp); break;
            case ".gif": img.Save(path, ImageFormat.Gif); break;
            case ".tif": img.Save(path, ImageFormat.Tiff); break;
            case ".ico": img.Save(path, ImageFormat.Icon); break;
            default: img.Save(path, ImageFormat.Png); break;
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

    // 手动递归并对每个目录单独 try，避免个别无权限目录导致整体失败
    static List<string> CollectFiles(string input, HashSet<string> exts, bool recurse, string outRoot)
    {
        var result = new List<string>();
        string outRootNorm = Path.GetFullPath(outRoot).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        Collect(input, exts, recurse, outRootNorm, result);
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    static void Collect(string dir, HashSet<string> exts, bool recurse, string outRoot, List<string> acc)
    {
        string full;
        try { full = Path.GetFullPath(dir); } catch { return; }
        if (full.TrimEnd('\\', '/') + Path.DirectorySeparatorChar == outRoot) return; // 排除输出目录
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

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_cts != null) _cts.Cancel();
        base.OnFormClosing(e);
    }
}
