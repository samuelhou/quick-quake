using System;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("Quick-Quake")]
[assembly: AssemblyProduct("Quick-Quake · Quake Live Launcher")]
[assembly: AssemblyVersion("2.1.1.0")]

namespace QuickQuake
{
    internal sealed class App : Application
    {
        internal App()
        {
            Resources = new ResourceDictionary { Source = new Uri("Theme.xaml", UriKind.Relative) };
        }

        [STAThread]
        public static void Main()
        {
            bool first;
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\QuickQuake.2.1.Show", out first))
            {
                if (!first)
                {
                    signal.Set();
                    return;
                }
                try
                {
                    var app = new App();
                    var main = new MainWindow(AppDomain.CurrentDomain.BaseDirectory);
                    var listener = ThreadPool.RegisterWaitForSingleObject(signal, delegate
                    {
                        main.Dispatcher.BeginInvoke(new Action(delegate
                        {
                            if (main.WindowState == WindowState.Minimized) main.WindowState = WindowState.Normal;
                            main.Activate();
                        }));
                    }, null, Timeout.Infinite, false);
                    try { app.Run(main); }
                    finally { listener.Unregister(null); }
                }
                catch (Exception error)
                {
                    MessageBox.Show(error.GetBaseException().Message, "Quick-Quake", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
