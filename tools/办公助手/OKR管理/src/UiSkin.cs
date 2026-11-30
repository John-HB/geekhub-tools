using System;
using System.Drawing;
using System.Windows.Forms;

// GeekHub 统一浅色主题：淡蓝灰底 + 白色面板 + 扁平按钮
internal static class UiSkin
{
    public static readonly Color Page = Color.FromArgb(242, 245, 250);
    public static readonly Color Surface = Color.White;
    public static readonly Color Ink = Color.FromArgb(45, 55, 70);
    public static readonly Color Line = Color.FromArgb(206, 214, 226);
    public static readonly Color Head = Color.FromArgb(228, 236, 247);
    public static readonly Color Hover = Color.FromArgb(232, 240, 252);
    public static readonly Color Press = Color.FromArgb(214, 228, 248);

    public static void Skin(Form f)
    {
        f.Load += delegate { Polish(f); };
        f.Shown += delegate { Polish(f); };
    }

    public static void Polish(Control root)
    {
        Form fm = root as Form;
        if (fm != null && (fm.BackColor.IsEmpty || fm.BackColor == SystemColors.Control)) fm.BackColor = Page;
        Walk(root);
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
        return c == SystemColors.Control || c == SystemColors.Window || c == SystemColors.ButtonFace || c == SystemColors.AppWorkspace;
    }

    private static bool PlainText(Color c)
    {
        return c.IsEmpty || c == SystemColors.ControlText || c == SystemColors.WindowText || c == SystemColors.GrayText;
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
            if (PlainText(l.ForeColor)) l.ForeColor = Ink;
            if (l.BackColor == SystemColors.Control && l.Parent != null) l.BackColor = l.Parent.BackColor;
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
        if (lv != null && false)
        {
            if (Plain(lv.BackColor)) lv.BackColor = Surface;
            if (PlainText(lv.ForeColor)) lv.ForeColor = Ink;
            lv.BorderStyle = BorderStyle.FixedSingle;
            return;
        }
        DataGridView dv = c as DataGridView;
        if (dv != null)
        {
            if (dv.BackgroundColor.IsEmpty || dv.BackgroundColor == SystemColors.AppWorkspace || dv.BackgroundColor == SystemColors.Control) dv.BackgroundColor = Surface;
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
        SplitContainer sc = c as SplitContainer;
        if (sc != null)
        {
            if (sc.BackColor.IsEmpty || sc.BackColor == SystemColors.Control) sc.BackColor = Page;
            return;
        }
        Panel p = c as Panel;
        if (p != null)
        {
            if (p.BackColor.IsEmpty || p.BackColor == SystemColors.Control) p.BackColor = Page;
            return;
        }
    }
}
