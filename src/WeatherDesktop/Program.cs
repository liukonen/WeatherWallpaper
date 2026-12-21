using System;
using System.Threading;
using System.Windows.Forms;
using WeatherDesktop.Domain.Shared;
using WeatherDesktop.Presentation;

namespace WeatherDesktop.App
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var mutex = new Mutex(true, "WeatherDesktop", out var isFirstInstance))
            {
                if (!isFirstInstance)
                {
                    GC.Collect();
                    MessageBox.Show(Properties.Warnings.AppAlreadyRunning);
                    return;
                }

                try
                {
                    using (var application = new AppShell())
                    {
                        application.NotifyIcon.Visible = true;
                        GC.Collect();
                        Application.Run();
                    }
                }
                catch (OperationCanceledException)
                {
                    // The user canceled required first-run location entry; exit without an error dialog.
                }
                catch (Exception exception)
                {
                    MessageBox.Show("Error: " + exception, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    ErrorHandler.Send(exception);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }
    }
}
