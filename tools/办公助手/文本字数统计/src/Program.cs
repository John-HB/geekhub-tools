using System;
using System.Windows.Forms;

namespace WordCountTool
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
                MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序出现异常：\n" + (ex != null ? ex.Message : "未知错误"), "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }
}
