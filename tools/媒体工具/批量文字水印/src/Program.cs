using System;
using System.Windows.Forms;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.ThreadException += (s, e) =>
            MessageBox.Show("程序发生错误：\r\n" + e.Exception.Message, "批量文字水印",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show("程序发生严重错误：\r\n" + ((Exception)e.ExceptionObject).Message, "批量文字水印",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
