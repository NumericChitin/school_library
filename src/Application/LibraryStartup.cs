using System.IO;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Application;

/// <summary>Creates the local database, seeds it when empty, and builds the application service.</summary>
public static class LibraryStartup
{
    private const string DataDirectoryName = "SchoolLibrary";
    private const string DatabaseFileName = "school_library.db";

    public static string GetDataDirectory()
    {
        var localApplicationData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            throw new InvalidOperationException("Папката за локални данни не е достъпна.");
        }

        return Path.Combine(localApplicationData, DataDirectoryName);
    }

    public static LibraryService Initialize() => Initialize(GetDataDirectory());

    public static LibraryService Initialize(
        string dataDirectory,
        TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        Directory.CreateDirectory(dataDirectory);

        var databasePath = Path.Combine(dataDirectory, DatabaseFileName);
        var repository = new SqliteLibraryRepository(databasePath);
        repository.Initialize();
        new DatabaseSeeder(repository).SeedIfEmpty();

        return new LibraryService(repository, timeProvider);
    }
}
