using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SnapAnnotate
{
    // 全屏半透明覆盖窗：拖框选择截图区域，Esc 取消
    internal class CaptureOverlay : Form
    {
        public Rectangle SelectedRect { get; private set; }
        private Point startPos;
        private Point curPos;
        private bool dragging;

        public CaptureOverlay()
        {
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            Opacity = 0.3;
            BackColor = Color.Black;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            StartPosition = FormStartPosition.Manual;

            var vs = SystemInformation.VirtualScreen;
            Location = vs.Location;
            Size = vs.Size;

            Cursor = Cursors.Cross;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                startPos = new Point(e.X, e.Y);
                curPos = startPos;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                curPos = new Point(e.X, e.Y);
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && dragging)
            {
                dragging = false;
                SelectedRect = Normalize(startPos, curPos);
                if (SelectedRect.Width < 2 || SelectedRect.Height < 2)
                {
                    DialogResult = DialogResult.Cancel; // 太小视为误操作
                }
                else
                {
                    DialogResult = DialogResult.OK;
                }
            }
            base.OnMouseUp(e);
        }

        private static Rectangle Normalize(Point a, Point b)
        {
            int x = Math.Min(a.X, b.X);
            int y = Math.Min(a.Y, b.Y);
            int w = Math.Abs(a.X - b.X);
            int h = Math.Abs(a.Y - b.Y);
            return new Rectangle(x, y, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!dragging) return;
            var rect = Normalize(startPos, curPos);
            using (var pen = new Pen(Color.DodgerBlue, 2))
            {
                pen.DashStyle = DashStyle.Dash;
                e.Graphics.DrawRectangle(pen, rect);
            }
            using (var brush = new SolidBrush(Color.FromArgb(60, Color.DodgerBlue)))
            {
                e.Graphics.FillRectangle(brush, rect);
            }
        }
    }
}
