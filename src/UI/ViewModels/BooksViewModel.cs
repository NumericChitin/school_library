using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using System.Windows.Data;
using SchoolLibrary.Application;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed class BooksViewModel : ObservableObject
{
    private readonly LibraryService _libraryService;
    private readonly RelayCommand _editBookCommand;
    private readonly RelayCommand _addCopyCommand;
    private BookCatalogItem? _selectedBook;
    private BookCopyRowViewModel? _selectedCopy;
    private string _bookSearch = string.Empty;
    private string _bookTitle = string.Empty;
    private string _bookAuthor = string.Empty;
    private string _bookGenre = string.Empty;
    private string _bookYear = string.Empty;
    private string _bookMessage = string.Empty;
    private bool _isBookMessageError;
    private bool _isEditingBook;
    private Guid? _editingBookId;
    private string _inventoryNumber = string.Empty;
    private BookCopyStatus _selectedCopyStatus = BookCopyStatus.Available;
    private string _copyNotes = string.Empty;
    private string _copyMessage = string.Empty;
    private bool _isCopyMessageError;
    private bool _isEditingCopy;
    private Guid? _editingCopyId;

    public BooksViewModel(LibraryService libraryService)
    {
        _libraryService = libraryService;
        BooksView = CollectionViewSource.GetDefaultView(Books);
        BooksView.Filter = FilterBook;
        _editBookCommand = new RelayCommand(BeginEditBook, () => SelectedBook is not null);
        _addCopyCommand = new RelayCommand(BeginAddCopy, () => SelectedBook is not null);
        NewBookCommand = new RelayCommand(BeginAddBook);
        SaveBookCommand = new RelayCommand(SaveBook);
        CancelBookCommand = new RelayCommand(BeginAddBook);
        NewCopyCommand = _addCopyCommand;
        SaveCopyCommand = new RelayCommand(SaveCopy, () => SelectedBook is not null);
        EditBookCommand = _editBookCommand;
        EditCopyCommand = new RelayCommand(BeginEditCopy, () => SelectedCopy is not null);
        CancelCopyCommand = new RelayCommand(BeginAddCopy);
        RefreshBooks();
    }

    public ObservableCollection<BookCatalogItem> Books { get; } = [];
    public ObservableCollection<BookCopyRowViewModel> Copies { get; } = [];
    public ICollectionView BooksView { get; }
    public Action? DataChanged { get; set; }
    public ICommand NewBookCommand { get; }
    public ICommand EditBookCommand { get; }
    public ICommand SaveBookCommand { get; }
    public ICommand CancelBookCommand { get; }
    public ICommand NewCopyCommand { get; }
    public ICommand EditCopyCommand { get; }
    public ICommand SaveCopyCommand { get; }
    public ICommand CancelCopyCommand { get; }

    public IReadOnlyList<EnumOption<BookCopyStatus>> CopyStatuses { get; } =
    [
        new(BookCopyStatus.Available, "Наличен"),
        new(BookCopyStatus.OnLoan, "Зает"),
        new(BookCopyStatus.Damaged, "Повреден"),
        new(BookCopyStatus.Lost, "Изгубен")
    ];

    public BookCatalogItem? SelectedBook
    {
        get => _selectedBook;
        set
        {
            if (!SetProperty(ref _selectedBook, value))
            {
                return;
            }

            _editBookCommand.RaiseCanExecuteChanged();
            _addCopyCommand.RaiseCanExecuteChanged();
            ((RelayCommand)SaveCopyCommand).RaiseCanExecuteChanged();
            LoadCopies();
        }
    }

    public BookCopyRowViewModel? SelectedCopy
    {
        get => _selectedCopy;
        set
        {
            if (SetProperty(ref _selectedCopy, value))
            {
                ((RelayCommand)EditCopyCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public string BookSearch
    {
        get => _bookSearch;
        set
        {
            if (SetProperty(ref _bookSearch, value))
            {
                BooksView.Refresh();
            }
        }
    }

    public string BookTitle
    {
        get => _bookTitle;
        set => SetProperty(ref _bookTitle, value);
    }

    public string BookAuthor
    {
        get => _bookAuthor;
        set => SetProperty(ref _bookAuthor, value);
    }

    public string BookGenre
    {
        get => _bookGenre;
        set => SetProperty(ref _bookGenre, value);
    }

    public string BookYear
    {
        get => _bookYear;
        set => SetProperty(ref _bookYear, value);
    }

    public string BookMessage
    {
        get => _bookMessage;
        private set => SetProperty(ref _bookMessage, value);
    }

    public bool IsBookMessageError
    {
        get => _isBookMessageError;
        private set => SetProperty(ref _isBookMessageError, value);
    }

    public bool IsEditingBook
    {
        get => _isEditingBook;
        private set
        {
            if (SetProperty(ref _isEditingBook, value))
            {
                OnPropertyChanged(nameof(BookFormTitle));
                OnPropertyChanged(nameof(BookSaveLabel));
            }
        }
    }

    public string BookFormTitle => IsEditingBook ? "Редактиране на книга" : "Нова книга";
    public string BookSaveLabel => IsEditingBook ? "Запази промените" : "Добави книга";

    public string InventoryNumber
    {
        get => _inventoryNumber;
        set => SetProperty(ref _inventoryNumber, value);
    }

    public BookCopyStatus SelectedCopyStatus
    {
        get => _selectedCopyStatus;
        set => SetProperty(ref _selectedCopyStatus, value);
    }

    public string CopyNotes
    {
        get => _copyNotes;
        set => SetProperty(ref _copyNotes, value);
    }

    public string CopyMessage
    {
        get => _copyMessage;
        private set => SetProperty(ref _copyMessage, value);
    }

    public bool IsCopyMessageError
    {
        get => _isCopyMessageError;
        private set => SetProperty(ref _isCopyMessageError, value);
    }

    public bool IsEditingCopy
    {
        get => _isEditingCopy;
        private set
        {
            if (SetProperty(ref _isEditingCopy, value))
            {
                OnPropertyChanged(nameof(CopyFormTitle));
                OnPropertyChanged(nameof(CopySaveLabel));
            }
        }
    }

    public string CopyFormTitle => IsEditingCopy ? "Редактиране на екземпляр" : "Нов екземпляр";
    public string CopySaveLabel => IsEditingCopy ? "Запази промените" : "Добави екземпляр";

    private bool FilterBook(object item)
    {
        if (item is not BookCatalogItem book)
        {
            return false;
        }

        var term = BookSearch.Trim();
        return term.Length == 0 ||
               book.Title.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
               book.Author.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
               book.Genre.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
               _libraryService.GetCopiesByBookId(book.Id).Any(copy =>
                   copy.InventoryNumber.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshBooks(Guid? preferredId = null)
    {
        var selectedId = preferredId ?? SelectedBook?.Id;
        Books.Clear();
        foreach (var book in _libraryService.GetAllBooks())
        {
            Books.Add(new BookCatalogItem(book, _libraryService.GetCopiesByBookId(book.Id).Count));
        }

        SelectedBook = Books.FirstOrDefault(book => book.Id == selectedId) ?? Books.FirstOrDefault();
        BooksView.Refresh();
    }

    public void RefreshData() => RefreshBooks();

    private void LoadCopies()
    {
        Copies.Clear();
        if (SelectedBook is not null)
        {
            foreach (var copy in _libraryService.GetCopiesByBookId(SelectedBook.Id))
            {
                Copies.Add(new BookCopyRowViewModel(copy));
            }
        }

        SelectedCopy = null;
        BeginAddCopy();
    }

    private void BeginAddBook()
    {
        IsEditingBook = false;
        _editingBookId = null;
        BookTitle = string.Empty;
        BookAuthor = string.Empty;
        BookGenre = string.Empty;
        BookYear = DateTime.Today.Year.ToString();
        BookMessage = string.Empty;
        IsBookMessageError = false;
    }

    private void BeginEditBook()
    {
        if (SelectedBook is null)
        {
            return;
        }

        _editingBookId = SelectedBook.Id;
        IsEditingBook = true;
        BookTitle = SelectedBook.Title;
        BookAuthor = SelectedBook.Author;
        BookGenre = SelectedBook.Genre;
        BookYear = SelectedBook.PublicationYear.ToString();
        BookMessage = string.Empty;
        IsBookMessageError = false;
    }

    private void SaveBook()
    {
        if (!int.TryParse(BookYear, out var publicationYear))
        {
            ShowBookMessage("Годината на издаване трябва да е цяло число.", isError: true);
            return;
        }

        var id = _editingBookId ?? Guid.NewGuid();
        var book = new Book(id, BookTitle, BookAuthor, BookGenre, publicationYear);
        var result = IsEditingBook
            ? _libraryService.UpdateBook(book)
            : _libraryService.AddBook(book);

        if (!result.IsSuccess || result.Value is null)
        {
            ShowBookMessage(result.ErrorMessage ?? "Книгата не беше запазена.", isError: true);
            return;
        }

        var savedBook = result.Value;
        var successMessage = IsEditingBook
            ? "Книгата е редактирана успешно."
            : "Книгата е добавена успешно.";
        BeginAddBook();
        RefreshBooks(savedBook.Id);
        DataChanged?.Invoke();
        ShowBookMessage(successMessage);
    }

    private void BeginAddCopy()
    {
        IsEditingCopy = false;
        _editingCopyId = null;
        InventoryNumber = string.Empty;
        SelectedCopyStatus = BookCopyStatus.Available;
        CopyNotes = string.Empty;
        CopyMessage = string.Empty;
        IsCopyMessageError = false;
    }

    private void BeginEditCopy()
    {
        if (SelectedCopy is null)
        {
            return;
        }

        _editingCopyId = SelectedCopy.Id;
        IsEditingCopy = true;
        InventoryNumber = SelectedCopy.InventoryNumber;
        SelectedCopyStatus = SelectedCopy.Copy.Status;
        CopyNotes = SelectedCopy.Notes ?? string.Empty;
        CopyMessage = string.Empty;
        IsCopyMessageError = false;
    }

    private void SaveCopy()
    {
        if (SelectedBook is null)
        {
            ShowCopyMessage("Първо изберете книга.", isError: true);
            return;
        }

        var copy = new BookCopy(
            _editingCopyId ?? Guid.NewGuid(),
            SelectedBook.Id,
            InventoryNumber,
            SelectedCopyStatus,
            CopyNotes);
        var result = IsEditingCopy
            ? _libraryService.UpdateBookCopy(copy)
            : _libraryService.AddBookCopy(copy);

        if (!result.IsSuccess || result.Value is null)
        {
            ShowCopyMessage(result.ErrorMessage ?? "Екземплярът не беше запазен.", isError: true);
            return;
        }

        var savedCopy = result.Value;
        var successMessage = IsEditingCopy
            ? "Екземплярът е редактиран успешно."
            : "Екземплярът е добавен успешно.";
        var selectedBookId = SelectedBook.Id;
        BeginAddCopy();
        RefreshBooks(selectedBookId);
        SelectedCopy = Copies.FirstOrDefault(copyItem => copyItem.Id == savedCopy.Id);
        DataChanged?.Invoke();
        ShowCopyMessage(successMessage);
    }

    private void ShowBookMessage(string message, bool isError = false)
    {
        BookMessage = message;
        IsBookMessageError = isError;
    }

    private void ShowCopyMessage(string message, bool isError = false)
    {
        CopyMessage = message;
        IsCopyMessageError = isError;
    }
}
