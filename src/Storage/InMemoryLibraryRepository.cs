using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.Storage;

/// <summary>Placeholder repository; in-memory persistence is future work.</summary>
public sealed class InMemoryLibraryRepository : ILibraryRepository
{
    public Task<Book?> GetBookAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
    }

    public Task<BookCopy?> GetBookCopyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
    }

    public Task<Reader?> GetReaderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory lookup in a future sprint.
        throw new NotImplementedException();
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
        // TODO: Implement in-memory search in a future sprint.
        throw new NotImplementedException();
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
        // TODO: Implement in-memory storage in a future sprint.
        throw new NotImplementedException();
    }

    public Task AddBookCopyAsync(BookCopy copy, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory storage in a future sprint.
        throw new NotImplementedException();
    }

    public Task AddReaderAsync(Reader reader, CancellationToken cancellationToken = default)
    {
        // TODO: Implement in-memory storage in a future sprint.
        throw new NotImplementedException();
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
}
