using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

// GeekHub 统一双主题皮肤：跟随系统深色/浅色自动切换
// 深色：深邃夜空 + 紫罗兰强调；浅色：清爽现代 + 紫罗兰强调
// v2：动态 ForeColor 监听 + 亮度兜底，解决"运行时改色后看不清"的问题
internal static class UiSkin
{
    // ===== 主题检测 =====
    public static bool IsDark
    {
        get
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v != null) return (int)v == 0;
                    }
                }
            }
            catch { }
            return false; // 默认浅色
        }
    }

    // ===== 调色板（深色/浅色两套）=====
    public static Color Page    { get { return IsDark ? Color.FromArgb(15, 17, 23)   : Color.FromArgb(242, 245, 250); } }
    public static Color Surface { get { return IsDark ? Color.FromArgb(29, 33, 48)   : Color.White; } }
    public static Color Ink     { get { return IsDark ? Color.FromArgb(230, 233, 242) : Color.FromArgb(45, 55, 70); } }
    public static Color Muted   { get { return IsDark ? Color.FromArgb(153, 160, 181) : Color.FromArgb(110, 120, 135); } }
    public static Color Line    { get { return IsDark ? Color.FromArgb(52, 59, 78)    : Color.FromArgb(206, 214, 226); } }
    public static Color Head    { get { return IsDark ? Color.FromArgb(24, 28, 40)    : Color.FromArgb(228, 236, 247); } }
    public static Color Hover   { get { return IsDark ? Color.FromArgb(36, 42, 61)    : Color.FromArgb(232, 240, 252); } }
    public static Color Press   { get { return IsDark ? Color.FromArgb(48, 56, 80)    : Color.FromArgb(214, 228, 248); } }
    public static Color Accent  { get { return Color.FromArgb(124, 92, 255); } }   // 紫罗兰
    public static Color AccentSoft { get { return IsDark ? Color.FromArgb(40, 36, 70) : Color.FromArgb(235, 231, 255); } }
    public static Color Danger  { get { return IsDark ? Color.FromArgb(255, 110, 110) : Color.FromArgb(200, 40, 55); } }
    public static Color Ok      { get { return IsDark ? Color.FromArgb(74, 222, 168) : Color.FromArgb(16, 122, 62); } }
    public static Color Warn    { get { return IsDark ? Color.FromArgb(251, 156, 66) : Color.FromArgb(180, 83, 9); } }
    public static Color Info    { get { return IsDark ? Color.FromArgb(112, 170, 255) : Color.FromArgb(37, 99, 235); } }

    private static bool _applying = false;
    private static readonly HashSet<Control> _hooked = new HashSet<Control>();

    // ===== 入口：给窗体套皮 =====
    public static void Skin(Form f)
    {
        f.Load += delegate { try { Polish(f); } catch { } };
        f.Shown += delegate { try { Polish(f); } catch { } };
        // 消息循环空闲后再补一次，覆盖构造/ Load 里较晚发生的设置
        f.Shown += delegate { try { f.BeginInvoke((Action)(() => { try { Polish(f); } catch { } })); } catch { } };
    }

    public static void Polish(Control root)
    {
        Form fm = root as Form;
        if (fm != null && ShouldRepaint(fm.BackColor))
        {
            fm.BackColor = Page;
        }
        Walk(root);
    }

    private static bool IsOldPage(Color c)
    {
        return c == Color.FromArgb(242, 245, 250);
    }

    private static void Walk(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            try { Style(c); } catch { }   // 单个控件出错不影响其余控件
            Walk(c);
        }
    }

    private static bool Plain(Color c)
    {
        if (c.IsEmpty) return true;
        return c == SystemColors.Control || c == SystemColors.Window || c == SystemColors.ButtonFace || c == SystemColors.AppWorkspace
            || c == Color.White || c == Color.FromArgb(242, 245, 250) || c == Color.FromArgb(244, 247, 250);
    }

    // 背景是否需要重绘为当前主题底色：白名单 + 亮度判断（覆盖 WhiteSmoke 等自定义浅色）
    private static bool ShouldRepaint(Color c)
    {
        if (Plain(c)) return true;
        try
        {
            if (c.A > 200)
            {
                float b = c.GetBrightness();
                if (IsDark && b > 0.62f) return true;    // 深色模式：浅背景 -> 深底
                if (!IsDark && b < 0.28f) return true;   // 浅色模式：过暗背景 -> 浅底
            }
        }
        catch { }
        return false;
    }

    private static bool PlainText(Color c)
    {
        return c.IsEmpty || c == SystemColors.ControlText || c == SystemColors.WindowText || c == SystemColors.GrayText || c == Color.Black;
    }

    // ===== 文字颜色映射（语义优先 + 亮度兜底）=====
    private static Color MapTextColor(Color c)
    {
        // 1) 语义色：绿=好、红=危险、橙=警告、蓝=信息/强调
        if (c == Color.Red || c == Color.Crimson || c == Color.DarkRed || c == Color.Maroon) return Danger;
        if (c == Color.Green || c == Color.DarkGreen || c == Color.ForestGreen || c == Color.SeaGreen) return Ok;
        if (c == Color.OrangeRed || c == Color.Orange || c == Color.DarkOrange) return Warn;
        if (c == Color.DodgerBlue || c == Color.Blue || c == Color.RoyalBlue || c == Color.SteelBlue || c == Color.Navy) return Info;
        if (c == Color.DarkSlateBlue || c == Color.MediumPurple || c == Color.Purple) return IsDark ? Color.FromArgb(180, 160, 255) : Color.FromArgb(91, 33, 182);

        // 2) 中性色
        if (PlainText(c) || c == Color.DarkSlateGray || c == Color.DarkBlue) return Ink;
        if (c == Color.Gray || c == Color.DimGray || c == Color.LightGray) return Muted;

        // 3) 亮度兜底：深色模式下把过暗的文字提亮；浅色模式下把过白的文字压暗
        try
        {
            if (c.A > 200)
            {
                float b = c.GetBrightness();
                if (IsDark && b < 0.40f) return Ink;
                if (!IsDark && b > 0.90f) return Ink;
            }
        }
        catch { }
        return c;
    }

    private static void Style(Control c)
    {
        Button b = c as Button;
        if (b != null)
        {
            if (b.FlatStyle == FlatStyle.System || b.FlatStyle == FlatStyle.Standard)
            {
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Line;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.MouseOverBackColor = Hover;
                b.FlatAppearance.MouseDownBackColor = Press;
                if (ShouldRepaint(b.BackColor) || b.BackColor == Surface) b.BackColor = Surface;
                if (PlainText(b.ForeColor)) b.ForeColor = Ink;
                b.Cursor = Cursors.Hand;
            }
            return;
        }
        Label l = c as Label;
        if (l != null)
        {
            if (ShouldRepaint(l.BackColor) && l.Parent != null) l.BackColor = l.Parent.BackColor;
            ApplyLabelColor(l);
            // 监听动态改色：工具在运行时给 Label 换颜色时立即重新映射
            if (!_hooked.Contains(l))
            {
                _hooked.Add(l);
                l.ForeColorChanged += delegate
                {
                    if (_applying) return;
                    ApplyLabelColor(l);
                };
            }
            return;
        }
        LinkLabel ll = c as LinkLabel;
        if (ll != null)
        {
            ll.LinkColor = IsDark ? Color.FromArgb(148, 163, 255) : Color.FromArgb(67, 56, 202);
            return;
        }
        TextBoxBase tb = c as TextBoxBase;
        if (tb != null)
        {
            if (ShouldRepaint(tb.BackColor) || tb.BackColor == Surface)
            {
                tb.BackColor = Surface;
                if (PlainText(tb.ForeColor)) tb.ForeColor = Ink;
                tb.BorderStyle = BorderStyle.FixedSingle;
            }
            return;
        }
        ListView lv = c as ListView;
        if (lv != null)
        {
            if (ShouldRepaint(lv.BackColor)) lv.BackColor = Surface;
            if (PlainText(lv.ForeColor)) lv.ForeColor = Ink;
            lv.BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        DataGridView dv = c as DataGridView;
        if (dv != null)
        {
            if (dv.BackgroundColor.IsEmpty || dv.BackgroundColor == SystemColors.AppWorkspace || dv.BackgroundColor == SystemColors.Control || dv.BackgroundColor == Color.White || dv.BackgroundColor == Color.FromArgb(244, 247, 250))
                dv.BackgroundColor = Surface;
            dv.GridColor = Line;
            dv.EnableHeadersVisualStyles = false;
            dv.ColumnHeadersDefaultCellStyle.BackColor = Head;
            dv.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            dv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Head;
            dv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            dv.DefaultCellStyle.BackColor = Surface;
            dv.DefaultCellStyle.ForeColor = Ink;
            dv.DefaultCellStyle.SelectionBackColor = Hover;
            dv.DefaultCellStyle.SelectionForeColor = Ink;
            dv.RowHeadersDefaultCellStyle.BackColor = Head;
            dv.RowHeadersDefaultCellStyle.ForeColor = Ink;
            if (dv.AlternatingRowsDefaultCellStyle.BackColor == Color.White || dv.AlternatingRowsDefaultCellStyle.BackColor == Color.FromArgb(244, 247, 250) || dv.AlternatingRowsDefaultCellStyle.BackColor.IsEmpty)
                dv.AlternatingRowsDefaultCellStyle.BackColor = IsDark ? Color.FromArgb(24, 28, 40) : Color.FromArgb(244, 247, 250);
            return;
        }
        ComboBox cb = c as ComboBox;
        if (cb != null)
        {
            if (cb.FlatStyle == FlatStyle.System || cb.FlatStyle == FlatStyle.Standard) cb.FlatStyle = FlatStyle.Flat;
            if (ShouldRepaint(cb.BackColor)) cb.BackColor = Surface;
            if (PlainText(cb.ForeColor)) cb.ForeColor = Ink;
            return;
        }
        ListBox lb = c as ListBox;
        if (lb != null)
        {
            if (ShouldRepaint(lb.BackColor)) lb.BackColor = Surface;
            if (PlainText(lb.ForeColor)) lb.ForeColor = Ink;
            lb.BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        TreeView tv = c as TreeView;
        if (tv != null)
        {
            if (ShouldRepaint(tv.BackColor)) tv.BackColor = Surface;
            if (PlainText(tv.ForeColor)) tv.ForeColor = Ink;
            tv.BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        GroupBox gb = c as GroupBox;
        if (gb != null)
        {
            if (PlainText(gb.ForeColor)) gb.ForeColor = Ink;
            return;
        }
        CheckBox chk = c as CheckBox;
        if (chk != null)
        {
            if (PlainText(chk.ForeColor)) chk.ForeColor = Ink;
            return;
        }
        RadioButton rb = c as RadioButton;
        if (rb != null)
        {
            if (PlainText(rb.ForeColor)) rb.ForeColor = Ink;
            return;
        }
        SplitContainer sc = c as SplitContainer;
        if (sc != null)
        {
            if (ShouldRepaint(sc.BackColor)) sc.BackColor = Page;
            return;
        }
        TabControl tc = c as TabControl;
        if (tc != null)
        {
            tc.Appearance = TabAppearance.Normal;
            if (PlainText(tc.ForeColor)) tc.ForeColor = Ink;
            foreach (TabPage tp in tc.TabPages)
            {
                if (ShouldRepaint(tp.BackColor)) tp.BackColor = Page;
            }
            return;
        }
        Panel p = c as Panel;
        if (p != null)
        {
            if (ShouldRepaint(p.BackColor)) p.BackColor = Page;
            return;
        }
        StatusStrip ss = c as StatusStrip;
        if (ss != null)
        {
            ss.BackColor = Head;
            ss.ForeColor = Ink;
            foreach (ToolStripItem it in ss.Items) if (it is ToolStripStatusLabel) ((ToolStripStatusLabel)it).ForeColor = Ink;
            return;
        }
        ToolStrip ts = c as ToolStrip;
        if (ts != null)
        {
            ts.BackColor = Head;
            ts.ForeColor = Ink;
            foreach (ToolStripItem it in ts.Items)
            {
                if (it is ToolStripButton || it is ToolStripLabel) it.ForeColor = Ink;
            }
            return;
        }
        MenuStrip ms = c as MenuStrip;
        if (ms != null)
        {
            ms.BackColor = Head;
            ms.ForeColor = Ink;
            foreach (ToolStripItem it in ms.Items)
            {
                it.ForeColor = Ink;
                ToolStripMenuItem mi = it as ToolStripMenuItem;
                if (mi != null) foreach (ToolStripItem sub in mi.DropDownItems) sub.ForeColor = Ink;
            }
            return;
        }
    }

    private static void ApplyLabelColor(Label l)
    {
        try
        {
            Color c = l.ForeColor;
            Color mapped = MapTextColor(c);
            if (mapped != c)
            {
                _applying = true;
                try { l.ForeColor = mapped; }
                finally { _applying = false; }
            }
        }
        catch { }
    }
}
