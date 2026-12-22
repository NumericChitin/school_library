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
        base.OnStartup(e);

        try
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SchoolLibrary");
            var repository = new SqliteLibraryRepository(
                Path.Combine(dataDirectory, "school_library.db"));
            repository.Initialize();

            var service = new LibraryService(repository);
            new DatabaseSeeder(repository).SeedIfEmpty();

            var mainWindow = new MainWindow(new MainViewModel(service));
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception exception) when (
            exception is SqliteException or IOException or UnauthorizedAccessException or
                InvalidOperationException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(
                $"Приложението не можа да отвори или подготви базата данни.\n\n{exception.Message}",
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
            $"{message}\n\nПодробности: {e.Exception.Message}",
            "Възникна грешка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
