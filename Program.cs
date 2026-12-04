using System;
using System.IO;
using System.Windows.Forms;

namespace SonicLift
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, args) => ShowStartupError(args.Exception);
                AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
                {
                    var error = args.ExceptionObject as Exception;
                    WriteErrorLog(error ?? new Exception("An unknown application error occurred."));
                };

                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                ShowStartupError(ex);
            }
        }

        private static void ShowStartupError(Exception error)
        {
            string logPath = WriteErrorLog(error);
            string message = "SonicLift hit an error while starting or running.\r\n\r\n" +
                error.Message + "\r\n\r\n" +
                "A diagnostic log was saved here:\r\n" + logPath +
                "\r\n\r\nPlease send this log if the problem continues.";

            try
            {
                MessageBox.Show(message, "SonicLift startup error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
                // The log is still written even when Windows cannot show a dialog.
            }
        }

        private static string WriteErrorLog(Exception error)
        {
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SonicLift", "startup-error.txt");

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path,
                    "SonicLift diagnostic log\r\n" +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n\r\n" +
                    (error == null ? "No exception details." : error.ToString()));
            }
            catch
            {
                // Avoid a second crash while attempting to report the first one.
            }

            return path;
        }
    }
}
