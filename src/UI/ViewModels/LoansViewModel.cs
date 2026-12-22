using System.Collections.ObjectModel;
using System.Windows.Input;
using SchoolLibrary.Application;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed class LoansViewModel : ObservableObject
{
    private readonly LibraryService _libraryService;
    private readonly Action _afterLoanChange;
    private readonly RelayCommand _borrowCommand;
    private readonly RelayCommand _returnCommand;
    private LoanReaderOption? _selectedReader;
    private LoanCopyOption? _selectedCopy;
    private LoanRowViewModel? _selectedLoan;
    private string _selectedFilter = "Всички";
    private string _message = string.Empty;
    private bool _isMessageError;
    private int _overdueCount;

    public LoansViewModel(LibraryService libraryService, Action afterLoanChange)
    {
        _libraryService = libraryService;
        _afterLoanChange = afterLoanChange;
        _borrowCommand = new RelayCommand(Borrow, () => SelectedReader is not null && SelectedCopy is not null);
        _returnCommand = new RelayCommand(ReturnSelectedLoan, () => SelectedLoan?.IsActive == true);
        BorrowCommand = _borrowCommand;
        ReturnCommand = _returnCommand;
        RefreshData();
    }

    public ObservableCollection<LoanReaderOption> Readers { get; } = [];
    public ObservableCollection<LoanCopyOption> Copies { get; } = [];
    public ObservableCollection<LoanRowViewModel> Loans { get; } = [];
    public IReadOnlyList<string> Filters { get; } = ["Всички", "Активни", "Просрочени", "Върнати"];
    public ICommand BorrowCommand { get; }
    public ICommand ReturnCommand { get; }

    public LoanReaderOption? SelectedReader
    {
        get => _selectedReader;
        set
        {
            if (SetProperty(ref _selectedReader, value))
            {
                _borrowCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public LoanCopyOption? SelectedCopy
    {
        get => _selectedCopy;
        set
        {
            if (SetProperty(ref _selectedCopy, value))
            {
                _borrowCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public LoanRowViewModel? SelectedLoan
    {
        get => _selectedLoan;
        set
        {
            if (SetProperty(ref _selectedLoan, value))
            {
                _returnCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (SetProperty(ref _selectedFilter, value))
            {
                RefreshLoans();
            }
        }
    }

    public string DueDatePreview =>
        $"Краен срок: {_libraryService.GetCurrentDate().AddDays(LibraryService.LoanDurationDays):dd.MM.yyyy}";

    public int OverdueCount
    {
        get => _overdueCount;
        private set => SetProperty(ref _overdueCount, value);
    }

    public string Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public bool IsMessageError
    {
        get => _isMessageError;
        private set => SetProperty(ref _isMessageError, value);
    }

    public void RefreshData()
    {
        var selectedReaderId = SelectedReader?.Id;
        var selectedCopyId = SelectedCopy?.Id;

        Readers.Clear();
        foreach (var reader in _libraryService.GetAllReaders())
        {
            Readers.Add(new LoanReaderOption(reader));
        }

        var booksById = _libraryService.GetAllBooks().ToDictionary(book => book.Id);
        Copies.Clear();
        foreach (var copy in _libraryService.GetAllCopies())
        {
            if (booksById.TryGetValue(copy.BookId, out var book))
            {
                Copies.Add(new LoanCopyOption(copy, book.Title));
            }
        }

        SelectedReader = Readers.FirstOrDefault(option => option.Id == selectedReaderId);
        SelectedCopy = Copies.FirstOrDefault(option => option.Id == selectedCopyId);
        OnPropertyChanged(nameof(DueDatePreview));
        RefreshLoans();
    }

    private void Borrow()
    {
        if (SelectedReader is null || SelectedCopy is null)
        {
            ShowMessage("Изберете читател и екземпляр.", isError: true);
            return;
        }

        var result = _libraryService.BorrowCopy(SelectedReader.Id, SelectedCopy.Id);
        if (!result.IsSuccess)
        {
            ShowMessage(result.ErrorMessage ?? "Заемането не беше регистрирано.", isError: true);
            return;
        }

        ShowMessage(
            $"Заемането е регистрирано успешно. Краен срок: {result.Value!.DueDate:dd.MM.yyyy}.");
        _afterLoanChange();
    }

    private void ReturnSelectedLoan()
    {
        if (SelectedLoan is null || !SelectedLoan.IsActive)
        {
            return;
        }

        var result = _libraryService.ReturnLoan(SelectedLoan.Id);
        if (!result.IsSuccess)
        {
            ShowMessage(result.ErrorMessage ?? "Връщането не беше регистрирано.", isError: true);
            return;
        }

        ShowMessage("Книгата е върната успешно.");
        _afterLoanChange();
    }

    private void RefreshLoans()
    {
        var selectedLoanId = SelectedLoan?.Id;
        var today = _libraryService.GetCurrentDate();
        OverdueCount = _libraryService.GetOverdueLoans(today).Count;
        var booksById = _libraryService.GetAllBooks().ToDictionary(book => book.Id);
        var copiesById = _libraryService.GetAllCopies().ToDictionary(copy => copy.Id);
        var readersById = _libraryService.GetAllReaders().ToDictionary(reader => reader.Id);
        var rows = new List<LoanRowViewModel>();
        foreach (var loan in _libraryService.GetAllLoans())
        {
            var daysOverdue = _libraryService.GetDaysOverdue(loan, today);
            if ((SelectedFilter == "Активни" && loan.Status != LoanStatus.Active) ||
                (SelectedFilter == "Просрочени" && daysOverdue == 0) ||
                (SelectedFilter == "Върнати" && loan.Status != LoanStatus.Returned))
            {
                continue;
            }

            if (!copiesById.TryGetValue(loan.BookCopyId, out var copy) ||
                !booksById.TryGetValue(copy.BookId, out var book) ||
                !readersById.TryGetValue(loan.ReaderId, out var reader))
            {
                continue;
            }

            rows.Add(new LoanRowViewModel(
                loan,
                book.Title,
                copy.InventoryNumber,
                reader.FullName,
                reader.ReaderNumber,
                daysOverdue));
        }

        Loans.Clear();
        foreach (var row in rows)
        {
            Loans.Add(row);
        }

        SelectedLoan = Loans.FirstOrDefault(row => row.Id == selectedLoanId);
    }

    private void ShowMessage(string message, bool isError = false)
    {
        Message = message;
        IsMessageError = isError;
    }
}
