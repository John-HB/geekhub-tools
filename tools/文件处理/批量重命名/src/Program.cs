using System;
using System.Windows.Forms;

namespace BatchRename
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 异常兜底：弹窗提示而不是闪退
            Application.ThreadException += (s, e) =>
                MessageBox.Show("程序发生异常：\r\n" + e.Exception.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show("程序发生严重错误：\r\n" + (e.ExceptionObject as Exception)?.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }
}
