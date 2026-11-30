using System;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        // 异常兜底：弹窗提示而不是闪退
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序发生错误：\r\n" + e.Exception.Message, "图片查看器",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序发生严重错误：\r\n" + ((Exception)e.ExceptionObject).Message, "图片查看器",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
