using SchoolLibrary.Application;

namespace SchoolLibrary.UI;

/// <summary>Minimal console entry point for the application skeleton.</summary>
public sealed class LibraryConsoleUi
{
    private readonly LibraryService _libraryService;

    public LibraryConsoleUi(LibraryService libraryService)
    {
        _libraryService = libraryService;
    }

    /// <summary>Starts the placeholder UI without invoking unfinished use cases.</summary>
    public Task RunAsync(CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Училищна библиотека — технически скелет");
        Console.WriteLine("TODO: Добавяне на каталог, читатели и операции по заемане/връщане.");
        return Task.CompletedTask;
    }
}
