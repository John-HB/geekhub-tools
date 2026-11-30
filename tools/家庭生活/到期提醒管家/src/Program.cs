using System;
using System.Windows.Forms;

namespace ExpiryReminder
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 全局异常兜底：弹窗提示，避免闪退
            Application.ThreadException += (s, e) =>
                MessageBox.Show("程序出现异常：\n" + e.Exception.Message, "到期提醒管家",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序出现严重异常：\n" + (ex == null ? "未知错误" : ex.Message),
                    "到期提醒管家", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }
}
