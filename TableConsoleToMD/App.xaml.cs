using System;
using System.Windows;
using System.Windows.Threading;
using TableConsoleToMD.Services;

namespace TableConsoleToMD
{
    /// <summary>
    /// Точка входа приложения. Настраивает глобальную обработку необработанных
    /// исключений: ошибка логируется в error.log и показывается пользователю,
    /// приложение при этом не падает аварийно.
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Logger.Error("Необработанное исключение в UI-потоке.", e.Exception);
            MessageBox.Show(
                $"Произошла непредвиденная ошибка:\n\n{e.Exception.Message}\n\n" +
                $"Подробности записаны в файл:\n{Logger.LogPath}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true; // не завершаем приложение
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Logger.Error("Необработанное исключение в домене приложения.", e.ExceptionObject as Exception);
        }
    }
}
