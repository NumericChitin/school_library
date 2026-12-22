using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Application;

/// <summary>Coordinates catalogue, copy, and reader operations.</summary>
public sealed class LibraryService
{
    private readonly ILibraryRepository _repository;

    public LibraryService(ILibraryRepository repository)
    {
        _repository = repository;
    }

    public IReadOnlyList<Book> GetAllBooks() =>
        _repository.GetAllBooks()
            .OrderBy(book => book.Title, StringComparer.CurrentCulture)
            .ToList();

    public Book? GetBookById(Guid id) => _repository.GetBookById(id);

    public OperationResult<Book> AddBook(Book book)
    {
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

    public OperationResult<Book> UpdateBook(Book book)
    {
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

    public OperationResult<BookCopy> AddBookCopy(BookCopy copy)
    {
        var error = ValidateBookCopy(copy);
        if (error is not null)
        {
            return OperationResult<BookCopy>.Failure(error);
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

    public OperationResult<BookCopy> UpdateBookCopy(BookCopy copy)
    {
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

    public OperationResult<Reader> AddReader(Reader reader)
    {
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

    public OperationResult<Reader> UpdateReader(Reader reader)
    {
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

        if (book.PublicationYear is < 1000 || book.PublicationYear > DateTime.Today.Year)
        {
            return $"Годината на издаване трябва да е между 1000 и {DateTime.Today.Year}.";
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

    /// <summary>Starts a loan for a reader and an available copy.</summary>
    public Task<Loan> BorrowCopyAsync(
        Guid readerId,
        Guid bookCopyId,
        CancellationToken cancellationToken = default)
    {
        // TODO: Apply loan rules and create the loan in a future sprint.
        throw new NotImplementedException();
    }

    /// <summary>Records the return of an active loan.</summary>
    public Task ReturnLoanAsync(
        Guid loanId,
        DateOnly returnedOn,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement loan return and copy status updates in a future sprint.
        throw new NotImplementedException();
    }

    /// <summary>Gets active loans that are overdue on the supplied date.</summary>
    public Task<IReadOnlyList<Loan>> GetOverdueLoansAsync(
        DateOnly asOfDate,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement overdue loan lookup in a future sprint.
        throw new NotImplementedException();
    }
}
