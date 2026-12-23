using System;
using System.Threading;
using System.Windows.Forms;

namespace WeatherWallpaper.Desktop
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());

            using (var mutex = new Mutex(true, "WeatherWallpaper", out var isFirstInstance))
            {
                if (!isFirstInstance)
                {
                    MessageBox.Show("WeatherWallpaper is already running.", "WeatherWallpaper",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    using (var app = CompositionRoot.CreateMainApp())
                    {
                        app.Start();
                        Application.Run();
                    }
                }
                catch (Exception exception)
                {
                    MessageBox.Show("Error: " + exception.Message, "WeatherWallpaper",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }
    }
}
