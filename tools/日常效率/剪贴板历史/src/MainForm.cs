using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ClipboardHistory
{
    public class MainForm : Form
    {
        private const string TIME_FMT = "yyyy-MM-dd HH:mm:ss";
        private const int MAX_ITEMS = 200;
        private const int MAX_TEXT_LEN = 10 * 1024; // 单条文本上限
        private const int BOX_W = 72;               // 缩略图盒宽（兼做行高）
        private const int BOX_H = 48;               // 缩略图盒高

        private readonly ClipboardListener _listener = new ClipboardListener();
        private readonly List<ClipItem> _items = new List<ClipItem>();
        private readonly Timer _searchTimer = new Timer(); // 搜索防抖
        private readonly Timer _toastTimer = new Timer();  // 「已复制」提示消失
        private readonly ImageList _imgList = new ImageList();
        private readonly TextBox _txtSearch = new TextBox();
        private readonly CheckBox _chkTopMost = new CheckBox();
        private readonly Button _btnDelete = new Button();
        private readonly Button _btnClear = new Button();
        private readonly ListView _lv = new ListView();
        private readonly Label _lblStatus = new Label();
        private readonly Label _lblCount = new Label();
        private readonly string _dataDir;
        private readonly string _imgDir;
        private readonly string _historyFile;
        private DateTime _suppressUntil; // 自身复制回剪贴板时，短暂忽略更新事件

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            _dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "ClipboardHistory");
            _imgDir = Path.Combine(_dataDir, "images");
            _historyFile = Path.Combine(_dataDir, "history.txt");
            try { Directory.CreateDirectory(_imgDir); } catch { }

            SetupUi();
            LoadHistory();
            RebuildList();
            _listener.Updated += OnClipboardUpdate;
            // 对隐藏窗口注册系统剪贴板监听
            AddClipboardFormatListener(_listener.Handle);
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "剪贴板历史";
            ClientSize = new Size(628, 462);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = true;

            _txtSearch.Location = new Point(12, 10);
            _txtSearch.Width = 300;
            _txtSearch.TextChanged += (s, e) => { _searchTimer.Stop(); _searchTimer.Start(); };

            _chkTopMost.Text = "窗口置顶";
            _chkTopMost.Location = new Point(330, 12);
            _chkTopMost.AutoSize = true;
            _chkTopMost.Checked = true;
            _chkTopMost.CheckedChanged += (s, e) => { TopMost = _chkTopMost.Checked; };

            _btnDelete.Location = new Point(12, 42);
            _btnDelete.Size = new Size(92, 26);
            _btnDelete.Text = "删除所选";
            _btnDelete.Click += (s, e) => DeleteSelected();

            _btnClear.Location = new Point(112, 42);
            _btnClear.Size = new Size(92, 26);
            _btnClear.Text = "清空全部";
            _btnClear.Click += (s, e) => ClearAll();

            // 空的透明占位图：让所有行统一为缩略图高度，仅用于行高
            _imgList.ImageSize = new Size(BOX_W, BOX_H);
            _imgList.ColorDepth = ColorDepth.Depth32Bit;
            using (var dummy = new Bitmap(BOX_W, BOX_H))
                _imgList.Images.Add(dummy);

            _lv.Location = new Point(12, 76);
            _lv.Size = new Size(604, 350);
            _lv.View = View.Details;
            _lv.FullRowSelect = true;
            _lv.MultiSelect = false;
            _lv.HideSelection = false;
            _lv.OwnerDraw = true;
            _lv.SmallImageList = _imgList;
            _lv.Columns.Add("时间", 128);
            _lv.Columns.Add("类型", 52);
            _lv.Columns.Add("预览", 410);
            _lv.DrawColumnHeader += (s, e) => { e.DrawDefault = true; };
            _lv.DrawSubItem += Lv_DrawSubItem;
            _lv.DoubleClick += Lv_DoubleClick;

            _lblStatus.Location = new Point(12, 432);
            _lblStatus.Size = new Size(480, 18);
            _lblStatus.ForeColor = Color.DimGray;
            _lblStatus.Text = "监听剪贴板中…";

            _lblCount.Location = new Point(530, 432);
            _lblCount.Size = new Size(86, 18);
            _lblCount.TextAlign = ContentAlignment.MiddleRight;
            _lblCount.ForeColor = Color.DimGray;

            Controls.AddRange(new Control[]
            {
                _txtSearch, _chkTopMost, _btnDelete, _btnClear,
                _lv, _lblStatus, _lblCount
            });

            _searchTimer.Interval = 300;
            _searchTimer.Tick += (s, e) => { _searchTimer.Stop(); RebuildList(); };
            _toastTimer.Interval = 1500;
            _toastTimer.Tick += (s, e) => { _toastTimer.Stop(); _lblStatus.Text = "监听剪贴板中…"; };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SetCueBanner(_txtSearch.Handle, "搜索剪贴板内容…");
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { RemoveClipboardFormatListener(_listener.Handle); } catch { }
            _listener.Stop();
            SaveHistory();
            base.OnFormClosed(e);
        }

        // ----- 剪贴板捕获 -----
        private void OnClipboardUpdate()
        {
            // 自己复制回剪贴板产生的事件不再重复记录
            if (DateTime.UtcNow < _suppressUntil) return;
            try { TryCapture(); } catch { } // 剪贴板被占用等异常不崩
        }

        private void TryCapture()
        {
            if (Clipboard.ContainsText())
            {
                string text = Clipboard.GetText();
                if (string.IsNullOrEmpty(text) || text.Length > MAX_TEXT_LEN) return;
                if (_items.Count > 0 && !_items[0].IsImage && _items[0].Text == text) return; // 与最新重复

                var it = new ClipItem
                {
                    Time = DateTime.Now,
                    IsImage = false,
                    Text = text,
                    Preview = MakeTextPreview(text),
                    Hash = FnvHash(Encoding.UTF8.GetBytes(text))
                };
                _items.Insert(0, it);
                TrimAndSave();
                RebuildList();
                return;
            }

            if (Clipboard.ContainsImage())
            {
                Image src = Clipboard.GetImage();
                if (src == null) return;
                try
                {
                    Bitmap stored = ScaleToMaxSide(src, 256); // 中等尺寸存盘，便于复制回剪贴板
                    string file;
                    try
                    {
                        file = Path.Combine(_imgDir,
                            "img_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
                        stored.Save(file, ImageFormat.Png);
                    }
                    catch
                    {
                        stored.Dispose();
                        return; // 存盘失败则不记录
                    }

                    uint hash = FnvHash(File.ReadAllBytes(file));
                    if (_items.Count > 0 && _items[0].IsImage && _items[0].Hash == hash)
                    {
                        stored.Dispose();
                        try { File.Delete(file); } catch { }
                        return; // 与最新重复
                    }

                    var it = new ClipItem
                    {
                        Time = DateTime.Now,
                        IsImage = true,
                        ImagePath = file,
                        Preview = "图片 " + src.Width + "x" + src.Height,
                        Thumb = MakeThumb(stored, BOX_W, BOX_H),
                        Hash = hash
                    };
                    stored.Dispose();
                    _items.Insert(0, it);
                    TrimAndSave();
                    RebuildList();
                }
                finally { src.Dispose(); }
            }
        }

        private static string MakeTextPreview(string text)
        {
            string one = text.Replace('\r', ' ').Replace('\n', ' ');
            return one.Length <= 80 ? one : one.Substring(0, 80) + "…";
        }

        private static Bitmap ScaleToMaxSide(Image src, int maxSide)
        {
            double scale = Math.Min(1.0, Math.Min((double)maxSide / src.Width, (double)maxSide / src.Height));
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, w, h);
            }
            return bmp;
        }

        private static Bitmap MakeThumb(Bitmap src, int boxW, int boxH)
        {
            double scale = Math.Min((double)boxW / src.Width, (double)boxH / src.Height);
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            var bmp = new Bitmap(boxW, boxH);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, (boxW - w) / 2, (boxH - h) / 2, w, h);
            }
            return bmp;
        }

        private static uint FnvHash(byte[] data)
        {
            uint h = 2166136261;
            foreach (byte b in data)
            {
                h ^= b;
                h *= 16777619;
            }
            return h;
        }

        private void TrimAndSave()
        {
            while (_items.Count > MAX_ITEMS)
            {
                ClipItem old = _items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                if (old.IsImage)
                {
                    try { File.Delete(old.ImagePath); } catch { }
                }
                if (old.Thumb != null) old.Thumb.Dispose();
            }
            SaveHistory();
            UpdateCount();
        }

        // ----- 列表渲染 -----
        private void RebuildList()
        {
            string kw = _txtSearch.Text.Trim();
            _lv.BeginUpdate();
            _lv.Items.Clear();
            foreach (var it in _items)
            {
                string hay = it.IsImage ? it.Preview : it.Text;
                if (kw.Length > 0 &&
                    (hay == null || hay.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0))
                    continue;
                var lvi = new ListViewItem(it.Time.ToString(TIME_FMT)) { Tag = it, ImageIndex = 0 };
                lvi.SubItems.Add(it.IsImage ? "图片" : "文本");
                lvi.SubItems.Add(it.Preview ?? "");
                _lv.Items.Add(lvi);
            }
            _lv.EndUpdate();
            UpdateCount();
        }

        private void UpdateCount()
        {
            _lblCount.Text = "共 " + _items.Count + " 条";
        }

        private void Lv_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            var item = e.Item.Tag as ClipItem;
            Color fore = e.Item.Selected ? SystemColors.HighlightText : SystemColors.WindowText;
            using (var bg = new SolidBrush(e.Item.Selected ? SystemColors.Highlight : SystemColors.Window))
                e.Graphics.FillRectangle(bg, e.Bounds);

            if (e.ColumnIndex == 2 && item != null && item.IsImage && item.Thumb != null)
            {
                // 预览列：图片条目画缩略图 + 尺寸说明
                e.Graphics.DrawImage(item.Thumb, e.Bounds.X + 2, e.Bounds.Y + 2, BOX_W - 4, BOX_H - 4);
                using (var b = new SolidBrush(fore))
                using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(item.Preview, Font, b, e.Bounds.X + BOX_W + 2, e.Bounds.Y, sf);
                return;
            }

            using (var sf = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap,
                Trimming = StringTrimming.EllipsisCharacter
            })
            using (var b = new SolidBrush(fore))
                e.Graphics.DrawString(e.SubItem.Text, Font, b,
                    new RectangleF(e.Bounds.X + 2, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height), sf);
        }

        // ----- 操作 -----
        private void Lv_DoubleClick(object sender, EventArgs e)
        {
            if (_lv.SelectedItems.Count == 0) return;
            var it = (ClipItem)_lv.SelectedItems[0].Tag;
            try
            {
                if (it.IsImage)
                {
                    if (!File.Exists(it.ImagePath))
                    {
                        Toast("图片文件已丢失");
                        return;
                    }
                    Clipboard.SetImage(new Bitmap(it.ImagePath));
                }
                else
                {
                    Clipboard.SetText(it.Text);
                }
                _suppressUntil = DateTime.UtcNow.AddMilliseconds(600); // 忽略本次自身写入
                Toast("已复制");
            }
            catch
            {
                Toast("复制失败（剪贴板被占用），请重试");
            }
        }

        private void Toast(string msg)
        {
            _lblStatus.Text = msg;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void DeleteSelected()
        {
            if (_lv.SelectedItems.Count == 0) return;
            var it = (ClipItem)_lv.SelectedItems[0].Tag;
            RemoveItem(it);
            RebuildList();
            SaveHistory();
            Toast("已删除 1 条");
        }

        private void RemoveItem(ClipItem it)
        {
            _items.Remove(it);
            if (it.IsImage)
            {
                try { File.Delete(it.ImagePath); } catch { }
            }
            if (it.Thumb != null) it.Thumb.Dispose();
        }

        private void ClearAll()
        {
            if (_items.Count == 0) return;
            if (MessageBox.Show("确定清空全部 " + _items.Count + " 条剪贴板历史吗？该操作不可恢复。",
                "确认清空", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            foreach (var it in new List<ClipItem>(_items)) RemoveItem(it);
            RebuildList();
            SaveHistory();
            Toast("已清空全部历史");
        }

        // ----- 持久化（手写转义，不用 JSON）-----
        private static string Escape(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    if (n == 'n') sb.Append('\n');
                    else if (n == 't') sb.Append('\t');
                    else sb.Append(n); // \\ 还原为 \
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private void SaveHistory()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var it in _items)
                {
                    if (it.IsImage)
                        sb.AppendLine("IMG\t" + it.Time.ToString(TIME_FMT) + "\t" + it.ImagePath);
                    else
                    {
                        sb.AppendLine("TXT\t" + it.Time.ToString(TIME_FMT) + "\t" + it.Text.Length);
                        sb.AppendLine(Escape(it.Text));
                    }
                }
                File.WriteAllText(_historyFile, sb.ToString(), Encoding.UTF8);
            }
            catch { } // 保存失败不影响使用
        }

        private void LoadHistory()
        {
            try
            {
                if (!File.Exists(_historyFile)) return;
                string[] lines = File.ReadAllLines(_historyFile);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line)) continue;
                    string[] parts = line.Split('\t');
                    if (parts.Length < 3) continue;
                    DateTime t;
                    if (!DateTime.TryParseExact(parts[1], TIME_FMT,
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                        t = DateTime.Now; // 时间损坏时兜底

                    if (parts[0] == "TXT")
                    {
                        if (i + 1 >= lines.Length) break;
                        var it = new ClipItem
                        {
                            Time = t,
                            IsImage = false,
                            Text = Unescape(lines[i + 1]),
                            Hash = FnvHash(Encoding.UTF8.GetBytes(Unescape(lines[i + 1])))
                        };
                        it.Preview = MakeTextPreview(it.Text);
                        i++;
                        _items.Add(it);
                    }
                    else if (parts[0] == "IMG")
                    {
                        string path = parts[2];
                        if (!File.Exists(path)) continue;
                        Bitmap stored;
                        try { stored = new Bitmap(path); } catch { continue; }
                        try
                        {
                            var it = new ClipItem
                            {
                                Time = t,
                                IsImage = true,
                                ImagePath = path,
                                Preview = "图片 " + stored.Width + "x" + stored.Height,
                                Thumb = MakeThumb(stored, BOX_W, BOX_H),
                                Hash = FnvHash(File.ReadAllBytes(path))
                            };
                            _items.Add(it);
                        }
                        finally { stored.Dispose(); }
                    }
                }
                // 文件本身按新在顶写入，保险起见按时间倒序
                _items.Sort((a, b) => b.Time.CompareTo(a.Time));
            }
            catch { } // 历史损坏时忽略，不影响主功能
        }

        #region Win32
        [DllImport("user32.dll")]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int EM_SETCUEBANNER = 0x1501;

        private static void SetCueBanner(IntPtr handle, string text)
        {
            SendMessage(handle, EM_SETCUEBANNER, (IntPtr)1, text);
        }
        #endregion
    }
}
