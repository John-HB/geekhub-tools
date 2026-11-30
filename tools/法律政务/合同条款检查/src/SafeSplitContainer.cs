using System;
using System.Windows.Forms;

// SplitContainer 的安全版本：
// 1) 构造时先给足尺寸，避免加入窗体前设置最小宽度/分隔位置时抛异常；
// 2) 固定 Panel1，并在控件自身尺寸变化后重新校正分隔位置，保证列表区不会被压到最小宽度。
internal sealed class SafeSplitContainer : SplitContainer
{
    public int DesiredDistance = -1;

    public SafeSplitContainer()
    {
        FixedPanel = FixedPanel.Panel1;
        Width = 1600;
        Height = 1000;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        ApplyDesired();
    }

    public void ApplyDesired()
    {
        try
        {
            if (DesiredDistance <= 0 || IsDisposed) return;
            int extent = Orientation == Orientation.Vertical ? Width : Height;
            int max = extent - Panel2MinSize;
            if (max < Panel1MinSize) return;
            int value = Math.Max(Panel1MinSize, Math.Min(DesiredDistance, max));
            if (SplitterDistance != value) SplitterDistance = value;
        }
        catch { }
    }
}
