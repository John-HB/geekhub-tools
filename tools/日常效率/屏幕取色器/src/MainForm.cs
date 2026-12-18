using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ColorPicker
{
    public class MainForm : Form
    {
        #region Win32
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDc);
        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr hdc, int x, int y);
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 1;
        private const uint VK_F8 = 0x77;
        private const uint MOD_NONE = 0x0;
        private const int GRID = 15; // 采样 15x15 像素
        private const int CELL = 20; // 放大镜每格 20px
        #endregion

        private class HistoryItem
        {
            public Color Color;
            public string Hex;
            public DateTime Time;
        }

        // 双缓冲面板，避免放大镜频繁重绘闪烁
        private class MagnifierPanel : Panel
        {
            public MagnifierPanel() { DoubleBuffered = true; }
        }

        private readonly Timer _pollTimer = new Timer();
        private readonly MagnifierPanel _magPanel = new MagnifierPanel();
        private readonly Color[,] _sampled = new Color[GRID, GRID];
        private readonly Label _lblHexValue = new Label();
        private readonly Label _lblRgbValue = new Label();
        private readonly Button _btnCopyHex = new Button();
        private readonly Button _btnCopyRgb = new Button();
        private readonly Button _btnFreeze = new Button();
        private readonly CheckBox _chkTopMost = new CheckBox();
        private readonly ListBox _lstHistory = new ListBox();
        private readonly Label _lblStatus = new Label();
        private readonly List<HistoryItem> _history = new List<HistoryItem>();
        private readonly string _historyFile;

        private bool _frozen;
        private Color _current = Color.FromArgb(0, 0, 0);

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            string dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeekHubTools", "ColorPicker");
            try { Directory.CreateDirectory(dataDir); } catch { }
            _historyFile = Path.Combine(dataDir, "history.txt");

            SetupUi();
            LoadHistory();
            _pollTimer.Interval = 50;
            _pollTimer.Tick += PollTick;
            _pollTimer.Start();
        }

        private void SetupUi()
        {
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "屏幕取色器";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(352, 636);

            _chkTopMost.Text = "窗口置顶";
            _chkTopMost.Location = new Point(14, 12);
            _chkTopMost.Checked = true;
            _chkTopMost.AutoSize = true;
            _chkTopMost.CheckedChanged += (s, e) => { TopMost = _chkTopMost.Checked; };

            _btnFreeze.Location = new Point(190, 8);
            _btnFreeze.Size = new Size(148, 26);
            _btnFreeze.Text = "冻结取色 (F8)";
            _btnFreeze.Click += (s, e) => ToggleFreeze();

            var lblMag = new Label
            {
                Text = "放大镜（中心为光标处）",
                Location = new Point(14, 44),
                AutoSize = true
            };

            _magPanel.Location = new Point(14, 66);
            _magPanel.Size = new Size(GRID * CELL, GRID * CELL);
            _magPanel.BorderStyle = BorderStyle.FixedSingle;
            _magPanel.Paint += MagPanel_Paint;

            var lblHexTitle = new Label { Text = "HEX：", Location = new Point(14, 382), AutoSize = true };
            _lblHexValue.Location = new Point(58, 382);
            _lblHexValue.Size = new Size(160, 18);
            _lblHexValue.Font = new Font("Consolas", 9.5F, FontStyle.Bold);

            var lblRgbTitle = new Label { Text = "RGB：", Location = new Point(14, 412), AutoSize = true };
            _lblRgbValue.Location = new Point(58, 412);
            _lblRgbValue.Size = new Size(160, 18);
            _lblRgbValue.Font = new Font("Consolas", 9.5F, FontStyle.Bold);

            _btnCopyHex.Location = new Point(240, 376);
            _btnCopyHex.Size = new Size(98, 26);
            _btnCopyHex.Text = "复制 HEX";
            _btnCopyHex.Click += (s, e) => { CopyText(ToHex(_current)); AddHistory(_current); };

            _btnCopyRgb.Location = new Point(240, 406);
            _btnCopyRgb.Size = new Size(98, 26);
            _btnCopyRgb.Text = "复制 RGB";
            _btnCopyRgb.Click += (s, e) =>
            {
                CopyText(_current.R + ", " + _current.G + ", " + _current.B);
                AddHistory(_current);
            };

            var lblHistory = new Label
            {
                Text = "取色历史（双击复制，最近 20 条）",
                Location = new Point(14, 446),
                AutoSize = true
            };

            _lstHistory.Location = new Point(14, 468);
            _lstHistory.Size = new Size(324, 126);
            _lstHistory.DrawMode = DrawMode.OwnerDrawFixed;
            _lstHistory.ItemHeight = 20;
            _lstHistory.DrawItem += LstHistory_DrawItem;
            _lstHistory.DoubleClick += (s, e) =>
            {
                if (_lstHistory.SelectedIndex >= 0)
                    CopyText(((HistoryItem)_lstHistory.SelectedItem).Hex);
            };

            _lblStatus.Location = new Point(14, 606);
            _lblStatus.Size = new Size(324, 18);
            _lblStatus.ForeColor = Color.DimGray;
            _lblStatus.Text = "跟随光标取色中…";

            Controls.AddRange(new Control[]
            {
                _chkTopMost, _btnFreeze, lblMag, _magPanel,
                lblHexTitle, _lblHexValue, _btnCopyHex,
                lblRgbTitle, _lblRgbValue, _btnCopyRgb,
                lblHistory, _lstHistory, _lblStatus
            });

            TopMost = _chkTopMost.Checked;
        }

        // 注册全局热键放在 OnHandleCreated，窗口句柄重建后也能恢复
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotKey(Handle, HOTKEY_ID, MOD_NONE, VK_F8);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKey(Handle, HOTKEY_ID);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
                ToggleFreeze();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _pollTimer.Stop();
            SaveHistory();
            base.OnFormClosed(e);
        }

        private void PollTick(object sender, EventArgs e)
        {
            if (_frozen) return;
            SampleAroundCursor();
            UpdateLabels();
            _magPanel.Invalidate();
        }

        private void SampleAroundCursor()
        {
            POINT p;
            if (!GetCursorPos(out p)) return;
            IntPtr dc = GetDC(IntPtr.Zero);
            try
            {
                int half = GRID / 2;
                for (int dy = 0; dy < GRID; dy++)
                {
                    for (int dx = 0; dx < GRID; dx++)
                    {
                        uint c = GetPixel(dc, p.X - half + dx, p.Y - half + dy);
                        if (c == 0xFFFFFFFF)
                            _sampled[dx, dy] = Color.Black; // GetPixel 返回 CLR_INVALID
                        else
                            // COLORREF 布局为 0x00BBGGRR
                            _sampled[dx, dy] = Color.FromArgb(
                                (int)(c & 0xFF), (int)((c >> 8) & 0xFF), (int)((c >> 16) & 0xFF));
                    }
                }
            }
            finally { ReleaseDC(IntPtr.Zero, dc); }
            _current = _sampled[GRID / 2, GRID / 2];
        }

        private void UpdateLabels()
        {
            _lblHexValue.Text = ToHex(_current);
            _lblRgbValue.Text = _current.R + ", " + _current.G + ", " + _current.B;
        }

        private void MagPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            for (int y = 0; y < GRID; y++)
                for (int x = 0; x < GRID; x++)
                    using (var b = new SolidBrush(_sampled[x, y]))
                        g.FillRectangle(b, x * CELL, y * CELL, CELL, CELL);

            // 中心格双重描边（白+黑），保证任意底色上都可见
            int cx = (GRID / 2) * CELL, cy = (GRID / 2) * CELL;
            using (var pen = new Pen(Color.White, 2))
                g.DrawRectangle(pen, cx + 1, cy + 1, CELL - 2, CELL - 2);
            using (var pen = new Pen(Color.Black, 1))
                g.DrawRectangle(pen, cx + 2, cy + 2, CELL - 4, CELL - 4);
        }

        private void ToggleFreeze()
        {
            if (!_frozen)
            {
                SampleAroundCursor();
                UpdateLabels();
                _magPanel.Invalidate();
                _frozen = true;
                AddHistory(_current);
                CopyText(ToHex(_current));
                _btnFreeze.Text = "恢复跟随 (F8)";
            }
            else
            {
                _frozen = false;
                _btnFreeze.Text = "冻结取色 (F8)";
                _lblStatus.Text = "跟随光标取色中…";
            }
        }

        private static string ToHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        private void CopyText(string text)
        {
            try
            {
                Clipboard.SetText(text);
                _lblStatus.Text = "已复制 " + text;
            }
            catch
            {
                _lblStatus.Text = "复制失败（剪贴板被占用），请重试";
            }
        }

        private void AddHistory(Color c)
        {
            string hex = ToHex(c);
            if (_history.Count > 0 && _history[0].Hex == hex)
            {
                _history[0].Time = DateTime.Now;
                RefreshHistoryList();
                return;
            }
            _history.Insert(0, new HistoryItem { Color = c, Hex = hex, Time = DateTime.Now });
            while (_history.Count > 20) _history.RemoveAt(_history.Count - 1);
            RefreshHistoryList();
        }

        private void RefreshHistoryList()
        {
            _lstHistory.BeginUpdate();
            _lstHistory.Items.Clear();
            foreach (var it in _history) _lstHistory.Items.Add(it);
            _lstHistory.EndUpdate();
        }

        private void LstHistory_DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || e.Index >= _lstHistory.Items.Count) return;
            var item = (HistoryItem)_lstHistory.Items[e.Index];
            int size = e.Bounds.Height - 6;
            using (var b = new SolidBrush(item.Color))
                e.Graphics.FillRectangle(b, e.Bounds.X + 2, e.Bounds.Y + 3, size, size);
            e.Graphics.DrawRectangle(Pens.DimGray, e.Bounds.X + 2, e.Bounds.Y + 3, size, size);

            string text = item.Hex + "  rgb(" + item.Color.R + "," + item.Color.G + "," +
                          item.Color.B + ")  " + item.Time.ToString("MM-dd HH:mm:ss");
            Color fore = e.State.HasFlag(DrawItemState.Selected)
                ? SystemColors.HighlightText : SystemColors.WindowText;
            using (var b = new SolidBrush(fore))
                e.Graphics.DrawString(text, Font, b, e.Bounds.X + size + 8, e.Bounds.Y + 2);
        }

        #region 历史持久化
        private void LoadHistory()
        {
            try
            {
                if (!File.Exists(_historyFile)) return;
                foreach (string line in File.ReadAllLines(_historyFile))
                {
                    string[] parts = line.Split('\t');
                    if (parts.Length < 2 || parts[0].Length != 6) continue;
                    int r, g, b;
                    try
                    {
                        r = Convert.ToInt32(parts[0].Substring(0, 2), 16);
                        g = Convert.ToInt32(parts[0].Substring(2, 2), 16);
                        b = Convert.ToInt32(parts[0].Substring(4, 2), 16);
                    }
                    catch { continue; }
                    DateTime t;
                    DateTime.TryParse(parts[1], out t);
                    _history.Add(new HistoryItem { Color = Color.FromArgb(r, g, b), Hex = "#" + parts[0], Time = t });
                }
                RefreshHistoryList();
            }
            catch { } // 历史损坏时忽略，不影响主功能
        }

        private void SaveHistory()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var it in _history)
                    sb.AppendLine(it.Hex.TrimStart('#') + "\t" + it.Time.ToString("yyyy-MM-dd HH:mm:ss"));
                File.WriteAllText(_historyFile, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
        #endregion
    }
}
