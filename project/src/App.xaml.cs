using System;
using System.Windows;

namespace BetterBlox;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            MessageBox.Show($"Ошибка запуска BetterBlox:\n\n{e.Exception.Message}",
                "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        };
    }
}
