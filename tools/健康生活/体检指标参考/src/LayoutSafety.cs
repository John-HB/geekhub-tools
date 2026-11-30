using System;
using System.Windows.Forms;

// 表格列宽自适应：最后一列填满剩余宽度，避免内容被截断或右侧留白
internal static class LayoutSafety
{
    public static void FillLastColumn(ListView lv)
    {
        if (lv == null || lv.Columns.Count == 0) return;
        EventHandler apply = delegate
        {
            try
            {
                if (lv.IsDisposed || lv.Columns.Count == 0) return;
                int sum = 0;
                for (int i = 0; i < lv.Columns.Count - 1; i++) sum += lv.Columns[i].Width;
                int avail = lv.ClientSize.Width - sum;
                if (avail <= 0) return;
                bool needsScroll = lv.Items.Count > 0 && lv.Items.Count * 19 > lv.ClientSize.Height;
                if (needsScroll) avail -= SystemInformation.VerticalScrollBarWidth;
                avail -= 2;
                if (avail < 80) avail = 80;
                lv.Columns[lv.Columns.Count - 1].Width = avail;
            }
            catch { }
        };
        lv.SizeChanged += apply;
        lv.HandleCreated += apply;
        apply(lv, EventArgs.Empty);
    }

    public static void FillLastColumn(DataGridView gv)
    {
        try
        {
            if (gv == null || gv.Columns.Count == 0) return;
            gv.Columns[gv.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gv.Columns[gv.Columns.Count - 1].MinimumWidth = 80;
        }
        catch { }
    }
}
