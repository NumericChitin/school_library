using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.Storage;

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

    IReadOnlyList<Loan> GetAllLoans();
    Loan? GetLoanById(Guid id);
    IReadOnlyList<Loan> GetActiveLoans();

    TResult ExecuteInTransaction<TResult>(
        Func<ILibraryRepositoryTransaction, TResult> operation);
}

public interface ILibraryRepositoryTransaction
{
    IReadOnlyList<Book> GetAllBooks();
    IReadOnlyList<BookCopy> GetAllCopies();
    IReadOnlyList<Reader> GetAllReaders();
    IReadOnlyList<Loan> GetAllLoans();
    bool AddBook(Book book);
    bool AddBookCopy(BookCopy copy);
    bool AddReader(Reader reader);
    Book? GetBookById(Guid id);
    BookCopy? GetBookCopyById(Guid id);
    Reader? GetReaderById(Guid id);
    Loan? GetLoanById(Guid id);
    bool AddLoan(Loan loan);
    bool UpdateLoan(Loan loan);
    bool UpdateBookCopy(BookCopy copy);
    void Commit();
}
