using System;
using System.Windows.Forms;
using WeatherDesktop.Presentation;

namespace WeatherDesktop
{
    /// <summary>
    /// Compatibility facade for callers that used the original MainApp type.
    /// The implementation now lives in the presentation layer and startup is in Program.
    /// </summary>
    public sealed class MainApp : IDisposable
    {
        private readonly AppShell _application;

        public MainApp()
        {
            _application = new AppShell();
        }

        public MenuItem[] ThemeOptions()
        {
            return _application.ThemeOptions();
        }

        internal NotifyIcon NotifyIcon => _application.NotifyIcon;

        [STAThread]
        public static void Main()
        {
            App.Program.Main();
        }

        public void Dispose()
        {
            _application.Dispose();
        }
    }
}
