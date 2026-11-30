using System;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (s, e) => ShowError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
        Application.Run(new MainForm());
    }

    private static void ShowError(Exception ex)
    {
        MessageBox.Show("程序发生错误：\n" + (ex == null ? "未知错误" : ex.Message),
            "GeekHub", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
