namespace SchoolLibrary.Domain.Enums;

/// <summary>Defines the lifecycle status of a physical book copy.</summary>
public enum BookCopyStatus
{
    Available,
    OnLoan,
    Damaged,
    Lost
}
