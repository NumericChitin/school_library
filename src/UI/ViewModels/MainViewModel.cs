using SchoolLibrary.Application;

namespace SchoolLibrary.UI.ViewModels;

public sealed class MainViewModel
{
    public MainViewModel(LibraryService libraryService)
    {
        Books = new BooksViewModel(libraryService);
        Readers = new ReadersViewModel(libraryService);
        Loans = new LoansViewModel(libraryService, RefreshAfterLoanChange);
        Books.DataChanged = Loans.RefreshData;
        Readers.DataChanged = Loans.RefreshData;
    }

    public BooksViewModel Books { get; }
    public ReadersViewModel Readers { get; }
    public LoansViewModel Loans { get; }

    private void RefreshAfterLoanChange()
    {
        Books.RefreshData();
        Readers.RefreshData();
        Loans.RefreshData();
    }
}
