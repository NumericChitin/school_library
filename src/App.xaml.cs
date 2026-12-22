using System.IO;
using System.Windows;
using Microsoft.Data.Sqlite;
using SchoolLibrary.Application;
using SchoolLibrary.Storage;
using SchoolLibrary.UI;
using SchoolLibrary.UI.ViewModels;

namespace SchoolLibrary;

public partial class App : System.Windows.Application
{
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
            exception is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            MessageBox.Show(
                $"Приложението не можа да отвори или подготви базата данни.\n\n{exception.Message}",
                "Грешка при стартиране",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
