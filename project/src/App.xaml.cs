using System;
using System.Windows;

namespace BetterBlox;

public partial class App : Application
{
    public App()
    {
        BetterBlox.MainWindow.RegisterFeedback();
        DispatcherUnhandledException += (_, e) =>
        {
            MessageBox.Show($"BetterBlox could not start.\n\n{e.Exception.Message}",
                "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        };
    }
}
