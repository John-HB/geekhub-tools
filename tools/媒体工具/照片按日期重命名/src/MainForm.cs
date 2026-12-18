using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

class MainForm : Form
{
    TextBox _txtDir, _txtExts;
    CheckBox _chkRecurse, _chkFallback;
    ComboBox _cmbFormat;
    Button _btnScan, _btnRun, _btnStop;
    ProgressBar _prog;
    Label _lblStats;
    DataGridView _grid;

    CancellationTokenSource _cts;
    bool _running;
    List<RenameItem> _items = new List<RenameItem>();

    class RenameItem
    {
        public string Full;
        public string Dir;
        public string Old;
        public string Stem;   // 由时间生成的主名
        public string Ext;
        public string New = "";
        public string Status = "";
        public bool Marked;   // 冲突标红
    }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "照片按日期重命名";
        Font = new Font("Microsoft YaHei UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(860, 600);

        var gIn = new GroupBox { Text = "照片目录", Location = new Point(10, 10), Size = new Size(830, 112) };
        gIn.Controls.Add(new Label { Text = "目录：", Location = new Point(12, 30), AutoSize = true });
        _txtDir = new TextBox { Location = new Point(62, 26), Width = 650 };
        gIn.Controls.Add(_txtDir);
        var btnBrowse = new Button { Text = "浏览...", Location = new Point(724, 24), Width = 88 };
        btnBrowse.Click += (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog { Description = "选择照片文件夹" })
                if (dlg.ShowDialog(this) == DialogResult.OK) _txtDir.Text = dlg.SelectedPath;
        };
        gIn.Controls.Add(btnBrowse);
        _chkRecurse = new CheckBox { Text = "包含子文件夹", Location = new Point(62, 56), AutoSize = true };
        gIn.Controls.Add(_chkRecurse);
        gIn.Controls.Add(new Label { Text = "扩展名：", Location = new Point(12, 85), AutoSize = true });
        _txtExts = new TextBox { Location = new Point(62, 81), Width = 300, Text = "jpg;jpeg;png;heic" };
        gIn.Controls.Add(_txtExts);
        gIn.Controls.Add(new Label { Text = "（heic 无法解析 EXIF，将按回退规则处理）", Location = new Point(370, 85), AutoSize = true, ForeColor = Color.Gray });

        var gRule = new GroupBox { Text = "命名规则", Location = new Point(10, 128), Size = new Size(830, 92) };
        _chkFallback = new CheckBox { Text = "无 EXIF 时使用文件修改时间", Location = new Point(14, 26), AutoSize = true, Checked = true };
        gRule.Controls.Add(_chkFallback);
        gRule.Controls.Add(new Label { Text = "命名格式：", Location = new Point(14, 58), AutoSize = true });
        _cmbFormat = new ComboBox { Location = new Point(90, 54), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
        _cmbFormat.Items.AddRange(new object[] { "yyyyMMdd_HHmmss", "yyyy-MM-dd_HHmmss", "IMG_yyyyMMdd_HHmmss" });
        _cmbFormat.SelectedIndex = 0;
        gRule.Controls.Add(_cmbFormat);
        gRule.Controls.Add(new Label { Text = "重名时自动追加 _1、_2 后缀", Location = new Point(330, 58), AutoSize = true, ForeColor = Color.Gray });

        _btnScan = new Button { Text = "扫描预览", Location = new Point(10, 230), Size = new Size(120, 30) };
        _btnScan.Click += (s, e) => StartScan();
        _btnRun = new Button { Text = "执行重命名", Location = new Point(140, 230), Size = new Size(120, 30), Enabled = false };
        _btnRun.Click += (s, e) => StartRun();
        _btnStop = new Button { Text = "取消", Location = new Point(270, 230), Size = new Size(90, 30), Enabled = false };
        _btnStop.Click += (s, e) => { if (_cts != null) _cts.Cancel(); };
        _prog = new ProgressBar { Location = new Point(10, 270), Size = new Size(830, 20) };
        _lblStats = new Label { Location = new Point(12, 296), Size = new Size(828, 20), Text = "请先扫描预览" };

        _grid = new DataGridView
        {
            Location = new Point(10, 322),
            Size = new Size(830, 258),
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None
        };
        _grid.Columns.Add("old", "原文件名");
        _grid.Columns.Add("new", "新文件名");
        _grid.Columns.Add("st", "状态");
        _grid.Columns[0].FillWeight = 40;
        _grid.Columns[1].FillWeight = 40;
        _grid.Columns[2].FillWeight = 20;

        Controls.AddRange(new Control[] { gIn, gRule, _btnScan, _btnRun, _btnStop, _prog, _lblStats, _grid });
    }

    // ---------- 扫描预览 ----------

    void StartScan()
    {
        if (_running) return;
        string dir = _txtDir.Text.Trim();
        if (dir.Length == 0 || !Directory.Exists(dir))
        {
            MessageBox.Show("请选择有效的照片目录。", "照片按日期重命名", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var exts = ParseExts(_txtExts.Text);
        int formatIdx = _cmbFormat.SelectedIndex;
        bool fallback = _chkFallback.Checked;

        _cts = new CancellationTokenSource();
        _running = true;
        _btnScan.Enabled = false;
        _btnRun.Enabled = false;
        _btnStop.Enabled = true;
        var token = _cts.Token;

        Task.Run(() =>
        {
            List<RenameItem> items = new List<RenameItem>();
            try
            {
                var files = new List<string>();
                Collect(dir, exts, _chkRecurse.Checked, files);
                files.Sort(StringComparer.OrdinalIgnoreCase);
                Ui(() => { _prog.Value = 0; _prog.Maximum = Math.Max(1, files.Count); _grid.Rows.Clear(); });

                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    string f = files[i];
                    DateTime dt;
                    bool hasExif = TryReadExifDate(f, out dt);
                    bool isHeic = Path.GetExtension(f).Equals(".heic", StringComparison.OrdinalIgnoreCase);
                    var item = new RenameItem
                    {
                        Full = f,
                        Dir = Path.GetDirectoryName(f),
                        Old = Path.GetFileName(f),
                        Ext = Path.GetExtension(f)
                    };
                    if (hasExif || fallback)
                    {
                        if (!hasExif) dt = File.GetLastWriteTime(f);
                        item.Stem = StemFrom(dt, formatIdx);
                        item.New = item.Stem + item.Ext;
                        item.Status = hasExif ? "已读取拍摄时间"
                            : (isHeic ? "HEIC 无法解析，使用修改时间" : "无 EXIF，使用修改时间");
                    }
                    else
                    {
                        item.Status = isHeic ? "HEIC 无法解析，跳过" : "无 EXIF，跳过";
                    }
                    items.Add(item);
                    int done = i + 1;
                    Ui(() => { _prog.Value = done; });
                }

                ResolveConflicts(items);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Ui(() => MessageBox.Show(this, "扫描失败：\r\n" + ex.Message, "照片按日期重命名",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning));
            }
            var copy = items;
            Ui(() =>
            {
                _items = copy;
                FillGrid(copy);
                int renameable = copy.Count(x => !string.IsNullOrEmpty(x.New) && x.New != x.Old);
                _lblStats.Text = token.IsCancellationRequested
                    ? "已取消。共 " + copy.Count + " 个文件，可重命名 " + renameable + " 个"
                    : "共 " + copy.Count + " 个文件，可重命名 " + renameable +
                      " 个，未变化 " + copy.Count(x => x.New == x.Old) + " 个，跳过 " + copy.Count(x => string.IsNullOrEmpty(x.New)) + " 个";
                _running = false;
                _btnScan.Enabled = true;
                _btnStop.Enabled = false;
                _btnRun.Enabled = renameable > 0;
                _prog.Value = 0;
            });
        }, token);
    }

    static string StemFrom(DateTime dt, int formatIdx)
    {
        switch (formatIdx)
        {
            case 1: return dt.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
            case 2: return "IMG_" + dt.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            default: return dt.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        }
    }

    // 逐目录分配：目标名与现有文件或其他目标冲突时自动加 _1 _2
    static void ResolveConflicts(List<RenameItem> items)
    {
        foreach (var group in items.GroupBy(x => x.Dir ?? "", StringComparer.OrdinalIgnoreCase))
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var f in Directory.GetFiles(group.Key))
                    taken.Add(Path.GetFileName(f));
            }
            catch { }
            foreach (var it in group)
            {
                if (string.IsNullOrEmpty(it.New)) continue;
                if (string.Equals(it.New, it.Old, StringComparison.OrdinalIgnoreCase))
                {
                    it.Status += "；文件名未变";
                    continue;
                }
                string candidate = it.New;
                int n = 1;
                while (taken.Contains(candidate))
                {
                    candidate = it.Stem + "_" + n + it.Ext;
                    n++;
                }
                if (candidate != it.New)
                {
                    it.New = candidate;
                    it.Status += "；重名，自动加后缀";
                    it.Marked = true;
                }
                taken.Add(candidate);
            }
        }
    }

    void FillGrid(List<RenameItem> items)
    {
        _grid.Rows.Clear();
        foreach (var it in items)
        {
            int idx = _grid.Rows.Add(it.Old, string.IsNullOrEmpty(it.New) ? "-" : it.New, it.Status);
            if (it.Marked) _grid.Rows[idx].DefaultCellStyle.BackColor = Color.MistyRose;
        }
    }

    // ---------- 执行 ----------

    void StartRun()
    {
        if (_running) return;
        var targets = _items.Where(x => !string.IsNullOrEmpty(x.New) && x.New != x.Old).ToList();
        if (targets.Count == 0)
        {
            MessageBox.Show("没有需要重命名的文件。", "照片按日期重命名", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        // 执行前确认
        var ans = MessageBox.Show(this, "将重命名 " + targets.Count + " 个文件，是否继续？", "照片按日期重命名",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (ans != DialogResult.Yes) return;

        _cts = new CancellationTokenSource();
        _running = true;
        _btnScan.Enabled = false;
        _btnRun.Enabled = false;
        _btnStop.Enabled = true;
        var token = _cts.Token;

        Task.Run(() =>
        {
            int ok = 0, fail = 0;
            var fails = new List<string>();
            Ui(() => { _prog.Value = 0; _prog.Maximum = Math.Max(1, targets.Count); });
            for (int i = 0; i < targets.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                var it = targets[i];
                try
                {
                    string target = Path.Combine(it.Dir, it.New);
                    if (File.Exists(target)) throw new Exception("目标文件已存在");
                    File.Move(it.Full, target);
                    it.Status = "成功";
                    ok++;
                }
                catch (Exception ex)
                {
                    it.Status = "失败：" + ex.Message;
                    fail++;
                    fails.Add(it.Old + "：" + ex.Message);
                }
                int row = _items.IndexOf(it);
                int okc = ok, flc = fail, done = i + 1;
                Ui(() =>
                {
                    _prog.Value = done;
                    if (row >= 0 && row < _grid.Rows.Count)
                    {
                        _grid.Rows[row].Cells[2].Value = it.Status;
                        if (it.Status != "成功") _grid.Rows[row].DefaultCellStyle.BackColor = Color.MistyRose;
                    }
                    _lblStats.Text = "重命名中：成功 " + okc + " / 失败 " + flc;
                });
            }
            string report = token.IsCancellationRequested ? "已取消。" : "重命名完成。";
            report += "\r\n\r\n成功：" + ok + "\r\n失败：" + fail;
            if (fails.Count > 0) report += "\r\n\r\n失败明细（前 10 条）：\r\n" + string.Join("\r\n", fails.Take(10).ToArray());
            Ui(() =>
            {
                _running = false;
                _btnStop.Enabled = false;
                _prog.Value = 0;
                MessageBox.Show(this, report, "照片按日期重命名", MessageBoxButtons.OK,
                    fails.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                StartScan(); // 自动重新扫描，刷新预览
            });
        }, token);
    }

    // ---------- 辅助 ----------

    static HashSet<string> ParseExts(string text)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in text.Split(new[] { ';', '，', ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ext = e.Trim().ToLowerInvariant();
            if (ext.Length == 0) continue;
            if (!ext.StartsWith(".")) ext = "." + ext;
            set.Add(ext);
        }
        return set;
    }

    // 读取 EXIF DateTimeOriginal (0x9003)，格式 "yyyy:MM:dd HH:mm:ss"
    static bool TryReadExifDate(string path, out DateTime dt)
    {
        dt = default(DateTime);
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); } catch { return false; }
        try
        {
            using (var ms = new MemoryStream(bytes))
            using (var img = new Bitmap(ms))
            {
                var p = img.GetPropertyItem(0x9003);
                if (p == null || p.Value == null || p.Value.Length == 0) return false;
                string s = Encoding.ASCII.GetString(p.Value).TrimEnd('\0');
                return DateTime.TryParseExact(s, "yyyy:MM:dd HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
            }
        }
        catch { return false; }
    }

    static void Collect(string dir, HashSet<string> exts, bool recurse, List<string> acc)
    {
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir))
                if (exts.Count == 0 || exts.Contains(Path.GetExtension(f))) acc.Add(f);
        }
        catch { }
        if (!recurse) return;
        try
        {
            foreach (var sub in Directory.EnumerateDirectories(dir)) Collect(sub, exts, recurse, acc);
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
