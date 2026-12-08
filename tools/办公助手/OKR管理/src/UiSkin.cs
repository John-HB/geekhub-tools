using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

// GeekHub 统一双主题皮肤：跟随系统深色/浅色自动切换
// 深色：深邃夜空 + 紫罗兰强调；浅色：清爽现代 + 紫罗兰强调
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
    public static Color Muted   { get { return IsDark ? Color.FromArgb(139, 145, 167) : Color.FromArgb(110, 120, 135); } }
    public static Color Line    { get { return IsDark ? Color.FromArgb(42, 48, 64)    : Color.FromArgb(206, 214, 226); } }
    public static Color Head    { get { return IsDark ? Color.FromArgb(24, 28, 40)    : Color.FromArgb(228, 236, 247); } }
    public static Color Hover   { get { return IsDark ? Color.FromArgb(36, 42, 61)    : Color.FromArgb(232, 240, 252); } }
    public static Color Press   { get { return IsDark ? Color.FromArgb(48, 56, 80)    : Color.FromArgb(214, 228, 248); } }
    public static Color Accent  { get { return Color.FromArgb(124, 92, 255); } }   // 紫罗兰
    public static Color AccentSoft { get { return IsDark ? Color.FromArgb(40, 36, 70) : Color.FromArgb(235, 231, 255); } }
    public static Color Danger  { get { return IsDark ? Color.FromArgb(255, 92, 92)  : Color.FromArgb(220, 53, 69); } }
    public static Color Ok      { get { return IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(21, 128, 61); } }

    // ===== 入口：给窗体套皮 =====
    public static void Skin(Form f)
    {
        f.Load += delegate { Polish(f); };
        f.Shown += delegate { Polish(f); };
    }

    public static void Polish(Control root)
    {
        Form fm = root as Form;
        if (fm != null && (fm.BackColor.IsEmpty || fm.BackColor == SystemColors.Control || fm.BackColor == Color.White || IsOldPage(fm.BackColor)))
        {
            fm.BackColor = Page;
        }
        Walk(root);
    }

    private static bool IsOldPage(Color c)
    {
        // 旧浅色主题的 Page 色，深色模式下也一并替换
        return c == Color.FromArgb(242, 245, 250);
    }

    private static void Walk(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            Style(c);
            Walk(c);
        }
    }

    private static bool Plain(Color c)
    {
        if (c.IsEmpty) return true;
        return c == SystemColors.Control || c == SystemColors.Window || c == SystemColors.ButtonFace || c == SystemColors.AppWorkspace
            || c == Color.White || c == Color.FromArgb(242, 245, 250) || c == Color.FromArgb(244, 247, 250);
    }

    private static bool PlainText(Color c)
    {
        return c.IsEmpty || c == SystemColors.ControlText || c == SystemColors.WindowText || c == SystemColors.GrayText || c == Color.Black;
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
                if (Plain(b.BackColor) || b.BackColor == Surface) b.BackColor = Surface;
                if (PlainText(b.ForeColor)) b.ForeColor = Ink;
                b.Cursor = Cursors.Hand;
            }
            return;
        }
        Label l = c as Label;
        if (l != null)
        {
            if (IsDark)
            {
                // 深色模式下把看不清的深色文字映射为亮色
                if (l.ForeColor == Color.Black || l.ForeColor == Color.DarkSlateGray || l.ForeColor == Color.DarkSlateBlue || l.ForeColor == Color.DarkGreen || l.ForeColor == Color.DarkBlue || l.ForeColor == Color.DarkRed || PlainText(l.ForeColor))
                    l.ForeColor = Ink;
                else if (l.ForeColor == Color.Gray || l.ForeColor == Color.DimGray || l.ForeColor == Color.LightGray)
                    l.ForeColor = Muted;
                else if (l.ForeColor == Color.Red) l.ForeColor = Danger;
                else if (l.ForeColor == Color.DarkGreen || l.ForeColor == Color.Green) l.ForeColor = Ok;
            }
            else
            {
                if (PlainText(l.ForeColor) || l.ForeColor == Color.Gray || l.ForeColor == Color.DimGray || l.ForeColor == Color.DarkSlateGray)
                    l.ForeColor = (l.ForeColor == Color.Gray || l.ForeColor == Color.DimGray) ? Muted : Ink;
            }
            if (Plain(l.BackColor) && l.Parent != null) l.BackColor = l.Parent.BackColor;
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
            if (Plain(tb.BackColor) || tb.BackColor == Surface)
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
            if (Plain(lv.BackColor)) lv.BackColor = Surface;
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
            if (Plain(cb.BackColor)) cb.BackColor = Surface;
            if (PlainText(cb.ForeColor)) cb.ForeColor = Ink;
            return;
        }
        ListBox lb = c as ListBox;
        if (lb != null)
        {
            if (Plain(lb.BackColor)) lb.BackColor = Surface;
            if (PlainText(lb.ForeColor)) lb.ForeColor = Ink;
            lb.BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        TreeView tv = c as TreeView;
        if (tv != null)
        {
            if (Plain(tv.BackColor)) tv.BackColor = Surface;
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
            if (sc.BackColor.IsEmpty || sc.BackColor == SystemColors.Control || sc.BackColor == Color.White) sc.BackColor = Page;
            return;
        }
        Panel p = c as Panel;
        if (p != null)
        {
            if (p.BackColor.IsEmpty || p.BackColor == SystemColors.Control || p.BackColor == Color.White) p.BackColor = Page;
            return;
        }
        TabControl tc = c as TabControl;
        if (tc != null)
        {
            tc.Appearance = TabAppearance.Normal;
            return;
        }
        StatusStrip ss = c as StatusStrip;
        if (ss != null)
        {
            ss.BackColor = Head;
            foreach (ToolStripItem it in ss.Items) if (it is ToolStripStatusLabel) ((ToolStripStatusLabel)it).ForeColor = Ink;
            return;
        }
    }
}
