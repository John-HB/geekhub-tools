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
    // 控件
    TextBox _txtDir, _txtExts, _txtPercent, _txtW, _txtH, _txtLong, _txtSub;
    CheckBox _chkRecurse, _chkLock, _chkOverwrite;
    RadioButton _rbPercent, _rbSize, _rbLong;
    Button _btnStart, _btnStop;
    ProgressBar _prog;
    Label _lblProg, _lblStats;
    ListBox _lstFail;

    readonly Font _uiFont = new Font("Microsoft YaHei UI", 9F);
    CancellationTokenSource _cts;
    bool _running;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "批量图片缩放";
        Font = _uiFont;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(740, 610);

        // 输入目录
        var gIn = new GroupBox { Text = "输入", Location = new Point(10, 10), Size = new Size(720, 112) };
        Add(new Label { Text = "目录：", Location = new Point(12, 30), AutoSize = true }, gIn);
        _txtDir = new TextBox { Location = new Point(62, 26), Width = 540 };
        Add(_txtDir, gIn);
        var btnBrowse = new Button { Text = "浏览...", Location = new Point(614, 24), Width = 88 };
        btnBrowse.Click += (s, e) => BrowseDir(_txtDir);
        Add(btnBrowse, gIn);
        _chkRecurse = new CheckBox { Text = "包含子文件夹", Location = new Point(62, 56), AutoSize = true };
        Add(_chkRecurse, gIn);
        Add(new Label { Text = "扩展名：", Location = new Point(12, 85), AutoSize = true }, gIn);
        _txtExts = new TextBox { Location = new Point(62, 81), Width = 300, Text = "png;jpg;jpeg;bmp" };
        Add(_txtExts, gIn);
        Add(new Label { Text = "（分号分隔，留空处理全部）", Location = new Point(370, 85), AutoSize = true, ForeColor = Color.Gray }, gIn);

        // 缩放模式
        var gMode = new GroupBox { Text = "缩放模式", Location = new Point(10, 128), Size = new Size(720, 130) };
        _rbPercent = new RadioButton { Text = "按百分比", Location = new Point(14, 24), AutoSize = true, Checked = true };
        Add(_rbPercent, gMode);
        _txtPercent = new TextBox { Location = new Point(110, 21), Width = 60, Text = "50" };
        Add(_txtPercent, gMode);
        Add(new Label { Text = "%（10-400）", Location = new Point(178, 25), AutoSize = true }, gMode);

        _rbSize = new RadioButton { Text = "指定宽高", Location = new Point(14, 53), AutoSize = true };
        Add(_rbSize, gMode);
        Add(new Label { Text = "宽", Location = new Point(110, 56), AutoSize = true }, gMode);
        _txtW = new TextBox { Location = new Point(134, 51), Width = 70 };
        Add(_txtW, gMode);
        Add(new Label { Text = "高", Location = new Point(212, 56), AutoSize = true }, gMode);
        _txtH = new TextBox { Location = new Point(236, 51), Width = 70 };
        Add(_txtH, gMode);
        Add(new Label { Text = "px", Location = new Point(312, 56), AutoSize = true }, gMode);
        _chkLock = new CheckBox { Text = "等比锁定（只填一边按等比计算）", Location = new Point(360, 53), AutoSize = true, Checked = true };
        Add(_chkLock, gMode);

        _rbLong = new RadioButton { Text = "长边不超过", Location = new Point(14, 82), AutoSize = true };
        Add(_rbLong, gMode);
        _txtLong = new TextBox { Location = new Point(110, 79), Width = 80 };
        Add(_txtLong, gMode);
        Add(new Label { Text = "px（等比缩小；小于该值的图片不放大，仅原样复制）", Location = new Point(198, 83), AutoSize = true }, gMode);

        // 输出
        var gOut = new GroupBox { Text = "输出", Location = new Point(10, 264), Size = new Size(720, 62) };
        Add(new Label { Text = "输出子目录：", Location = new Point(12, 28), AutoSize = true }, gOut);
        _txtSub = new TextBox { Location = new Point(90, 24), Width = 220, Text = "resized" };
        Add(_txtSub, gOut);
        _chkOverwrite = new CheckBox { Text = "覆盖已存在的输出文件（覆盖前不再提示）", Location = new Point(330, 26), AutoSize = true };
        Add(_chkOverwrite, gOut);

        // 运行控制
        _btnStart = new Button { Text = "开始处理", Location = new Point(10, 336), Size = new Size(120, 30) };
        _btnStart.Click += (s, e) => StartBatch();
        _btnStop = new Button { Text = "取消", Location = new Point(140, 336), Size = new Size(90, 30), Enabled = false };
        _btnStop.Click += (s, e) => { if (_cts != null) _cts.Cancel(); };
        _prog = new ProgressBar { Location = new Point(250, 340), Size = new Size(300, 22) };
        _lblProg = new Label { Location = new Point(560, 342), Size = new Size(170, 22), TextAlign = ContentAlignment.MiddleLeft, Text = "" };

        _lblStats = new Label { Location = new Point(12, 374), Size = new Size(716, 22), Text = "成功 0 / 跳过 0 / 失败 0" };
        Add(new Label { Text = "失败清单：", Location = new Point(12, 402), AutoSize = true, ForeColor = Color.Gray }, this);
        _lstFail = new ListBox { Location = new Point(10, 422), Size = new Size(720, 170), IntegralHeight = false };

        var inner = new List<Control> { gIn, gMode, gOut, _btnStart, _btnStop, _prog, _lblProg, _lblStats, _lstFail };
        Controls.AddRange(inner.ToArray());
        AcceptButton = _btnStart;
    }

    static void Add(Control c, Control parent) { parent.Controls.Add(c); }

    void BrowseDir(TextBox target)
    {
        using (var dlg = new FolderBrowserDialog { Description = "选择图片文件夹" })
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) target.Text = dlg.SelectedPath;
        }
    }

    // ---------- 参数校验 ----------

    class Settings
    {
        public int Mode;            // 0 百分比 / 1 宽高 / 2 长边
        public double Percent;
        public int W, H;
        public bool LockRatio;
        public int LongEdge;
        public string Input, SubDir, OutRoot;
        public bool Recurse, Overwrite;
        public HashSet<string> Exts;
    }

    bool TryParseSettings(out Settings st, out string err)
    {
        st = new Settings();
        err = null;
        string dir = _txtDir.Text.Trim();
        if (dir.Length == 0 || !Directory.Exists(dir)) { err = "请选择有效的输入目录。"; return false; }
        st.Input = dir;
        st.Recurse = _chkRecurse.Checked;
        st.Overwrite = _chkOverwrite.Checked;

        st.Exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in _txtExts.Text.Split(new[] { ';', '，', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ext = e.Trim().ToLowerInvariant();
            if (ext.Length == 0) continue;
            if (!ext.StartsWith(".")) ext = "." + ext;
            st.Exts.Add(ext);
        }

        string sub = _txtSub.Text.Trim();
        if (sub.Length == 0) sub = "resized";
        if (sub == "." || sub.IndexOf(':') >= 0 || sub.StartsWith("\\\\") || sub.Contains(".."))
        { err = "输出子目录请使用相对子目录名（如 resized）。"; return false; }
        st.SubDir = sub;
        st.OutRoot = Path.Combine(dir, sub);

        if (_rbPercent.Checked)
        {
            int p;
            if (!int.TryParse(_txtPercent.Text.Trim(), out p) || p < 10 || p > 400) { err = "百分比需为 10-400 的整数。"; return false; }
            st.Mode = 0; st.Percent = p;
        }
        else if (_rbSize.Checked)
        {
            int w = ParseInt(_txtW), h = ParseInt(_txtH);
            bool lockRatio = _chkLock.Checked;
            if (lockRatio)
            {
                if (w <= 0 && h <= 0) { err = "指定宽高模式至少填写宽或高一项。"; return false; }
            }
            else
            {
                if (w <= 0 || h <= 0) { err = "未勾选等比锁定时，宽和高都必须填写。"; return false; }
            }
            st.Mode = 1; st.W = w; st.H = h; st.LockRatio = lockRatio;
        }
        else
        {
            int l = ParseInt(_txtLong);
            if (l <= 0) { err = "长边上限需为正整数（像素）。"; return false; }
            st.Mode = 2; st.LongEdge = l;
        }
        return true;
    }

    static int ParseInt(TextBox t)
    {
        int v;
        int.TryParse(t.Text.Trim(), out v);
        return v;
    }

    // ---------- 批量执行 ----------

    void StartBatch()
    {
        if (_running) return;
        Settings st;
        string err;
        if (!TryParseSettings(out st, out err))
        {
            MessageBox.Show(err, "批量图片缩放", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _cts = new CancellationTokenSource();
        SetRunning(true);
        _lstFail.Items.Clear();
        var token = _cts.Token;

        Task.Run(() =>
        {
            int ok = 0, skip = 0, fail = 0, total = 0;
            var fails = new List<string>();
            var skips = new List<string>();
            try
            {
                var files = CollectFiles(st);
                total = files.Count;
                Ui(() => { _prog.Value = 0; _prog.Maximum = Math.Max(1, total); });
                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    string src = files[i];
                    string name = Path.GetFileName(src);
                    Ui(() => { _prog.Value = i; _lblProg.Text = "处理中：" + name; });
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
                    Ui(() =>
                    {
                        _prog.Value = i + 1;
                        _lblStats.Text = "成功 " + ok + " / 跳过 " + skip + " / 失败 " + fail;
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
                SetRunning(false);
                MessageBox.Show(this, report, "批量图片缩放", MessageBoxButtons.OK,
                    fails.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            });
        }, token);
    }

    // 返回 0 成功 / 1 跳过（已存在）/ 2 跳过（与源相同）
    int ProcessOne(string src, Settings st)
    {
        string rel = src.Substring(st.Input.Length).TrimStart('\\', '/');
        string relDir = Path.GetDirectoryName(rel);
        string outDir = string.IsNullOrEmpty(relDir) ? st.OutRoot : Path.Combine(st.OutRoot, relDir);
        string outPath = Path.Combine(outDir, Path.GetFileName(src));

        if (string.Equals(Path.GetFullPath(outPath), Path.GetFullPath(src), StringComparison.OrdinalIgnoreCase)) return 2;
        if (File.Exists(outPath) && !st.Overwrite) return 1;

        byte[] bytes = File.ReadAllBytes(src);
        Directory.CreateDirectory(outDir);
        using (var ms = new MemoryStream(bytes))
        using (var img = new Bitmap(ms))
        {
            int nw, nh;
            bool changed = ComputeTarget(img.Width, img.Height, st, out nw, out nh);
            if (!changed)
            {
                // 无需缩放：直接写原始字节，避免二次编码损失
                File.WriteAllBytes(outPath, bytes);
                return 0;
            }
            if (nw < 1 || nh < 1 || nw > 20000 || nh > 20000)
                throw new Exception("计算出的目标尺寸非法：" + nw + "×" + nh);
            using (var dst = new Bitmap(nw, nh))
            using (var g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(img, 0, 0, nw, nh);
                SaveImage(dst, outPath, 90L);
            }
        }
        return 0;
    }

    // 计算目标尺寸；返回 false 表示保持原尺寸（长边不超限）
    static bool ComputeTarget(int w, int h, Settings st, out int nw, out int nh)
    {
        nw = w; nh = h;
        switch (st.Mode)
        {
            case 0:
                {
                    double f = st.Percent / 100.0;
                    nw = Math.Max(1, (int)Math.Round(w * f));
                    nh = Math.Max(1, (int)Math.Round(h * f));
                    break;
                }
            case 1:
                {
                    if (st.LockRatio)
                    {
                        if (st.W > 0 && st.H > 0)
                        {
                            // 等比塞进 W×H
                            double r = Math.Min((double)st.W / w, (double)st.H / h);
                            nw = Math.Max(1, (int)Math.Round(w * r));
                            nh = Math.Max(1, (int)Math.Round(h * r));
                        }
                        else if (st.W > 0) { double f = (double)st.W / w; nw = st.W; nh = Math.Max(1, (int)Math.Round(h * f)); }
                        else { double f = (double)st.H / h; nh = st.H; nw = Math.Max(1, (int)Math.Round(w * f)); }
                    }
                    else
                    {
                        nw = st.W > 0 ? st.W : w;
                        nh = st.H > 0 ? st.H : h;
                    }
                    break;
                }
            default:
                {
                    int m = Math.Max(w, h);
                    if (m <= st.LongEdge) return false; // 不放大
                    double f = (double)st.LongEdge / m;
                    nw = Math.Max(1, (int)Math.Round(w * f));
                    nh = Math.Max(1, (int)Math.Round(h * f));
                    break;
                }
        }
        return nw != w || nh != h;
    }

    static void SaveImage(Image img, string path, long quality)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        switch (ext)
        {
            case ".jpg":
            case ".jpeg": SaveJpeg(img, path, quality); break;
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

    List<string> CollectFiles(Settings st)
    {
        var result = new List<string>();
        string outRoot = st.OutRoot.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        Collect(st.Input, st.Exts, st.Recurse, outRoot, result);
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    // 手动递归并对每个目录单独 try，避免个别无权限目录导致整体失败
    static void Collect(string dir, HashSet<string> exts, bool recurse, string outRoot, List<string> acc)
    {
        string full = null;
        try { full = Path.GetFullPath(dir); } catch { }
        // 排除输出目录本身，避免把上次的结果再处理一遍
        if (full == null || full.TrimEnd('\\', '/') + Path.DirectorySeparatorChar == outRoot) return;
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

    // ---------- UI 状态 ----------

    void SetRunning(bool running)
    {
        _running = running;
        _btnStart.Enabled = !running;
        _btnStop.Enabled = running;
        _prog.Value = 0;
        if (!running) _lblProg.Text = "";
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
