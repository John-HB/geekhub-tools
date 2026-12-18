using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

// 封面文字预览：3:4 / 16:9 / 1:1 画布，主副标题描边渲染 + 导出 PNG
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // 全局异常兜底，避免闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序出现未处理异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm());
    }
}

public class MainForm : Form
{
    private ComboBox cboRatio;
    private TextBox txtTitle, txtSub;
    private NumericUpDown numSize, numStroke;
    private Button btnMain, btnSub, btnStroke, btnBg;
    private CoverCanvas canvas;
    private Panel stage;
    private Label lblHint;

    private Color cMain = Color.White;
    private Color cSub = Color.FromArgb(255, 242, 214);
    private Color cStroke = Color.FromArgb(60, 40, 30);
    private Color cBg = Color.FromArgb(255, 106, 61);
    private FontFamily fam;

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        Text = "封面文字预览";
        Font = new Font("Microsoft YaHei UI", 9F);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(880, 620);
        Size = new Size(900, 640);
        try { fam = new FontFamily("Microsoft YaHei UI"); }
        catch { fam = FontFamily.GenericSansSerif; }

        var lblRatio = new Label { Text = "画布比例：", AutoSize = true, Location = new Point(15, 25) };
        cboRatio = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(90, 21), Width = 180 };
        cboRatio.Items.AddRange(new object[] { "3:4（1080×1440）", "16:9（1920×1080）", "1:1（1080×1080）" });
        cboRatio.SelectedIndex = 0;
        cboRatio.SelectedIndexChanged += (s, e) => LayoutCanvas();

        var lblTitle = new Label { Text = "主标题（最多 2 行）：", AutoSize = true, Location = new Point(15, 62) };
        txtTitle = new TextBox { Multiline = true, Location = new Point(15, 82), Size = new Size(230, 52) };
        txtTitle.TextChanged += (s, e) => RefreshCanvas();

        var lblSub = new Label { Text = "副标题：", AutoSize = true, Location = new Point(15, 144) };
        txtSub = new TextBox { Location = new Point(15, 164), Width = 230 };
        txtSub.TextChanged += (s, e) => RefreshCanvas();

        var lblSize = new Label { Text = "主标题字号：", AutoSize = true, Location = new Point(15, 200) };
        numSize = new NumericUpDown { Location = new Point(110, 196), Width = 80, Minimum = 30, Maximum = 200, Value = 90 };
        numSize.ValueChanged += (s, e) => RefreshCanvas();
        var lblStroke = new Label { Text = "描边宽度：", AutoSize = true, Location = new Point(15, 232) };
        numStroke = new NumericUpDown { Location = new Point(110, 228), Width = 80, Minimum = 0, Maximum = 20, Value = 8 };
        numStroke.ValueChanged += (s, e) => RefreshCanvas();

        btnMain = ColorButton("主标题色", new Point(15, 262), cMain);
        btnSub = ColorButton("副标题色", new Point(15, 300), cSub);
        btnStroke = ColorButton("描边颜色", new Point(15, 338), cStroke);
        btnBg = ColorButton("背景颜色", new Point(15, 376), cBg);

        var btnExport = new Button { Text = "导出 PNG", Location = new Point(15, 424), Width = 230, Height = 34 };
        btnExport.Click += (s, e) => Export();

        lblHint = new Label { Text = "", AutoSize = true, ForeColor = Color.Firebrick, Location = new Point(15, 470), Size = new Size(230, 60) };

        stage = new Panel { Location = new Point(260, 12), Size = new Size(ClientSize.Width - 272, ClientSize.Height - 24), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BackColor = Color.FromArgb(240, 240, 240) };
        canvas = new CoverCanvas { DrawIt = DrawCover };
        stage.Controls.Add(canvas);
        stage.Resize += (s, e) => LayoutCanvas();

        Controls.AddRange(new Control[] { lblRatio, cboRatio, lblTitle, txtTitle, lblSub, txtSub, lblSize, numSize, lblStroke, numStroke, btnMain, btnSub, btnStroke, btnBg, btnExport, lblHint, stage });
        Load += (s, e) => LayoutCanvas();
    }

    private Button ColorButton(string text, Point loc, Color init)
    {
        var b = new Button { Text = text, Location = loc, Size = new Size(230, 28), BackColor = init, UseVisualStyleBackColor = false, TextAlign = ContentAlignment.MiddleCenter };
        b.Click += (s, e) =>
        {
            using (var dlg = new ColorDialog { FullOpen = true, Color = b.BackColor })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    b.BackColor = dlg.Color;
                    ApplyColors();
                    RefreshCanvas();
                }
            }
        };
        return b;
    }

    private void ApplyColors()
    {
        cMain = btnMain.BackColor;
        cSub = btnSub.BackColor;
        cStroke = btnStroke.BackColor;
        cBg = btnBg.BackColor;
    }

    // 依据比例设置预览画布大小并居中
    private void LayoutCanvas()
    {
        int w = 380, h;
        if (cboRatio.SelectedIndex == 1) h = (int)Math.Round(w * 9.0 / 16.0);
        else if (cboRatio.SelectedIndex == 2) h = w;
        else h = (int)Math.Round(w * 4.0 / 3.0);
        canvas.Size = new Size(w, h);
        canvas.Location = new Point((stage.ClientSize.Width - w) / 2, Math.Max(0, (stage.ClientSize.Height - h) / 2));
    }

    private void RefreshCanvas()
    {
        lblHint.Text = "";
        string t = txtTitle.Text.Trim();
        string[] lines = t.Length == 0 ? new string[0] : t.Replace("\r\n", "\n").Split('\n');
        if (lines.Length > 2) lblHint.Text = "主标题最多两行，超出部分将被忽略";
        canvas.Invalidate();
    }

    // 绘制封面：g 与目标尺寸（预览或导出），字号按 1080 宽基准缩放
    private void DrawCover(Graphics g, int W, int H)
    {
        ApplyColors();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (var bg = new SolidBrush(cBg)) g.FillRectangle(bg, 0, 0, W, H);

        float scale = W / 1080f;
        float fs = (float)numSize.Value * scale;
        float stroke = (float)numStroke.Value * scale;

        string title = txtTitle.Text.Trim();
        if (title.Length > 0)
        {
            string[] lines = title.Replace("\r\n", "\n").Split('\n');
            if (lines.Length > 2) title = lines[0] + "\n" + lines[1];
            var rect = new RectangleF(0.06f * W, 0.16f * H, 0.88f * W, 0.42f * H);
            DrawStroked(g, title, rect, fs, cMain, cStroke, stroke);
        }
        string sub = txtSub.Text.Trim();
        if (sub.Length > 0)
        {
            var rect = new RectangleF(0.10f * W, 0.66f * H, 0.80f * W, 0.14f * H);
            DrawStroked(g, sub, rect, Math.Max(10f, fs * 0.36f), cSub, cStroke, stroke * 0.6f);
        }
    }

    // 描边文字：先画路径描边再填充
    private void DrawStroked(Graphics g, string text, RectangleF rect, float emSize, Color fill, Color outline, float strokeW)
    {
        if (string.IsNullOrEmpty(text)) return;
        using (var path = new GraphicsPath())
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            path.AddString(text, fam, (int)FontStyle.Bold, emSize, rect, sf);
            if (strokeW > 0.01f)
                using (var p = new Pen(outline, strokeW) { LineJoin = LineJoin.Round })
                    g.DrawPath(p, path);
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
        }
    }

    private void Export()
    {
        if (txtTitle.Text.Trim().Length == 0 && txtSub.Text.Trim().Length == 0)
        {
            lblHint.Text = "请至少填写主标题或副标题";
            return;
        }
        lblHint.Text = "";
        Size sz;
        if (cboRatio.SelectedIndex == 1) sz = new Size(1920, 1080);
        else if (cboRatio.SelectedIndex == 2) sz = new Size(1080, 1080);
        else sz = new Size(1080, 1440);

        using (var dlg = new SaveFileDialog { Filter = "PNG 图片|*.png", FileName = "封面_" + cboRatio.Text.Substring(0, 3).Trim() + ".png", AddExtension = true })
        {
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                using (var bmp = new Bitmap(sz.Width, sz.Height))
                using (var g = Graphics.FromImage(bmp))
                {
                    DrawCover(g, sz.Width, sz.Height);
                    bmp.Save(dlg.FileName, ImageFormat.Png);
                }
                MessageBox.Show("已导出：" + dlg.FileName, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

// 双缓冲画布
public class CoverCanvas : Panel
{
    public Action<Graphics, int, int> DrawIt;

    public CoverCanvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (DrawIt != null) DrawIt(e.Graphics, ClientSize.Width, ClientSize.Height);
    }
}
