using System;
using System.Windows.Forms;

internal static class SplitterSafety
{
    public static void Configure(SplitContainer split, int desired, int min1, int min2)
    {
        if (split == null) return;
        try
        {
            bool vertical = split.Orientation == Orientation.Vertical;
            int need = Math.Max(1, min1) + Math.Max(1, min2) + split.SplitterWidth + 60;
            if (vertical) { if (split.Width < need) split.Width = need; }
            else { if (split.Height < need) split.Height = need; }
            split.Panel1MinSize = Math.Max(1, min1);
            split.Panel2MinSize = Math.Max(1, min2);
        }
        catch { }
        Set(split, desired);
    }

    public static void Set(SplitContainer split, int desired)
    {
        if (split == null) return;
        var safe = split as SafeSplitContainer;
        if (safe != null)
        {
            safe.DesiredDistance = desired;
            safe.ApplyDesired();
            return;
        }
        split.SizeChanged += delegate
        {
            TryApply(split, desired);
        };
        TryApply(split, desired);
    }

    private static void TryApply(SplitContainer split, int desired)
    {
        try
        {
            if (split.IsDisposed) return;
            int extent = split.Orientation == Orientation.Vertical ? split.Height : split.Width;
            if (extent <= 0) return;
            int max = extent - split.Panel2MinSize;
            if (max < split.Panel1MinSize) return;
            int value = Math.Max(split.Panel1MinSize, Math.Min(desired, max));
            if (split.SplitterDistance != value) split.SplitterDistance = value;
        }
        catch { }
    }
}
