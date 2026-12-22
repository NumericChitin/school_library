using SchoolLibrary.Application;

namespace SchoolLibrary.UI.ViewModels;

public sealed class MainViewModel
{
    public MainViewModel(LibraryService libraryService)
    {
        Books = new BooksViewModel(libraryService);
        Readers = new ReadersViewModel(libraryService);
    }

    public BooksViewModel Books { get; }
    public ReadersViewModel Readers { get; }
}
