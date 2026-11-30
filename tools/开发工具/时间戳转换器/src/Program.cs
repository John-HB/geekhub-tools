using System;
using System.Windows.Forms;

namespace TimestampTool
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => MessageBox.Show(
                "程序发生异常：\n" + e.Exception.Message,
                "时间戳转换器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show(
                "程序发生严重异常：\n" + (e.ExceptionObject as Exception == null ? "(未知异常)" : ((Exception)e.ExceptionObject).Message),
                "时间戳转换器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }
}
