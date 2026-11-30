using System;
using System.Windows.Forms;

namespace PasswordGenerator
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
                MessageBox.Show("程序发生异常：" + e.Exception.Message, "密码生成器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show("程序发生严重异常：" + (ex != null ? ex.Message : "未知错误"), "密码生成器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }
    }
}
