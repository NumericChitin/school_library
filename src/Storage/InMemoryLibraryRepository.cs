using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.Storage;

/// <summary>Stores catalogue, copy, and reader records for the current app session.</summary>
public sealed class InMemoryLibraryRepository : ILibraryRepository
{
    private readonly Dictionary<Guid, Book> _books = [];
    private readonly Dictionary<Guid, BookCopy> _copies = [];
    private readonly Dictionary<Guid, Reader> _readers = [];

    public IReadOnlyList<Book> GetAllBooks() => _books.Values.ToList();

    public Book? GetBookById(Guid id) =>
        _books.TryGetValue(id, out var book) ? book : null;

    public bool AddBook(Book book) => _books.TryAdd(book.Id, book);

    public bool UpdateBook(Book book)
    {
        if (!_books.ContainsKey(book.Id))
        {
            return false;
        }

        _books[book.Id] = book;
        return true;
    }

    public IReadOnlyList<BookCopy> GetAllCopies() => _copies.Values.ToList();

    public IReadOnlyList<BookCopy> GetCopiesByBookId(Guid bookId) =>
        _copies.Values.Where(copy => copy.BookId == bookId).ToList();

    public BookCopy? GetBookCopyById(Guid id) =>
        _copies.TryGetValue(id, out var copy) ? copy : null;

    public bool AddBookCopy(BookCopy copy) =>
        _books.ContainsKey(copy.BookId) &&
        !HasDuplicateInventoryNumber(copy.InventoryNumber, exceptId: null) &&
        _copies.TryAdd(copy.Id, copy);

    public bool UpdateBookCopy(BookCopy copy)
    {
        if (!_copies.ContainsKey(copy.Id) ||
            !_books.ContainsKey(copy.BookId) ||
            HasDuplicateInventoryNumber(copy.InventoryNumber, copy.Id))
        {
            return false;
        }

        _copies[copy.Id] = copy;
        return true;
    }

    public IReadOnlyList<Reader> GetAllReaders() => _readers.Values.ToList();

    public Reader? GetReaderById(Guid id) =>
        _readers.TryGetValue(id, out var reader) ? reader : null;

    public bool AddReader(Reader reader) =>
        !HasDuplicateReaderNumber(reader.ReaderNumber, exceptId: null) &&
        _readers.TryAdd(reader.Id, reader);

    public bool UpdateReader(Reader reader)
    {
        if (!_readers.ContainsKey(reader.Id) ||
            HasDuplicateReaderNumber(reader.ReaderNumber, reader.Id))
        {
            return false;
        }

        _readers[reader.Id] = reader;
        return true;
    }

    public Task<Book?> GetBookAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetBookById(id));
    }

    public Task<BookCopy?> GetBookCopyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetBookCopyById(id));
    }

    public Task<Reader?> GetReaderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetReaderById(id));
    }

    public Task<Loan?> GetLoanAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<Book>> SearchBooksAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var term = query.Trim();
        IReadOnlyList<Book> matches = GetAllBooks()
            .Where(book =>
                book.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                book.Author.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                GetCopiesByBookId(book.Id).Any(copy =>
                    copy.InventoryNumber.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        return Task.FromResult(matches);
    }

    public Task<IReadOnlyList<Loan>> GetLoansForReaderAsync(
        Guid readerId,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<Loan>> GetActiveLoansAsync(CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
    }

    public Task AddBookAsync(Book book, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return AddBook(book)
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException("Книга с този идентификатор вече съществува."));
    }

    public Task AddBookCopyAsync(BookCopy copy, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return AddBookCopy(copy)
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException("Екземплярът вече съществува или книгата не е намерена."));
    }

    public Task AddReaderAsync(Reader reader, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return AddReader(reader)
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException("Читател с този номер вече съществува."));
    }

    public Task AddLoanAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory storage in a future sprint.
        throw new NotImplementedException();
    }

    public Task UpdateLoanAsync(Loan loan, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory storage in a future sprint.
        throw new NotImplementedException();
    }

    private bool HasDuplicateInventoryNumber(string inventoryNumber, Guid? exceptId) =>
        _copies.Values.Any(copy =>
            copy.Id != exceptId &&
            string.Equals(
                copy.InventoryNumber.Trim(),
                inventoryNumber.Trim(),
                StringComparison.OrdinalIgnoreCase));

    private bool HasDuplicateReaderNumber(string readerNumber, Guid? exceptId) =>
        _readers.Values.Any(reader =>
            reader.Id != exceptId &&
            string.Equals(
                reader.ReaderNumber.Trim(),
                readerNumber.Trim(),
                StringComparison.OrdinalIgnoreCase));
}
