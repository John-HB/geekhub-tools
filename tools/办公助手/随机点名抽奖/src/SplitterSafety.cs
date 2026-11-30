using System;
using System.Windows.Forms;

internal static class SplitterSafety
{
    public static void Set(SplitContainer split, int desired)
    {
        if (split == null) return;
        TrySet(split, desired);
        EventHandler retry = null;
        retry = delegate
        {
            if (TrySet(split, desired))
            {
                split.SizeChanged -= retry;
            }
        };
        split.SizeChanged += retry;
        if (!split.IsDisposed && split.IsHandleCreated)
            split.BeginInvoke(new Action(delegate { retry(split, EventArgs.Empty); }));
    }

    private static bool TrySet(SplitContainer split, int desired)
    {
        try
        {
            if (split.IsDisposed) return true;
            int extent = split.Orientation == Orientation.Vertical ? split.Height : split.Width;
            if (extent <= 0) return false;
            int min = split.Panel1MinSize;
            int max = extent - split.Panel2MinSize;
            if (max < min) return false;
            int value = Math.Max(min, Math.Min(desired, max));
            if (split.SplitterDistance != value) split.SplitterDistance = value;
            return true;
        }
        catch { return false; }
    }
}
