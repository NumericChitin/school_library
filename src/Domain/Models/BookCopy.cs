using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.Domain.Models;

/// <summary>Describes an individually inventoried physical copy of a book.</summary>
public sealed class BookCopy
{
    public Guid Id { get; }
    public Guid BookId { get; }
    public string InventoryNumber { get; }
    public BookCopyStatus Status { get; }
    public string? Notes { get; }

    public BookCopy(
        Guid id,
        Guid bookId,
        string inventoryNumber,
        BookCopyStatus status,
        string? notes = null)
    {
        Id = id;
        BookId = bookId;
        InventoryNumber = inventoryNumber;
        Status = status;
        Notes = notes;
    }
}
