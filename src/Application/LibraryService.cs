using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Application;

/// <summary>Coordinates catalogue, copy, and reader operations.</summary>
public sealed class LibraryService
{
    private readonly ILibraryRepository _repository;
    private readonly TimeProvider _timeProvider;

    public LibraryService(ILibraryRepository repository, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public DateOnly GetCurrentDate() =>
        DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    public IReadOnlyList<Book> GetAllBooks() =>
        _repository.GetAllBooks()
            .OrderBy(book => book.Title, StringComparer.CurrentCulture)
            .ToList();

    public Book? GetBookById(Guid id) => _repository.GetBookById(id);

    public IReadOnlyList<Book> SearchBooks(string? searchText)
    {
        var copiesByBook = _repository.GetAllCopies()
            .GroupBy(copy => copy.BookId)
            .ToDictionary(group => group.Key, group => (IReadOnlyCollection<BookCopy>)group.ToList());
        var books = _repository.GetAllBooks();

        return books
            .Where(book => MatchesBookSearch(
                book,
                copiesByBook.TryGetValue(book.Id, out var copies) ? copies : Array.Empty<BookCopy>(),
                searchText))
            .OrderBy(book => book.Title, StringComparer.CurrentCulture)
            .ToList();
    }

    public static bool MatchesBookSearch(
        Book book,
        IReadOnlyCollection<BookCopy> copies,
        string? searchText)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(copies);

        var term = searchText?.Trim();
        return string.IsNullOrEmpty(term) ||
               book.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
               book.Author.Contains(term, StringComparison.OrdinalIgnoreCase) ||
               book.Genre.Contains(term, StringComparison.OrdinalIgnoreCase) ||
               copies.Any(copy =>
                   copy.InventoryNumber.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    public BookAvailability GetBookAvailability(Guid bookId)
    {
        var copies = _repository.GetCopiesByBookId(bookId);
        return new BookAvailability(
            copies.Count,
            copies.Count(copy => copy.Status == BookCopyStatus.Available));
    }

    public OperationResult<Book> AddBook(Book? book)
    {
        if (book is null)
        {
            return OperationResult<Book>.Failure("Данните за книгата са задължителни.");
        }

        var error = ValidateBook(book);
        if (error is not null)
        {
            return OperationResult<Book>.Failure(error);
        }

        if (_repository.GetBookById(book.Id) is not null)
        {
            return OperationResult<Book>.Failure("Книга с този идентификатор вече съществува.");
        }

        var normalized = NormalizeBook(book);
        return _repository.AddBook(normalized)
            ? OperationResult<Book>.Success(normalized)
            : OperationResult<Book>.Failure("Книгата не може да бъде добавена.");
    }

    public OperationResult<Book> UpdateBook(Book? book)
    {
        if (book is null)
        {
            return OperationResult<Book>.Failure("Данните за книгата са задължителни.");
        }

        var error = ValidateBook(book);
        if (error is not null)
        {
            return OperationResult<Book>.Failure(error);
        }

        if (_repository.GetBookById(book.Id) is null)
        {
            return OperationResult<Book>.Failure("Книгата за редактиране не е намерена.");
        }

        var normalized = NormalizeBook(book);
        return _repository.UpdateBook(normalized)
            ? OperationResult<Book>.Success(normalized)
            : OperationResult<Book>.Failure("Промените по книгата не бяха запазени.");
    }

    public IReadOnlyList<BookCopy> GetAllCopies() =>
        _repository.GetAllCopies()
            .OrderBy(copy => copy.InventoryNumber, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public IReadOnlyList<BookCopy> GetCopiesByBookId(Guid bookId) =>
        _repository.GetCopiesByBookId(bookId)
            .OrderBy(copy => copy.InventoryNumber, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public BookCopy? GetBookCopyById(Guid id) => _repository.GetBookCopyById(id);

    public OperationResult<BookCopy> AddBookCopy(BookCopy? copy)
    {
        if (copy is null)
        {
            return OperationResult<BookCopy>.Failure("Данните за екземпляра са задължителни.");
        }

        var error = ValidateBookCopy(copy);
        if (error is not null)
        {
            return OperationResult<BookCopy>.Failure(error);
        }

        if (copy.Status == BookCopyStatus.OnLoan)
        {
            return OperationResult<BookCopy>.Failure(
                "Екземплярът може да бъде маркиран като зает само чрез регистриране на заемане.");
        }

        if (_repository.GetBookCopyById(copy.Id) is not null)
        {
            return OperationResult<BookCopy>.Failure("Екземпляр с този идентификатор вече съществува.");
        }

        var inventoryNumber = copy.InventoryNumber.Trim();
        if (HasInventoryNumber(inventoryNumber, exceptId: null))
        {
            return OperationResult<BookCopy>.Failure(
                $"Инвентарният номер '{inventoryNumber}' вече съществува.");
        }

        var normalized = NormalizeBookCopy(copy, inventoryNumber);
        return _repository.AddBookCopy(normalized)
            ? OperationResult<BookCopy>.Success(normalized)
            : OperationResult<BookCopy>.Failure("Екземплярът не може да бъде добавен.");
    }

    public OperationResult<BookCopy> UpdateBookCopy(BookCopy? copy)
    {
        if (copy is null)
        {
            return OperationResult<BookCopy>.Failure("Данните за екземпляра са задължителни.");
        }

        var error = ValidateBookCopy(copy);
        if (error is not null)
        {
            return OperationResult<BookCopy>.Failure(error);
        }

        if (_repository.GetBookCopyById(copy.Id) is null)
        {
            return OperationResult<BookCopy>.Failure("Екземплярът за редактиране не е намерен.");
        }

        var inventoryNumber = copy.InventoryNumber.Trim();
        if (HasInventoryNumber(inventoryNumber, exceptId: copy.Id))
        {
            return OperationResult<BookCopy>.Failure(
                $"Инвентарният номер '{inventoryNumber}' вече съществува.");
        }

        var existingCopy = _repository.GetBookCopyById(copy.Id)!;
        var hasActiveLoan = _repository.GetActiveLoans()
            .Any(loan => loan.BookCopyId == copy.Id);
        if (hasActiveLoan && (copy.Status != BookCopyStatus.OnLoan || copy.BookId != existingCopy.BookId))
        {
            return OperationResult<BookCopy>.Failure(
                "Екземпляр с активно заемане не може да сменя книга или статус.");
        }

        if (!hasActiveLoan && copy.Status == BookCopyStatus.OnLoan)
        {
            return OperationResult<BookCopy>.Failure(
                "Екземплярът може да бъде маркиран като зает само чрез регистриране на заемане.");
        }

        var normalized = NormalizeBookCopy(copy, inventoryNumber);
        return _repository.UpdateBookCopy(normalized)
            ? OperationResult<BookCopy>.Success(normalized)
            : OperationResult<BookCopy>.Failure("Промените по екземпляра не бяха запазени.");
    }

    public IReadOnlyList<Reader> GetAllReaders() =>
        _repository.GetAllReaders()
            .OrderBy(reader => reader.FullName, StringComparer.CurrentCulture)
            .ToList();

    public Reader? GetReaderById(Guid id) => _repository.GetReaderById(id);

    public OperationResult<Reader> AddReader(Reader? reader)
    {
        if (reader is null)
        {
            return OperationResult<Reader>.Failure("Данните за читателя са задължителни.");
        }

        var error = ValidateReader(reader);
        if (error is not null)
        {
            return OperationResult<Reader>.Failure(error);
        }

        if (_repository.GetReaderById(reader.Id) is not null)
        {
            return OperationResult<Reader>.Failure("Читател с този вътрешен идентификатор вече съществува.");
        }

        var readerNumber = reader.ReaderNumber.Trim();
        if (HasReaderNumber(readerNumber, exceptId: null))
        {
            return OperationResult<Reader>.Failure(
                $"Идентификаторът на читателя '{readerNumber}' вече съществува.");
        }

        var normalized = NormalizeReader(reader, readerNumber);
        return _repository.AddReader(normalized)
            ? OperationResult<Reader>.Success(normalized)
            : OperationResult<Reader>.Failure("Читателят не може да бъде добавен.");
    }

    public OperationResult<Reader> UpdateReader(Reader? reader)
    {
        if (reader is null)
        {
            return OperationResult<Reader>.Failure("Данните за читателя са задължителни.");
        }

        var error = ValidateReader(reader);
        if (error is not null)
        {
            return OperationResult<Reader>.Failure(error);
        }

        if (_repository.GetReaderById(reader.Id) is null)
        {
            return OperationResult<Reader>.Failure("Читателят за редактиране не е намерен.");
        }

        var readerNumber = reader.ReaderNumber.Trim();
        if (HasReaderNumber(readerNumber, exceptId: reader.Id))
        {
            return OperationResult<Reader>.Failure(
                $"Идентификаторът на читателя '{readerNumber}' вече съществува.");
        }

        var normalized = NormalizeReader(reader, readerNumber);
        return _repository.UpdateReader(normalized)
            ? OperationResult<Reader>.Success(normalized)
            : OperationResult<Reader>.Failure("Промените по читателя не бяха запазени.");
    }

    private string? ValidateBook(Book book)
    {
        if (book.Id == Guid.Empty)
        {
            return "Идентификаторът на книгата е задължителен.";
        }

        if (string.IsNullOrWhiteSpace(book.Title))
        {
            return "Заглавието на книгата е задължително.";
        }

        if (string.IsNullOrWhiteSpace(book.Author))
        {
            return "Авторът на книгата е задължителен.";
        }

        if (string.IsNullOrWhiteSpace(book.Genre))
        {
            return "Категорията на книгата е задължителна.";
        }

        if (book.PublicationYear is < 1000 || book.PublicationYear > GetCurrentDate().Year)
        {
            return $"Годината на издаване трябва да е между 1000 и {GetCurrentDate().Year}.";
        }

        return null;
    }

    private string? ValidateBookCopy(BookCopy copy)
    {
        if (copy.Id == Guid.Empty)
        {
            return "Идентификаторът на екземпляра е задължителен.";
        }

        if (string.IsNullOrWhiteSpace(copy.InventoryNumber))
        {
            return "Инвентарният номер е задължителен.";
        }

        if (_repository.GetBookById(copy.BookId) is null)
        {
            return "Не може да се добави екземпляр към несъществуваща книга.";
        }

        if (!Enum.IsDefined(copy.Status))
        {
            return "Избраният статус на екземпляра е невалиден.";
        }

        return null;
    }

    private static string? ValidateReader(Reader reader)
    {
        if (reader.Id == Guid.Empty)
        {
            return "Идентификаторът на читателя е задължителен.";
        }

        if (string.IsNullOrWhiteSpace(reader.ReaderNumber))
        {
            return "Номерът на читателската карта е задължителен.";
        }

        if (string.IsNullOrWhiteSpace(reader.FullName))
        {
            return "Името на читателя е задължително.";
        }

        if (!Enum.IsDefined(reader.Type))
        {
            return "Ролята на читателя е невалидна.";
        }

        if (!Enum.IsDefined(reader.Status))
        {
            return "Статусът на читателя е невалиден.";
        }

        if (reader.ClassNumber is < 1)
        {
            return "Номерът в класа трябва да е положително число.";
        }

        return null;
    }

    private bool HasInventoryNumber(string inventoryNumber, Guid? exceptId) =>
        _repository.GetAllCopies().Any(copy =>
            copy.Id != exceptId &&
            string.Equals(
                copy.InventoryNumber.Trim(),
                inventoryNumber,
                StringComparison.OrdinalIgnoreCase));

    private bool HasReaderNumber(string readerNumber, Guid? exceptId) =>
        _repository.GetAllReaders().Any(reader =>
            reader.Id != exceptId &&
            string.Equals(
                reader.ReaderNumber.Trim(),
                readerNumber,
                StringComparison.OrdinalIgnoreCase));

    private static Book NormalizeBook(Book book) =>
        new(
            book.Id,
            book.Title.Trim(),
            book.Author.Trim(),
            book.Genre.Trim(),
            book.PublicationYear);

    private static BookCopy NormalizeBookCopy(BookCopy copy, string inventoryNumber) =>
        new(
            copy.Id,
            copy.BookId,
            inventoryNumber,
            copy.Status,
            string.IsNullOrWhiteSpace(copy.Notes) ? null : copy.Notes.Trim());

    private static Reader NormalizeReader(Reader reader, string readerNumber) =>
        new(
            reader.Id,
            readerNumber,
            reader.FullName.Trim(),
            reader.Type,
            string.IsNullOrWhiteSpace(reader.ClassName) ? null : reader.ClassName.Trim(),
            reader.ClassNumber,
            string.IsNullOrWhiteSpace(reader.Contact) ? null : reader.Contact.Trim(),
            reader.Status);

    public IReadOnlyList<Loan> GetAllLoans() =>
        _repository.GetAllLoans()
            .OrderByDescending(loan => loan.LoanDate)
            .ToList();

    public IReadOnlyList<Loan> GetActiveLoans() =>
        _repository.GetActiveLoans()
            .OrderBy(loan => loan.DueDate)
            .ToList();

    public Loan? GetLoanById(Guid id) => _repository.GetLoanById(id);

    public IReadOnlyList<Loan> GetOverdueLoans(DateOnly? asOfDate = null)
    {
        var date = asOfDate ?? GetCurrentDate();
        return _repository.GetActiveLoans()
            .Where(loan => GetDaysOverdue(loan, date) > 0)
            .OrderBy(loan => loan.DueDate)
            .ToList();
    }

    public int GetDaysOverdue(Loan loan, DateOnly? asOfDate = null)
    {
        ArgumentNullException.ThrowIfNull(loan);
        var date = asOfDate ?? GetCurrentDate();
        return loan.Status == LoanStatus.Active && loan.DueDate < date
            ? date.DayNumber - loan.DueDate.DayNumber
            : 0;
    }

    /// <summary>Starts a loan for a reader and an available copy.</summary>
    public OperationResult<Loan> BorrowCopy(Guid readerId, Guid bookCopyId) =>
        BorrowCopy(readerId, bookCopyId, GetCurrentDate());

    internal OperationResult<Loan> BorrowCopy(
        Guid readerId,
        Guid bookCopyId,
        DateOnly date)
    {
        return _repository.ExecuteInTransaction(transaction =>
        {
            var reader = transaction.GetReaderById(readerId);
            if (reader is null)
            {
                return OperationResult<Loan>.Failure("Избраният читател не съществува.");
            }

            if (reader.Status != ReaderStatus.Active)
            {
                return OperationResult<Loan>.Failure(
                    $"Читателят '{reader.FullName}' е неактивен и няма право да заема книги.");
            }

            var copy = transaction.GetBookCopyById(bookCopyId);
            if (copy is null)
            {
                return OperationResult<Loan>.Failure("Избраният екземпляр не съществува.");
            }

            if (copy.Status != BookCopyStatus.Available)
            {
                return OperationResult<Loan>.Failure(
                    $"Екземплярът '{copy.InventoryNumber}' не е наличен за заемане.");
            }

            var activeLoans = transaction.GetAllLoans()
                .Where(loan => loan.Status == LoanStatus.Active)
                .ToList();

            if (activeLoans.Any(loan =>
                    loan.ReaderId == readerId &&
                    loan.DueDate < date))
            {
                return OperationResult<Loan>.Failure(
                    "Читателят има просрочено заемане и не може да заема нови книги преди връщането му.");
            }

            var readerLoans = activeLoans.Where(loan => loan.ReaderId == readerId).ToList();
            if (readerLoans.Count >= MaximumActiveLoans)
            {
                return OperationResult<Loan>.Failure(
                    $"Читателят е достигнал максималния лимит от {MaximumActiveLoans} едновременно заети книги.");
            }

            foreach (var activeLoan in readerLoans)
            {
                var existingCopy = transaction.GetBookCopyById(activeLoan.BookCopyId);
                if (existingCopy?.BookId == copy.BookId)
                {
                    return OperationResult<Loan>.Failure(
                        "Читателят вече има активно заемане на екземпляр от това заглавие.");
                }
            }

            var loan = new Loan(
                Guid.NewGuid(),
                readerId,
                bookCopyId,
                date,
                date.AddDays(LoanDurationDays),
                returnDate: null);
            var updatedCopy = new BookCopy(
                copy.Id,
                copy.BookId,
                copy.InventoryNumber,
                BookCopyStatus.OnLoan,
                copy.Notes);

            if (!transaction.AddLoan(loan))
            {
                return OperationResult<Loan>.Failure(
                    $"Екземплярът '{copy.InventoryNumber}' вече има активно заемане.");
            }

            if (!transaction.UpdateBookCopy(updatedCopy))
            {
                return OperationResult<Loan>.Failure(
                    "Статусът на екземпляра не беше запазен; заемането е отменено.");
            }

            transaction.Commit();
            return OperationResult<Loan>.Success(loan);
        });
    }

    /// <summary>Records the return of an active loan.</summary>
    public OperationResult<Loan> ReturnLoan(Guid loanId) =>
        ReturnLoan(loanId, GetCurrentDate());

    internal OperationResult<Loan> ReturnLoan(Guid loanId, DateOnly date)
    {
        return _repository.ExecuteInTransaction(transaction =>
        {
            var loan = transaction.GetLoanById(loanId);
            if (loan is null)
            {
                return OperationResult<Loan>.Failure("Заемането не съществува.");
            }

            if (loan.Status != LoanStatus.Active)
            {
                return OperationResult<Loan>.Failure("Това заемане вече е приключено.");
            }

            if (date < loan.LoanDate)
            {
                return OperationResult<Loan>.Failure(
                    "Датата на връщане не може да предхожда датата на заемане.");
            }

            var copy = transaction.GetBookCopyById(loan.BookCopyId);
            if (copy is null || copy.Status != BookCopyStatus.OnLoan)
            {
                return OperationResult<Loan>.Failure(
                    "Статусът на екземпляра не съответства на активното заемане.");
            }

            var returnedLoan = new Loan(
                loan.Id,
                loan.ReaderId,
                loan.BookCopyId,
                loan.LoanDate,
                loan.DueDate,
                date);
            var availableCopy = new BookCopy(
                copy.Id,
                copy.BookId,
                copy.InventoryNumber,
                BookCopyStatus.Available,
                copy.Notes);

            if (!transaction.UpdateLoan(returnedLoan) ||
                !transaction.UpdateBookCopy(availableCopy))
            {
                return OperationResult<Loan>.Failure(
                    "Връщането не беше запазено; данните са оставени непроменени.");
            }

            transaction.Commit();
            return OperationResult<Loan>.Success(returnedLoan);
        });
    }

    public const int LoanDurationDays = 14;
    public const int MaximumActiveLoans = 3;
}
