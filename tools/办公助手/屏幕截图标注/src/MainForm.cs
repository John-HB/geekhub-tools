using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnapAnnotate
{
    internal class MainForm : Form
    {
        private enum Tool { None, Pen, Line, Rect, Ellipse, Arrow, Text }

        private readonly Button btnFull = new Button();
        private readonly Button btnRegion = new Button();
        private readonly Button[] toolButtons = new Button[7];
        private readonly Button btnColor = new Button();
        private readonly ComboBox cboWidth = new ComboBox();
        private readonly Button btnUndo = new Button();
        private readonly Button btnClear = new Button();
        private readonly Button btnCopy = new Button();
        private readonly Button btnSavePng = new Button();
        private readonly Panel scrollPanel = new Panel();
        private readonly PictureBox pic = new PictureBox();
        private readonly ToolStripStatusLabel lblStatus = new ToolStripStatusLabel("先点击「全屏截图」或「区域截图」获取图片");

        private Bitmap canvas;                 // 当前编辑画布
        private readonly List<Bitmap> undoStack = new List<Bitmap>(); // 最新在前，最多 10 步
        private Tool currentTool = Tool.None;
        private Color drawColor = Color.Red;
        private static int penWidth = 3;

        private bool drawing;                  // 鼠标是否正在拖动绘制
        private Point dragStart;
        private Point dragCur;
        private Timer captureDelayTimer;       // 隐藏主窗体后的 200ms 延时

        public MainForm()
        {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "屏幕截图标注";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(820, 560);
            Size = new Size(960, 660);

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8, 6, 8, 6),
                AutoSize = true,
                WrapContents = true
            };

            btnFull.Text = "全屏截图";
            btnFull.AutoSize = true;
            btnFull.Click += OnFullCapture;
            btnRegion.Text = "区域截图";
            btnRegion.AutoSize = true;
            btnRegion.Click += OnRegionCapture;

            string[] toolNames = { "✏ 画笔", "／直线", "□矩形", "◯椭圆", "↗箭头", "Ｔ文字", "⌫橡皮(撤销)" };
            Tool[] tools = { Tool.Pen, Tool.Line, Tool.Rect, Tool.Ellipse, Tool.Arrow, Tool.Text, Tool.None };
            for (int i = 0; i < toolButtons.Length; i++)
            {
                var idx = i;
                toolButtons[i] = new Button { Text = toolNames[i], AutoSize = true, Enabled = false };
                var t = tools[i];
                toolButtons[i].Click += (s, e) =>
                {
                    if (t == Tool.None) { DoUndo(); return; }
                    currentTool = currentTool == t ? Tool.None : t;
                    HighlightTools();
                    lblStatus.Text = currentTool == Tool.None
                        ? "已取消选择工具，点击工具栏可再次启用"
                        : "当前工具：" + toolNames[idx] + "（在图片上拖动/点击进行标注，再次点击按钮可取消）";
                };
                top.Controls.Add(toolButtons[i]);
            }

            btnColor.Text = "颜色";
            btnColor.AutoSize = true;
            btnColor.BackColor = drawColor;
            btnColor.ForeColor = Color.White;
            btnColor.Click += OnPickColor;
            cboWidth.DropDownStyle = ComboBoxStyle.DropDownList;
            cboWidth.Items.AddRange(new object[] { "粗细 1", "粗细 2", "粗细 3", "粗细 5", "粗细 8" });
            cboWidth.SelectedIndex = 2;
            cboWidth.Width = 80;
            cboWidth.SelectedIndexChanged += (s, e) =>
            {
                penWidth = int.Parse(((string)cboWidth.SelectedItem).Replace("粗细 ", ""));
            };

            btnUndo.Text = "清空";
            btnUndo.AutoSize = true;
            btnUndo.Enabled = false;
            btnUndo.Click += OnClear;
            btnCopy.Text = "复制到剪贴板";
            btnCopy.AutoSize = true;
            btnCopy.Enabled = false;
            btnCopy.Click += OnCopyImage;
            btnSavePng.Text = "保存 PNG";
            btnSavePng.AutoSize = true;
            btnSavePng.Enabled = false;
            btnSavePng.Click += OnSavePng;

            top.Controls.Add(btnFull);
            top.Controls.Add(btnRegion);
            top.Controls.Add(new Label { Text = "|", AutoSize = true, Padding = new Padding(4, 4, 4, 0) });
            top.Controls.Add(btnColor);
            top.Controls.Add(cboWidth);
            top.Controls.Add(new Label { Text = "|", AutoSize = true, Padding = new Padding(4, 4, 4, 0) });
            top.Controls.Add(btnUndo);
            top.Controls.Add(btnCopy);
            top.Controls.Add(btnSavePng);

            scrollPanel.Dock = DockStyle.Fill;
            scrollPanel.AutoScroll = true;
            scrollPanel.BackColor = Color.FromArgb(230, 230, 230);
            pic.SizeMode = PictureBoxSizeMode.Normal;
            pic.BackColor = Color.White;
            pic.Visible = false;
            pic.MouseDown += OnPicMouseDown;
            pic.MouseMove += OnPicMouseMove;
            pic.MouseUp += OnPicMouseUp;
            pic.Paint += OnPicPaint;
            scrollPanel.Controls.Add(pic);

            var status = new StatusStrip();
            status.Items.Add(lblStatus);

            Controls.Add(scrollPanel);
            Controls.Add(top);
            Controls.Add(status);

            captureDelayTimer = new Timer { Interval = 200 };
            captureDelayTimer.Tick += OnCaptureDelayTick;
        }

        // ---------- 截图 ----------
        private void OnFullCapture(object sender, EventArgs e)
        {
            try
            {
                Hide();
                captureDelayTimer.Tag = "full";
                captureDelayTimer.Start();
            }
            catch (Exception ex)
            {
                Show();
                MessageBox.Show("截图失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnRegionCapture(object sender, EventArgs e)
        {
            try
            {
                Hide();
                captureDelayTimer.Tag = "region";
                captureDelayTimer.Start();
            }
            catch (Exception ex)
            {
                Show();
                MessageBox.Show("截图失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnCaptureDelayTick(object sender, EventArgs e)
        {
            captureDelayTimer.Stop();
            string mode = (string)captureDelayTimer.Tag;
            try
            {
                Rectangle rect;
                if (mode == "full")
                {
                    rect = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                }
                else
                {
                    Show(); // 覆盖窗以半透明显示，主窗体先恢复避免任务栏闪烁误截
                    using (var overlay = new CaptureOverlay())
                    {
                        if (overlay.ShowDialog(this) != DialogResult.OK)
                        {
                            lblStatus.Text = "已取消区域截图";
                            return;
                        }
                        rect = overlay.SelectedRect;
                    }
                }
                SetNewCanvas(CaptureScreen(rect));
                lblStatus.Text = "截图完成，选择标注工具开始编辑";
            }
            catch (Exception ex)
            {
                MessageBox.Show("截图失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (mode == "full") { Show(); Activate(); }
            }
        }

        private static Bitmap CaptureScreen(Rectangle rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0)
                throw new InvalidOperationException("截图区域无效。");
            var bmp = new Bitmap(rect.Width, rect.Height);
            using (var g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(rect.X, rect.Y, 0, 0, rect.Size);
            }
            return bmp;
        }

        private void SetNewCanvas(Bitmap bmp)
        {
            ClearUndoStack();
            var old = canvas;
            canvas = bmp;
            old?.Dispose();
            pic.Image = canvas;
            pic.Size = canvas.Size;
            pic.Visible = true;
            EnableEditing(true);
        }

        private void EnableEditing(bool on)
        {
            for (int i = 0; i < toolButtons.Length; i++) toolButtons[i].Enabled = on;
            toolButtons[6].Enabled = on; // 撤销按钮
            btnUndo.Enabled = on;
            btnClear.Enabled = on;
            btnCopy.Enabled = on;
            btnSavePng.Enabled = on;
            if (!on) { currentTool = Tool.None; HighlightTools(); }
        }

        // ---------- 工具选择 ----------
        private void HighlightTools()
        {
            Tool[] tools = { Tool.Pen, Tool.Line, Tool.Rect, Tool.Ellipse, Tool.Arrow, Tool.Text, Tool.None };
            for (int i = 0; i < toolButtons.Length; i++)
            {
                toolButtons[i].BackColor = (tools[i] != Tool.None && currentTool == tools[i])
                    ? SystemColors.Highlight : SystemColors.Control;
                toolButtons[i].ForeColor = (tools[i] != Tool.None && currentTool == tools[i])
                    ? Color.White : SystemColors.ControlText;
            }
        }

        private void OnPickColor(object sender, EventArgs e)
        {
            using (var dlg = new ColorDialog { Color = drawColor, FullOpen = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    drawColor = dlg.Color;
                    btnColor.BackColor = drawColor;
                }
            }
        }

        // ---------- 撤销 / 清空 ----------
        private void PushUndo()
        {
            if (canvas == null) return;
            undoStack.Insert(0, (Bitmap)canvas.Clone());
            if (undoStack.Count > 10)
            {
                var old = undoStack[undoStack.Count - 1];
                undoStack.RemoveAt(undoStack.Count - 1);
                old.Dispose();
            }
        }

        private void ClearUndoStack()
        {
            foreach (var b in undoStack) b.Dispose();
            undoStack.Clear();
        }

        private void DoUndo()
        {
            if (undoStack.Count == 0)
            {
                lblStatus.Text = "没有可撤销的操作了";
                return;
            }
            var restored = undoStack[0];
            undoStack.RemoveAt(0);
            var old = canvas;
            canvas = restored;
            old?.Dispose();
            pic.Image = canvas;
            lblStatus.Text = "已撤销一步，剩余可撤销 " + undoStack.Count + " 步";
        }

        private void OnClear(object sender, EventArgs e)
        {
            if (canvas == null) return;
            PushUndo();
            using (var g = Graphics.FromImage(canvas))
                g.Clear(Color.White);
            pic.Invalidate();
            lblStatus.Text = "已清空画布（可撤销）";
        }

        // ---------- 图片绘制 ----------
        private void OnPicMouseDown(object sender, MouseEventArgs e)
        {
            if (canvas == null || currentTool == Tool.None) return;
            try
            {
                if (e.Button != MouseButtons.Left) return;
                dragStart = e.Location;
                dragCur = e.Location;
                if (currentTool == Tool.Text)
                {
                    string text = PromptText();
                    if (!string.IsNullOrEmpty(text))
                    {
                        PushUndo();
                        using (var g = Graphics.FromImage(canvas))
                        using (var font = new Font("Microsoft YaHei UI", 8 + penWidth * 2, FontStyle.Bold))
                        using (var brush = new SolidBrush(drawColor))
                        {
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            g.DrawString(text, font, brush, dragStart);
                        }
                        pic.Invalidate();
                    }
                    return;
                }
                if (currentTool == Tool.Pen)
                {
                    PushUndo(); // 画笔随拖动逐步画，撤销快照在起点拍
                    drawing = true;
                    return;
                }
                drawing = true; // 形状工具在松手时才落笔
            }
            catch (Exception ex)
            {
                MessageBox.Show("绘制失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnPicMouseMove(object sender, MouseEventArgs e)
        {
            if (!drawing) return;
            dragCur = e.Location;
            if (currentTool == Tool.Pen)
            {
                using (var g = Graphics.FromImage(canvas))
                using (var pen = new Pen(drawColor, penWidth))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawLine(pen, dragStart, dragCur);
                    dragStart = dragCur;
                }
            }
            pic.Invalidate();
        }

        private void OnPicMouseUp(object sender, MouseEventArgs e)
        {
            if (!drawing) return;
            drawing = false;
            dragCur = e.Location;
            try
            {
                if (currentTool != Tool.Pen)
                {
                    PushUndo();
                    using (var g = Graphics.FromImage(canvas))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        DrawShape(g, currentTool, dragStart, dragCur);
                    }
                }
                pic.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("绘制失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DrawShape(Graphics g, Tool tool, Point a, Point b)
        {
            var rect = RectangleFromPoints(a, b);
            using (var pen = new Pen(drawColor, penWidth))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                switch (tool)
                {
                    case Tool.Line: g.DrawLine(pen, a, b); break;
                    case Tool.Rect: g.DrawRectangle(pen, rect); break;
                    case Tool.Ellipse: g.DrawEllipse(pen, rect); break;
                    case Tool.Arrow:
                        g.DrawLine(pen, a, b);
                        DrawArrowHead(g, pen, a, b);
                        break;
                }
            }
        }

        private static Rectangle RectangleFromPoints(Point a, Point b)
        {
            return new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
                Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        private static void DrawArrowHead(Graphics g, Pen pen, Point a, Point b)
        {
            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X);
            int size = 8 + penWidth * 3;
            var p1 = new Point((int)(b.X - size * Math.Cos(angle - Math.PI / 7)),
                (int)(b.Y - size * Math.Sin(angle - Math.PI / 7)));
            var p2 = new Point((int)(b.X - size * Math.Cos(angle + Math.PI / 7)),
                (int)(b.Y - size * Math.Sin(angle + Math.PI / 7)));
            g.DrawLine(pen, b, p1);
            g.DrawLine(pen, b, p2);
        }

        private void OnPicPaint(object sender, PaintEventArgs e)
        {
            if (canvas == null) return;
            if (drawing && currentTool != Tool.Pen && currentTool != Tool.Text)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                DrawShape(e.Graphics, currentTool, dragStart, dragCur); // 松手前的实时预览
            }
        }

        // 文字工具的输入框
        private string PromptText()
        {
            using (var f = new Form
            {
                Text = "输入标注文字",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ClientSize = new Size(360, 100),
                Font = Font
            })
            {
                var tb = new TextBox { Left = 12, Top = 15, Width = 336 };
                var ok = new Button { Text = "确定", DialogResult = DialogResult.OK, Left = 180, Top = 55, Width = 75 };
                var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 265, Top = 55, Width = 75 };
                f.Controls.Add(tb);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                return f.ShowDialog(this) == DialogResult.OK ? tb.Text : null;
            }
        }

        // ---------- 导出 ----------
        private void OnCopyImage(object sender, EventArgs e)
        {
            if (canvas == null) return;
            try
            {
                Clipboard.SetImage(canvas);
                lblStatus.Text = "已复制到剪贴板";
            }
            catch (ExternalException)
            {
                MessageBox.Show("复制失败：剪贴板可能被其他程序占用，请稍后重试。",
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnSavePng(object sender, EventArgs e)
        {
            if (canvas == null) return;
            string path;
            using (var dlg = new SaveFileDialog
            {
                Title = "保存 PNG 图片",
                Filter = "PNG 图片|*.png",
                FileName = "截图_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
            try
            {
                canvas.Save(path, ImageFormat.Png);
                lblStatus.Text = "已保存：" + path;
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存失败：\n" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            ClearUndoStack();
            base.OnFormClosing(e);
        }
    }
}
