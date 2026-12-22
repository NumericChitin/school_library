using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using SchoolLibrary.Application;
using SchoolLibrary.Storage;
using SchoolLibrary.UI;
using SchoolLibrary.UI.ViewModels;

namespace SchoolLibrary;

public partial class App : System.Windows.Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        var dataDirectory = Path.Combine(Path.GetTempPath(), "SchoolLibrary");

        try
        {
            base.OnStartup(e);
            dataDirectory = LibraryStartup.GetDataDirectory();
            var service = LibraryStartup.Initialize(dataDirectory);
            var mainWindow = new MainWindow(new MainViewModel(service));
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception exception)
        {
            var logStatus = RecordException(dataDirectory, exception);
            MessageBox.Show(
                $"Приложението не можа да отвори или подготви базата данни.\n\n" +
                $"{GetExceptionSummary(exception)}\n\n{logStatus}",
                "Грешка при стартиране",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        var logStatus = RecordException(GetLogDirectory(), e.Exception);
        var message = e.Exception switch
        {
            SqliteException { SqliteErrorCode: 5 or 6 } =>
                "Базата данни е заета или заключена. Опитайте отново след малко.",
            SqliteException =>
                "Възникна проблем при работа с базата данни.",
            UnauthorizedAccessException =>
                "Нямате права за достъп до необходимия файл или папка.",
            IOException =>
                "Възникна проблем при достъп до файл или локалните данни.",
            ArgumentException or NotSupportedException =>
                "Подадени са невалидни данни или път до файл.",
            _ =>
                "Възникна неочаквана грешка. Приложението ще остане отворено."
        };

        MessageBox.Show(
            $"{message}\n\n{GetExceptionSummary(e.Exception)}\n\n{logStatus}",
            "Възникна грешка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static string RecordException(string dataDirectory, Exception exception)
    {
        try
        {
            Directory.CreateDirectory(dataDirectory);
            var logPath = Path.Combine(dataDirectory, "startup-error.log");
            File.AppendAllText(
                logPath,
                $"[{DateTimeOffset.Now:O}]{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            return $"Технически журнал: {logPath}";
        }
        catch (Exception logException) when (
            logException is IOException or UnauthorizedAccessException or
                ArgumentException or NotSupportedException)
        {
            return $"Журналът не можа да бъде записан: {logException.Message}";
        }
    }

    private static string GetExceptionSummary(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            messages.Add($"{current.GetType().FullName}: {current.Message}");
        }

        return string.Join(Environment.NewLine, messages);
    }

    private static string GetLogDirectory()
    {
        try
        {
            return LibraryStartup.GetDataDirectory();
        }
        catch (InvalidOperationException)
        {
            return Path.Combine(Path.GetTempPath(), "SchoolLibrary");
        }
    }
}
