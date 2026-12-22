using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Application;

/// <summary>Coordinates library use cases; business rules are future work.</summary>
public sealed class LibraryService
{
    private readonly ILibraryRepository _repository;

    public LibraryService(ILibraryRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Adds a title to the catalogue.</summary>
    public Task AddBookAsync(Book book, CancellationToken cancellationToken = default)
    {
        // TODO: Implement catalogue registration and validation in a future sprint.
        throw new NotImplementedException();
    }

    /// <summary>Adds an individually inventoried copy to a title.</summary>
    public Task AddBookCopyAsync(BookCopy copy, CancellationToken cancellationToken = default)
    {
        // TODO: Implement copy registration in a future sprint.
        throw new NotImplementedException();
    }

    /// <summary>Searches the catalogue by title, author, or inventory number.</summary>
    public Task<IReadOnlyList<Book>> SearchBooksAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implement catalogue search in a future sprint.
        throw new NotImplementedException();
    }

    /// <summary>Registers a reader.</summary>
    public Task RegisterReaderAsync(Reader reader, CancellationToken cancellationToken = default)
    {
        // TODO: Implement reader registration in a future sprint.
        throw new NotImplementedException();
    }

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
