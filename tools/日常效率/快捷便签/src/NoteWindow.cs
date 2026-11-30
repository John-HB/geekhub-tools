using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace QuickNotes
{
    /// <summary>单张便签：无边框置顶小窗，顶部彩色条可拖动，正文自动保存。</summary>
    internal class NoteWindow : Form
    {
        public const int BAR_H = 20; // 顶部颜色条高度

        public static readonly Color[] Palette =
        {
            Color.FromArgb(255, 244, 179), // 黄
            Color.FromArgb(168, 230, 163), // 绿
            Color.FromArgb(144, 210, 245), // 蓝
            Color.FromArgb(247, 169, 197), // 粉
            Color.FromArgb(205, 180, 240)  // 紫
        };

        private readonly Panel _bar = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Button _btnPin = new Button();
        private readonly Button _btnColor = new Button();
        private readonly Button _btnClose = new Button();
        private readonly TextBox _txtBody = new TextBox();
        private readonly Timer _saveTimer = new Timer(); // TextChanged 防抖 600ms
        private readonly string _filePath;

        private bool _dragging;
        private Point _dragOffset;
        private bool _suppressSave; // 删除便签时关闭窗口不再写回文件

        public string NoteTitle;
        public int ColorIndex;
        public bool Pinned;
        public DateTime UpdateTime;

        public event Action NoteChanged;
        public event Action<NoteWindow> NoteClosed;

        public string FilePath { get { return _filePath; } }

        public NoteWindow(string filePath, NoteData data, Point location)
        {
            _filePath = filePath;
            NoteTitle = data.Title;
            ColorIndex = data.ColorIndex;
            Pinned = data.Pinned;
            UpdateTime = data.UpdateTime;

            Font = new Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = Pinned;
            ClientSize = new Size(250, 210);
            MinimumSize = new Size(160, 120);
            StartPosition = FormStartPosition.Manual;
            Location = location;

            _bar.Dock = DockStyle.Top;
            _bar.Height = BAR_H;
            _bar.MouseDown += Bar_MouseDown;
            _bar.MouseMove += Bar_MouseMove;
            _bar.MouseUp += Bar_MouseUp;
            _bar.DoubleClick += (s, e) => EditTitle();

            _lblTitle.Dock = DockStyle.Fill;
            _lblTitle.Text = NoteTitle;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.Padding = new Padding(6, 0, 0, 0);
            _lblTitle.MouseDown += Bar_MouseDown;
            _lblTitle.MouseMove += Bar_MouseMove;
            _lblTitle.MouseUp += Bar_MouseUp;
            _lblTitle.DoubleClick += (s, e) => EditTitle();
            _bar.Controls.Add(_lblTitle);

            // 三个小按钮挂在颜色条右侧
            _btnClose.Text = "✕";
            _btnPin.Text = "📌";
            _btnColor.Text = "🎨";
            var btns = new[] { _btnClose, _btnPin, _btnColor };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                b.Size = new Size(20, 16);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.Tag = i;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                b.Location = new Point(i * 21, 2);
                _bar.Controls.Add(b);
                _lblTitle.SendToBack();
            }
            // 位置按右往左排列更直观：close 在最右
            _btnColor.Location = new Point(_bar.Width - 66, 2);
            _btnPin.Location = new Point(_bar.Width - 44, 2);
            _btnClose.Location = new Point(_bar.Width - 22, 2);
            _btnClose.Click += (s, e) => Close();
            _btnPin.Click += (s, e) =>
            {
                Pinned = !Pinned;
                TopMost = Pinned;
                Save();
            };
            _btnColor.Click += (s, e) =>
            {
                ColorIndex = (ColorIndex + 1) % Palette.Length;
                ApplyColor();
                Save();
            };

            _txtBody.Dock = DockStyle.Fill;
            _txtBody.Multiline = true;
            _txtBody.BorderStyle = BorderStyle.None;
            _txtBody.ScrollBars = ScrollBars.Vertical;
            _txtBody.Text = data.Body;
            _txtBody.TextChanged += (s, e) =>
            {
                _saveTimer.Stop();
                _saveTimer.Start(); // 输入停止 600ms 后落盘
            };

            Controls.Add(_txtBody);
            Controls.Add(_bar);

            _saveTimer.Interval = 600;
            _saveTimer.Tick += (s, e) => { _saveTimer.Stop(); Save(); };

            ApplyColor();

            FormClosing += (s, e) => Save(); // 关窗即时保存
            FormClosed += (s, e) =>
            {
                var h = NoteClosed;
                if (h != null) h(this);
            };
        }

        private void ApplyColor()
        {
            Color c = Palette[Math.Max(0, Math.Min(Palette.Length - 1, ColorIndex))];
            _bar.BackColor = c;
            _txtBody.BackColor = ControlPaint.LightLight(c);
            _btnClose.BackColor = c;
            _btnPin.BackColor = c;
            _btnColor.BackColor = c;
        }

        private void Bar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragOffset = e.Location;
            ((Control)sender).Capture = true;
        }

        private void Bar_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            // 用屏幕坐标换算，避免控件坐标系差异
            Point m = Control.MousePosition;
            Location = new Point(m.X - _dragOffset.X, m.Y - _dragOffset.Y);
        }

        private void Bar_MouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
            ((Control)sender).Capture = false;
        }

        private void EditTitle()
        {
            using (var dlg = new TitleDialog(NoteTitle))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    NoteTitle = dlg.TitleText.Trim();
                    if (NoteTitle.Length == 0) NoteTitle = "便签";
                    _lblTitle.Text = NoteTitle;
                    Save();
                }
            }
        }

        public void Save()
        {
            if (_suppressSave) return;
            UpdateTime = DateTime.Now;
            try
            {
                // 首行为元信息：#color:索引|#top:0/1|#title:标题（title 取到行尾，可含 |）
                string meta = "#color:" + ColorIndex + "|#top:" + (Pinned ? 1 : 0) + "|#title:" + NoteTitle;
                File.WriteAllText(_filePath, meta + Environment.NewLine + _txtBody.Text, Encoding.UTF8);
            }
            catch { } // 保存失败不中断使用
            var h = NoteChanged;
            if (h != null) h();
        }

        public void DeleteWithoutSave()
        {
            _suppressSave = true;
            Close();
        }

        /// <summary>解析便签文件（首行元信息 + 正文）。</summary>
        public static NoteData ParseFile(string path)
        {
            var d = new NoteData();
            try
            {
                string[] all = File.ReadAllLines(path);
                if (all.Length > 0 && all[0].StartsWith("#"))
                {
                    foreach (string seg in all[0].Split('|'))
                    {
                        if (seg.StartsWith("#color:"))
                        {
                            int v;
                            if (int.TryParse(seg.Substring(7), out v))
                                d.ColorIndex = Math.Max(0, Math.Min(Palette.Length - 1, v));
                        }
                        else if (seg.StartsWith("#top:"))
                        {
                            int v;
                            if (int.TryParse(seg.Substring(5), out v)) d.Pinned = v == 1;
                        }
                    }
                    int ti = all[0].IndexOf("#title:", StringComparison.Ordinal);
                    if (ti >= 0) d.Title = all[0].Substring(ti + 7);
                    if (all.Length > 1)
                    {
                        string[] rest = new string[all.Length - 1];
                        Array.Copy(all, 1, rest, 0, rest.Length);
                        d.Body = string.Join(Environment.NewLine, rest);
                    }
                }
                else
                {
                    d.Body = string.Join(Environment.NewLine, all);
                }
                d.UpdateTime = File.GetLastWriteTime(path);
            }
            catch { }
            return d;
        }
    }

    internal class NoteData
    {
        public string Title = "便签";
        public int ColorIndex = 0;
        public bool Pinned = true;
        public string Body = "";
        public DateTime UpdateTime = DateTime.Now;
    }

    /// <summary>编辑便签标题的小对话框。</summary>
    internal class TitleDialog : Form
    {
        private readonly TextBox _txt = new TextBox();

        public string TitleText { get { return _txt.Text; } }

        public TitleDialog(string initial)
        {
            Text = "便签标题";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(270, 100);
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Microsoft YaHei UI", 9F);

            var lbl = new Label { Text = "标题：", Location = new Point(12, 16), AutoSize = true };
            _txt.Location = new Point(62, 13);
            _txt.Width = 190;
            _txt.Text = initial;
            var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Location = new Point(96, 56), Width = 75 };
            var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Location = new Point(180, 56), Width = 75 };
            Controls.AddRange(new Control[] { lbl, _txt, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
