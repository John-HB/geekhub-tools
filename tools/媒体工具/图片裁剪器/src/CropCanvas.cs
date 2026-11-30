using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// 裁剪画布：绘制图片 + 选区（虚线框/四角手柄/暗色遮罩），选区以图像像素坐标存储
class CropCanvas : Panel
{
    public Image Img;
    public double Zoom = 1.0;
    public int OX, OY;                      // 图像原点在控件内的偏移
    public Rectangle Sel = Rectangle.Empty; // 图像像素坐标

    int _mode;      // 0 空闲 / 1 新建 / 2 移动 / 3 NW / 4 NE / 5 SW / 6 SE
    Point _dragImg; // 按下时的图像坐标
    Rectangle _selStart;

    public event Action SelChanged;

    public CropCanvas()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(40, 40, 46);
        MouseEnter += (s, e) => Focus(); // 悬停即取焦点，让滚轮缩放生效
    }

    public bool HasSel { get { return Sel.Width > 1 && Sel.Height > 1; } }

    public void FitImage()
    {
        if (Img == null) return;
        double zx = (ClientSize.Width - 24.0) / Img.Width;
        double zy = (ClientSize.Height - 24.0) / Img.Height;
        Zoom = Math.Max(0.02, Math.Min(8.0, Math.Min(zx, zy)));
        OX = (int)Math.Round((ClientSize.Width - Img.Width * Zoom) / 2.0);
        OY = (int)Math.Round((ClientSize.Height - Img.Height * Zoom) / 2.0);
        Sel = Rectangle.Empty;
        Invalidate();
        RaiseSel();
    }

    Point ToImg(Point p)
    {
        return new Point((int)Math.Round((p.X - OX) / Zoom), (int)Math.Round((p.Y - OY) / Zoom));
    }

    Rectangle SelScreen()
    {
        return Rectangle.Round(new RectangleF(
            (float)(OX + Sel.X * Zoom), (float)(OY + Sel.Y * Zoom),
            (float)(Sel.Width * Zoom), (float)(Sel.Height * Zoom)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        if (Img != null)
        {
            g.InterpolationMode = Zoom >= 1 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float iw = (float)(Img.Width * Zoom), ih = (float)(Img.Height * Zoom);
            g.DrawImage(Img, new RectangleF(OX, OY, iw, ih));
            if (HasSel)
            {
                var r = SelScreen();
                float imgL = OX, imgT = OY, imgR = OX + iw, imgB = OY + ih;
                // 选区外半透明遮罩
                using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                {
                    g.FillRectangle(b, imgL, imgT, iw, r.Top - imgT);
                    g.FillRectangle(b, imgL, r.Bottom, iw, imgB - r.Bottom);
                    g.FillRectangle(b, imgL, r.Top, r.Left - imgL, r.Height);
                    g.FillRectangle(b, r.Right, r.Top, imgR - r.Right, r.Height);
                }
                using (var pen = new Pen(Color.White) { DashStyle = DashStyle.Dash })
                    g.DrawRectangle(pen, r);
                foreach (var hp in HandlePts(r))
                    g.FillRectangle(Brushes.White, hp.X - 4, hp.Y - 4, 8, 8);
            }
        }
        base.OnPaint(e);
    }

    Point[] HandlePts(Rectangle r)
    {
        return new[]
        {
            new Point(r.Left, r.Top), new Point(r.Right, r.Top),
            new Point(r.Left, r.Bottom), new Point(r.Right, r.Bottom)
        };
    }

    int HitTest(Point p)
    {
        if (!HasSel) return 1;
        var r = SelScreen();
        var hs = HandlePts(r);
        for (int i = 0; i < 4; i++)          // 与 _mode 3..6 对应：NW NE SW SE
            if (Math.Abs(p.X - hs[i].X) <= 6 && Math.Abs(p.Y - hs[i].Y) <= 6) return 3 + i;
        if (r.Contains(p)) return 2;
        return 1;
    }

    static Rectangle Norm(Point a, Point b)
    {
        return new Rectangle(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
                             Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    Point ClampImg(Point p)
    {
        return new Point(Math.Max(0, Math.Min(p.X, Img.Width)),
                         Math.Max(0, Math.Min(p.Y, Img.Height)));
    }

    void MoveSel(int dx, int dy)
    {
        int x = Math.Max(0, Math.Min(Sel.X + dx, Img.Width - Sel.Width));
        int y = Math.Max(0, Math.Min(Sel.Y + dy, Img.Height - Sel.Height));
        Sel = new Rectangle(x, y, Sel.Width, Sel.Height);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Img == null || e.Button != MouseButtons.Left) return;
        _mode = HitTest(e.Location);
        _dragImg = ClampImg(ToImg(e.Location));
        _selStart = Sel;
        Capture = true;
        if (_mode == 1)
        {
            Sel = new Rectangle(_dragImg, Size.Empty);
            Invalidate();
            RaiseSel();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Img == null) return;
        if (_mode == 0)
        {
            int hit = HitTest(e.Location);
            Cursor = hit >= 3 ? (hit == 3 || hit == 6 ? Cursors.SizeNWSE : Cursors.SizeNESW)
                   : hit == 2 ? Cursors.SizeAll : Cursors.Cross;
            return;
        }
        var ip = ClampImg(ToImg(e.Location));
        switch (_mode)
        {
            case 1: Sel = Norm(_dragImg, ip); break;
            case 2: MoveSel(ip.X - _dragImg.X, ip.Y - _dragImg.Y); break;
            case 3: Sel = Norm(ip, new Point(_selStart.Right, _selStart.Bottom)); break;
            case 4: Sel = Norm(ip, new Point(_selStart.Left, _selStart.Bottom)); break;
            case 5: Sel = Norm(ip, new Point(_selStart.Right, _selStart.Top)); break;
            case 6: Sel = Norm(ip, new Point(_selStart.Left, _selStart.Top)); break;
        }
        Invalidate();
        RaiseSel();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_mode != 0)
        {
            if (_mode == 1 && !HasSel) Sel = Rectangle.Empty; // 单击空白清除选区
            _mode = 0;
            Capture = false;
            Invalidate();
            RaiseSel();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Cursor = Cursors.Default;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Img == null) return;
        double old = Zoom;
        double z = Math.Max(0.02, Math.Min(8.0, old * (e.Delta > 0 ? 1.25 : 0.8)));
        if (Math.Abs(z - old) < 0.0001) return;
        // 以光标为中心缩放
        double ix = (e.X - OX) / old, iy = (e.Y - OY) / old;
        Zoom = z;
        OX = (int)Math.Round(e.X - ix * z);
        OY = (int)Math.Round(e.Y - iy * z);
        Invalidate();
        var h = e as HandledMouseEventArgs;
        if (h != null) h.Handled = true;
    }

    void RaiseSel()
    {
        var h = SelChanged;
        if (h != null) h();
    }
}
