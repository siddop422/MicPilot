using System;
using System.IO;
using System.Windows.Forms;

namespace SonicLift
{
    internal static class Program
    {
        private static readonly object LogLock = new object();

        [STAThread]
        private static void Main()
        {
            Trace("Process started.");
            try
            {
                Application.EnableVisualStyles();
                Trace("Visual styles enabled.");
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, args) =>
                {
                    Trace("WinForms exception: " + args.Exception);
                    ShowStartupError(args.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
                {
                    var error = args.ExceptionObject as Exception;
                    Trace("Unhandled exception: " + (error == null ? "unknown" : error.ToString()));
                    WriteErrorLog(error ?? new Exception("An unknown application error occurred."));
                };

                Trace("Creating main window.");
                var mainForm = new MainForm();
                Trace("Main window constructed. Starting message loop.");
                Application.Run(mainForm);
                Trace("Message loop ended normally.");
            }
            catch (Exception ex)
            {
                Trace("Fatal managed startup exception: " + ex);
                ShowStartupError(ex);
            }
        }

        internal static void Trace(string message)
        {
            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SonicLift");
                Directory.CreateDirectory(directory);
                lock (LogLock)
                {
                    File.AppendAllText(Path.Combine(directory, "startup-trace.txt"),
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + message + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never prevent the app from opening.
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
