using System;
using System.Windows.Forms;

namespace MalkavianWhispers
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                Logger.Init();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Application.ThreadException += (s, e) =>
                {
                    Logger.Error("UI Thread Exception", e.Exception);

                    MessageBox.Show(
                        e.Exception.ToString(),
                        "Whisper Engine — Unexpected Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                };

                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    Exception ex = e.ExceptionObject as Exception;
                    Logger.Error("Unhandled Exception", ex);

                    MessageBox.Show(
                        ex?.ToString() ?? "Unknown fatal error.",
                        "Whisper Engine — Fatal Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                };

                Application.Run(new Form1());
            }
            catch (Exception ex)
            {
                try
                {
                    Logger.Error("Startup Failure", ex);
                }
                catch { }

                MessageBox.Show(
                    ex.ToString(),
                    "Whisper Engine — Failed To Start",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}