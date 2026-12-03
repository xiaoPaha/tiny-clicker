using System;
using System.Threading;
using System.Windows.Forms;

namespace TinyClicker
{
    internal static class Program
    {
        private const string MutexName = @"Local\TinyClicker.SingleInstance.7F3D2A1C";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "轻点已经在运行，请查看任务栏。",
                        "轻点 · 鼠标连点器",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    MessageBox.Show(
                        "程序遇到未处理的错误：\n\n" + e.Exception.Message,
                        "轻点 · 鼠标连点器",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                };

                Application.Run(new MainForm());
            }
        }
    }
}
