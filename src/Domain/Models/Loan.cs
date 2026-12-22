using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Models;

/// <summary>Records the loan history of one copy to one reader.</summary>
public sealed class Loan
{
    public Guid Id { get; }
    public Guid ReaderId { get; }
    public Guid BookCopyId { get; }
    public DateOnly LoanDate { get; }
    public DateOnly DueDate { get; }
    public DateOnly? ReturnDate { get; }
    public DateOnly? ReturnedOn => ReturnDate;
    public LoanStatus Status => ReturnDate.HasValue ? LoanStatus.Returned : LoanStatus.Active;

    public Loan(
        Guid id,
        Guid readerId,
        Guid bookCopyId,
        DateOnly loanDate,
        DateOnly dueDate,
        DateOnly? returnDate)
    {
        Id = id;
        ReaderId = readerId;
        BookCopyId = bookCopyId;
        LoanDate = loanDate;
        DueDate = dueDate;
        ReturnDate = returnDate;
    }
}
