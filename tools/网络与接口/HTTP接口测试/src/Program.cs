using System;
using System.Windows.Forms;

namespace HttpTester
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 异常兜底：弹出提示而不是闪退
            Application.ThreadException += (s, e) =>
                MessageBox.Show("发生未处理的异常：\n" + e.Exception.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show("发生严重异常：\n" + (e.ExceptionObject as Exception)?.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }
}
