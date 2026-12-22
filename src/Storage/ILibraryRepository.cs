using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.Storage;

/// <summary>Defines persistence operations for library domain records.</summary>
public interface ILibraryRepository
{
    IReadOnlyList<Book> GetAllBooks();
    Book? GetBookById(Guid id);
    bool AddBook(Book book);
    bool UpdateBook(Book book);

    IReadOnlyList<BookCopy> GetAllCopies();
    IReadOnlyList<BookCopy> GetCopiesByBookId(Guid bookId);
    BookCopy? GetBookCopyById(Guid id);
    bool AddBookCopy(BookCopy copy);
    bool UpdateBookCopy(BookCopy copy);

    IReadOnlyList<Reader> GetAllReaders();
    Reader? GetReaderById(Guid id);
    bool AddReader(Reader reader);
    bool UpdateReader(Reader reader);

    Task<Book?> GetBookAsync(Guid id, CancellationToken cancellationToken = default);
    Task<BookCopy?> GetBookCopyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Reader?> GetReaderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Loan?> GetLoanAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Book>> SearchBooksAsync(
        string query,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Loan>> GetLoansForReaderAsync(
        Guid readerId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Loan>> GetActiveLoansAsync(CancellationToken cancellationToken = default);
    Task AddBookAsync(Book book, CancellationToken cancellationToken = default);
    Task AddBookCopyAsync(BookCopy copy, CancellationToken cancellationToken = default);
    Task AddReaderAsync(Reader reader, CancellationToken cancellationToken = default);
    Task AddLoanAsync(Loan loan, CancellationToken cancellationToken = default);
    Task UpdateLoanAsync(Loan loan, CancellationToken cancellationToken = default);
}
