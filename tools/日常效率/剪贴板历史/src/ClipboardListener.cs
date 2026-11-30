using System;
using System.Windows.Forms;

namespace ClipboardHistory
{
    /// <summary>
    /// 隐藏消息窗口：接收系统剪贴板更新消息 WM_CLIPBOARDUPDATE。
    /// 单独用一个不带界面的 NativeWindow 承载监听，主窗口销毁重建不影响监听。
    /// </summary>
    internal class ClipboardListener : NativeWindow
    {
        public const int WM_CLIPBOARDUPDATE = 0x031D;

        public event Action Updated;

        public ClipboardListener()
        {
            var cp = new CreateParams();
            cp.Caption = "GeekHubClipboardListener";
            cp.Style = 0; // 隐藏窗口
            cp.Parent = IntPtr.Zero;
            CreateHandle(cp);
        }

        public void Stop()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CLIPBOARDUPDATE)
            {
                var handler = Updated;
                if (handler != null) handler();
            }
            base.WndProc(ref m);
        }
    }
}
