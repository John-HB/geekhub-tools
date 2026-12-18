using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public static class Program
{
    const int DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4;

    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);

    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    /// 开启高 DPI 感知：不交给系统位图拉伸，文字才是原生像素渲染
    static void EnableHighDpi()
    {
        try { if (SetProcessDpiAwarenessContext(new IntPtr(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))) return; }
        catch { }
        try { SetProcessDPIAware(); } catch { }
    }

    [STAThread]
    static void Main()
    {
        EnableHighDpi();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += Kit.GlobalException;
        AppDomain.CurrentDomain.UnhandledException += Kit.DomainException;
        Application.Run(new MainForm());
    }
}

/// 网格热力图：每个格子代表一个 IP，颜色代表延迟档位
public sealed class HeatPanel : Panel
{
    public string Prefix = "";
    public int StartOctet = 1;
    public int[] Ms = new int[0];        // -1 超时 -2 不可达 -99 未扫描
    public int Cols = 32;
    public bool ShowMs = true;

    int hover = -1;

    public HeatPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        BorderStyle = BorderStyle.FixedSingle;
    }

    /// 当前 DPI 的像素缩放比（1.0 = 100%）
    float PixelScale
    {
        get
        {
            try { using (Graphics g = CreateGraphics()) return Math.Max(1F, g.DpiX / 96F); }
            catch { return 1F; }
        }
    }

    /// 计算某个格子的矩形，同时输出总行数
    public Rectangle CellRect(int index, out int rows)
    {
        int cols = Math.Max(1, Cols);
        rows = Math.Max(1, (int)Math.Ceiling(Ms.Length / (double)cols));
        int pad = 6;
        int cw = Math.Max(10, (ClientSize.Width - pad * 2) / cols);
        int ch = Math.Max(10, (ClientSize.Height - pad * 2) / rows);
        int r = index / cols, c = index % cols;
        return new Rectangle(pad + c * cw, pad + r * ch, Math.Max(4, cw - 3), Math.Max(4, ch - 3));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        float s = PixelScale;

        if (Ms.Length == 0)
        {
            using (Font f0 = new Font("Microsoft YaHei UI", 12F))
                TextRenderer.DrawText(g, "输入网段后点「开始扫描」", f0, new Point(20, 20), Color.Gray);
            return;
        }

        int rows;
        Rectangle first = CellRect(0, out rows);
        int cw = first.Width;
        int ch = first.Height;

        // 字号用磅值，进程已开启 DPI 感知，按物理尺寸渲染，不会发虚
        float ipSize = cw >= 92 ? 13F : (cw >= 70 ? 11.5F : (cw >= 52 ? 10F : 9F));
        float msSize = cw >= 92 ? 10.5F : (cw >= 70 ? 9.5F : 8.5F);
        bool twoLine = ch >= (int)(40 * s) && ShowMs;

        using (Font ipFont = new Font("Microsoft YaHei UI", ipSize, FontStyle.Bold, GraphicsUnit.Point))
        using (Font msFont = new Font("Microsoft YaHei UI", msSize, FontStyle.Regular, GraphicsUnit.Point))
        using (Pen edge = new Pen(Color.FromArgb(35, 0, 0, 0), Math.Max(1F, s)))
        {
            TextFormatFlags baseFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            for (int i = 0; i < Ms.Length; i++)
            {
                Rectangle rc = CellRect(i, out rows);
                Color fill, txt;
                FillFor(Ms[i], out fill, out txt);
                using (SolidBrush b = new SolidBrush(fill)) g.FillRectangle(b, rc);
                g.DrawRectangle(edge, rc);

                string ip = "." + (StartOctet + i);

                if (twoLine)
                {
                    int half = rc.Height / 2;
                    Rectangle r1 = new Rectangle(rc.X, rc.Y + 1, rc.Width, half - 1);
                    Rectangle r2 = new Rectangle(rc.X, rc.Y + half - 1, rc.Width, half - 1);
                    TextRenderer.DrawText(g, ip, ipFont, r1, txt, baseFlags | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, MsText(Ms[i], true), msFont, r2, txt, baseFlags | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    TextRenderer.DrawText(g, ip, ipFont, rc, txt, baseFlags | TextFormatFlags.VerticalCenter);
                }
            }

            if (hover >= 0 && hover < Ms.Length)
            {
                Rectangle rc = CellRect(hover, out rows);
                using (Pen hp2 = new Pen(Color.FromArgb(40, 40, 40), Math.Max(1F, s)))
                using (Pen hp = new Pen(Color.White, Math.Max(1.5F, 2F * s)))
                {
                    g.DrawRectangle(hp2, rc);
                    Rectangle inner = Rectangle.Inflate(rc, -(int)(2 * s), -(int)(2 * s));
                    if (inner.Width > 4 && inner.Height > 4) g.DrawRectangle(hp, inner);
                }
            }
        }
    }

    /// 延迟文本；紧凑模式只显示数字，单位 ms 由图例说明
    public static string MsText(int ms, bool compact)
    {
        if (ms == -99) return compact ? "—" : "未测";
        if (ms == -1) return "超时";
        if (ms == -2) return "不可达";
        return compact ? ms + "" : ms + " ms";
    }

    public static void FillFor(int ms, out Color fill, out Color text)
    {
        if (ms == -99) { fill = Color.FromArgb(240, 242, 245); text = Color.FromArgb(120, 128, 140); return; }
        if (ms < 0) { fill = ms == -1 ? Color.FromArgb(239, 68, 68) : Color.FromArgb(153, 27, 27); text = Color.White; return; }
        if (ms <= 30) { fill = Color.FromArgb(34, 197, 94); text = Color.White; return; }
        if (ms <= 80) { fill = Color.FromArgb(132, 204, 22); text = Color.FromArgb(24, 40, 8); return; }
        if (ms <= 150) { fill = Color.FromArgb(250, 204, 21); text = Color.FromArgb(60, 45, 0); return; }
        fill = Color.FromArgb(249, 115, 22); text = Color.White;
    }

    /// 取某坐标命中的地址序号，-1 表示没有
    public int HitTest(Point p)
    {
        if (Ms.Length == 0) return -1;
        int rows;
        int cols = Math.Max(1, Cols);
        int count = Math.Min(Ms.Length, cols * Math.Max(1, (int)Math.Ceiling(Ms.Length / (double)cols)));
        for (int i = 0; i < count; i++)
        {
            if (CellRect(i, out rows).Contains(p)) return i;
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = HitTest(e.Location);
        Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        if (idx != hover) { hover = idx; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hover != -1) { hover = -1; Invalidate(); }
    }
}

public sealed class MainForm : Form
{
    TextBox net;
    NumericUpDown from, to, timeout, conc, colsBox;
    CheckBox showMs;
    Label err, stat, legend, hover;
    HeatPanel heat;
    Button btnStart, btnStop, btnExport, btnCopy;
    int[] result = new int[0];
    string[] hosts = new string[0];
    CancellationTokenSource cts;
    bool running;
    float ui = 1F;

    /// 逻辑坐标转物理像素，整窗按屏幕缩放比放大一次，保证清晰不模糊
    int P(int v) { return (int)Math.Round(v * ui); }

    public MainForm()
    {
            // 从exe资源提取图标设到窗口(任务栏/标题栏)
            try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
        UiSkin.Skin(this);
        Text = "群Ping扫描";
        AutoScaleMode = AutoScaleMode.None;   // 关闭自动缩放，避免二次拉伸造成发虚
        Font = Kit.UiFont;
        ui = 1F;                              // 按屏幕物理像素直接布局，字号用磅值随 DPI 自动变清晰

        ClientSize = new Size(P(1220), P(742));
        MinimumSize = new Size(P(980), P(560));
        StartPosition = FormStartPosition.CenterScreen;

        // 第一行：网段与扫描参数
        Controls.Add(Kit.Label("网段", P(16), P(22), P(40), P(26)));
        net = Kit.TextBox(DetectLocalPrefix(), P(60), P(18), P(196), false); Controls.Add(net);
        Controls.Add(Kit.Label("范围 .", P(272), P(22), P(52), P(26)));
        from = Kit.Number(1m, 1, 254, 0, P(328), P(18), P(66)); Controls.Add(from);
        Controls.Add(Kit.Label("~", P(400), P(22), P(14), P(26)));
        to = Kit.Number(254m, 1, 254, 0, P(418), P(18), P(66)); Controls.Add(to);
        Controls.Add(Kit.Label("超时 ms", P(500), P(22), P(62), P(26)));
        timeout = Kit.Number(300m, 50, 3000, 0, P(568), P(18), P(76)); Controls.Add(timeout);
        Controls.Add(Kit.Label("并发", P(658), P(22), P(36), P(26)));
        conc = Kit.Number(48m, 1, 256, 0, P(698), P(18), P(66)); Controls.Add(conc);
        Controls.Add(Kit.Label("列数", P(778), P(22), P(36), P(26)));
        colsBox = Kit.Number(32m, 8, 64, 0, P(818), P(18), P(58)); Controls.Add(colsBox);
        showMs = new CheckBox();
        showMs.Text = "显示延迟";
        showMs.Checked = true;
        showMs.Location = new Point(P(888), P(20));
        showMs.Size = new Size(P(100), P(26));
        showMs.Font = Kit.UiFont;
        showMs.CheckedChanged += delegate { heat.ShowMs = showMs.Checked; heat.Invalidate(); };
        Controls.Add(showMs);

        // 第二行：动作按钮与统计
        err = Kit.ErrorLabel(P(16), P(54), P(1188)); Controls.Add(err);
        btnStart = Kit.Button("开始扫描", P(16), P(84), P(110), StartScan); Controls.Add(btnStart);
        btnStop = Kit.Button("停止", P(138), P(84), P(84), StopScan); Controls.Add(btnStop);
        btnStop.Enabled = false;
        btnExport = Kit.Button("导出 CSV", P(234), P(84), P(104), ExportCsv); Controls.Add(btnExport);
        btnCopy = Kit.Button("复制可通 IP", P(350), P(84), P(118), CopyAlive); Controls.Add(btnCopy);

        stat = Kit.Label("", P(486), P(88), P(718), P(26));
        stat.ForeColor = Color.FromArgb(64, 72, 84);
        stat.Font = new Font(Kit.UiFont.FontFamily, 10F, FontStyle.Bold);
        Controls.Add(stat);

        // 热力图与底部区（位置由 LayoutUi 统一计算，避免锚点二次拉伸）
        heat = new HeatPanel();
        heat.Cols = 32;
        Controls.Add(heat);

        hover = Kit.Label("把鼠标移到格子上可查看完整 IP 与延迟", 0, 0, 10, 10);
        hover.ForeColor = Color.FromArgb(88, 96, 108);
        Controls.Add(hover);

        bar = new Panel();
        bar.Paint += DrawLegend;
        Controls.Add(bar);

        legend = Kit.Label("", 0, 0, 10, 10);
        legend.ForeColor = Color.FromArgb(96, 104, 116);
        Controls.Add(legend);

        colsBox.ValueChanged += delegate { heat.Cols = (int)colsBox.Value; heat.Invalidate(); };

        Reset();
        LayoutUi();
    }

    Panel bar;

    /// 按客户区大小摆放热力图与底部说明，窗口缩放时自动重排
    void LayoutUi()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        int left = P(16), span = Math.Max(P(200), w - P(32));
        int bottomLegend = P(8), bottomBar = P(44), bottomHover = P(80);
        int heatH = Math.Max(P(120), h - P(118) - P(104));

        heat.SetBounds(left, P(118), span, heatH);
        hover.SetBounds(left, h - bottomHover, span, P(26));
        bar.SetBounds(left, h - bottomBar, span, P(30));
        legend.SetBounds(left, h - bottomLegend - P(26), span, P(26));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (heat != null && bar != null) LayoutUi();
    }

    /// 拼出某个格子的完整 IP
    string FullIp(int i)
    {
        string prefix = net.Text.Trim().TrimEnd('.');
        if (prefix.Split('.').Length == 4) prefix = prefix.Substring(0, prefix.LastIndexOf('.'));
        return prefix + "." + hosts[i];
    }

    /// 延迟档位名称
    static string Grade(int ms)
    {
        if (ms <= 30) return "优秀";
        if (ms <= 80) return "良好";
        if (ms <= 150) return "偏高";
        return "较慢";
    }

    /// 取本机第一个可用的 IPv4 前三段作为默认网段，取不到时退回示例网段
    static string DetectLocalPrefix()
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                    string s = ua.Address.ToString();
                    if (s.StartsWith("127.") || s.StartsWith("169.254.")) continue;
                    string[] p = s.Split('.');
                    if (p.Length != 4) continue;
                    return p[0] + "." + p[1] + "." + p[2];
                }
            }
            return "172.100.100";
        }
        catch { return "172.100.100"; }
    }

    void Reset()
    {
        int n = (int)to.Value - (int)from.Value + 1;
        if (n < 1) n = 0;
        result = new int[n];
        hosts = new string[n];
        for (int i = 0; i < n; i++) { result[i] = -99; hosts[i] = (int)from.Value + i + ""; }
        heat.Ms = result;
        heat.StartOctet = (int)from.Value;
        heat.Invalidate();
        stat.Text = "未扫描，共 " + n + " 个地址";
        legend.Text = "绿 ≤30ms   黄绿 31–80ms   黄 81–150ms   橙 >150ms   红 超时   深红 不可达   灰 未测（格子内数字单位 ms）";
    }

    async void StartScan(object sender, EventArgs e)
    {
        if (running) return;
        Kit.SetError(err, "");
        string prefix = net.Text.Trim();
        if (!ValidPrefix(prefix)) { Kit.SetError(err, "网段格式应为 172.100.100 这样的前三段，或带最后一段的完整起始地址。"); return; }
        prefix = prefix.TrimEnd('.');
        if (prefix.Split('.').Length == 4) prefix = prefix.Substring(0, prefix.LastIndexOf('.'));
        if ((int)from.Value > (int)to.Value) { Kit.SetError(err, "起始地址不能大于结束地址。"); return; }

        Reset();
        heat.Prefix = prefix;
        running = true;
        btnStart.Enabled = false;
        btnStop.Enabled = true;
        cts = new CancellationTokenSource();
        int total = result.Length;
        int done = 0, alive = 0;
        long sum = 0;
        int fastest = int.MaxValue, slowest = -1;
        DateTime t0 = DateTime.Now;
        stat.Text = "扫描中 0/" + total + " …";
        int thr = (int)conc.Value, toMs = (int)timeout.Value;
        SemaphoreSlim gate = new SemaphoreSlim(thr);
        List<Task> tasks = new List<Task>();
        try
        {
            for (int i = 0; i < total; i++)
            {
                if (cts.IsCancellationRequested) break;
                await gate.WaitAsync();
                int idx = i;
                string host = prefix + "." + hosts[idx];
                tasks.Add(Task.Run(async () =>
                {
                    int ms;
                    try
                    {
                        using (Ping p = new Ping())
                        {
                            PingReply rep = await p.SendPingAsync(host, toMs);
                            if (rep != null && rep.Status == IPStatus.Success) ms = (int)Math.Max(0, Math.Min(9999, rep.RoundtripTime));
                            else ms = rep != null && (rep.Status == IPStatus.TimedOut) ? -1 : -2;
                        }
                    }
                    catch { ms = -2; }
                    finally { gate.Release(); }
                    result[idx] = ms;
                    Interlocked.Increment(ref done);
                    if (ms >= 0)
                    {
                        Interlocked.Increment(ref alive);
                        Interlocked.Add(ref sum, ms);
                        if (ms < fastest) fastest = ms;
                        if (ms > slowest) slowest = ms;
                    }
                    if ((done & 3) == 0 || done == total)
                    {
                        int d = done, a = alive; long s2 = sum;
                        try
                        {
                            BeginInvoke((Action)(() =>
                            {
                                heat.Invalidate();
                                double avg = a > 0 ? s2 / (double)a : 0;
                                stat.Text = "扫描中 " + d + "/" + total + "   可通 " + a + "   平均 " + (a > 0 ? avg.ToString("0") + " ms" : "—");
                            }));
                        }
                        catch { }
                    }
                }));
            }
            await Task.WhenAll(tasks);
        }
        catch (Exception ex)
        {
            Kit.SetError(err, "扫描中断：" + ex.Message);
        }
        finally
        {
            running = false;
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            heat.Invalidate();
            double avg2 = alive > 0 ? sum / (double)alive : 0;
            double sec = (DateTime.Now - t0).TotalSeconds;
            stat.Text = "完成：可通 " + alive + "/" + total + "，平均 " + (alive > 0 ? avg2.ToString("0") + " ms" : "—") +
                (fastest != int.MaxValue ? "，最快 " + fastest + " ms，最慢 " + slowest + " ms" : "") + "，耗时 " + sec.ToString("0.0") + " 秒";
        }
    }

    /// 校验网段格式
    static bool ValidPrefix(string s)
    {
        s = s.Trim().TrimEnd('.');
        string[] p = s.Split('.');
        if (p.Length < 3 || p.Length > 4) return false;
        foreach (string x in p)
        {
            int v;
            if (!int.TryParse(x, out v) || v < 0 || v > 255) return false;
        }
        return true;
    }

    void StopScan(object sender, EventArgs e)
    {
        if (cts != null && !cts.IsCancellationRequested) cts.Cancel();
        stat.Text = "已停止，已完成的格子保留结果";
    }

    void CopyAlive(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (result.Length == 0) { Kit.SetError(err, "还没有扫描结果。"); return; }
        StringBuilder sb = new StringBuilder();
        int n = 0;
        for (int i = 0; i < result.Length; i++) if (result[i] >= 0) { sb.AppendLine(FullIp(i)); n++; }
        if (sb.Length == 0) { Kit.SetError(err, "本次扫描没有可通的地址。"); return; }
        Clipboard.SetText(sb.ToString());
        Kit.SetError(err, "已复制可通 IP " + n + " 个到剪贴板。");
    }

    void ExportCsv(object sender, EventArgs e)
    {
        Kit.SetError(err, "");
        if (result.Length == 0) { Kit.SetError(err, "还没有扫描结果。"); return; }
        SaveFileDialog dlg = new SaveFileDialog();
        dlg.Filter = "CSV 文件|*.csv";
        dlg.FileName = "ping_" + net.Text.Trim().Replace('.', '-') + "_" + DateTime.Now.ToString("HHmmss") + ".csv";
        if (dlg.ShowDialog() != DialogResult.OK) return;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("IP,状态,延迟ms,档位");
        for (int i = 0; i < result.Length; i++)
        {
            int ms = result[i];
            string st = ms >= 0 ? "可通" : (ms == -1 ? "超时" : (ms == -2 ? "不可达" : "未扫描"));
            string lv = ms < 0 ? "—" : Grade(ms);
            sb.AppendLine(FullIp(i) + "," + st + "," + (ms >= 0 ? ms.ToString() : "") + "," + lv);
        }
        File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
        Kit.SetError(err, "已导出：" + dlg.FileName);
    }

    /// 画图例色块
    void DrawLegend(object sender, PaintEventArgs e)
    {
        int[] samples = new int[] { 10, 60, 120, 300, -1, -2, -99 };
        string[] names = new string[] { "≤30ms", "31–80ms", "81–150ms", ">150ms", "超时", "不可达", "未测" };
        int x = P(2);
        using (Font f = new Font("Microsoft YaHei UI", 9.5F))
        {
            for (int i = 0; i < samples.Length; i++)
            {
                Color fill, txt;
                HeatPanel.FillFor(samples[i], out fill, out txt);
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillRectangle(b, x, P(6), P(24), P(16));
                e.Graphics.DrawRectangle(Pens.Gainsboro, x, P(6), P(24), P(16));
                TextRenderer.DrawText(e.Graphics, names[i], f, new Point(x + P(30), P(5)), Color.FromArgb(64, 72, 84));
                x += P(36) + TextRenderer.MeasureText(names[i], f).Width + P(20);
            }
        }
    }
}
