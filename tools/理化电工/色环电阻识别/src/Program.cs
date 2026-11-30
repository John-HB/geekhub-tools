using System;
using System.Windows.Forms;

namespace ResistorColor
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("程序发生异常：" + e.Exception.Message, "色环电阻识别",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show("程序发生严重异常：" + (e.ExceptionObject as Exception)?.Message, "色环电阻识别",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Run(new MainForm());
        }
    }
}
