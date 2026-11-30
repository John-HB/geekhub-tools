using System;
using System.Windows.Forms;

namespace JsonFormatterTool
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // 全局异常兜底：弹窗提示而不是闪退
            Application.ThreadException += (s, e) => MessageBox.Show(
                "程序发生异常：\n" + e.Exception.Message,
                "JSON 格式化器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => MessageBox.Show(
                "程序发生严重异常：\n" + (e.ExceptionObject as Exception == null ? "(未知异常)" : ((Exception)e.ExceptionObject).Message),
                "JSON 格式化器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }
}
