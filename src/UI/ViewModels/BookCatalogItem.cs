using SchoolLibrary.Application;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Domain.Enums;

namespace SchoolLibrary.UI.ViewModels;

public sealed record BookCatalogItem(Book Book, IReadOnlyList<BookCopy> Copies)
{
    public Guid Id => Book.Id;
    public string Title => Book.Title;
    public string Author => Book.Author;
    public string Genre => Book.Genre;
    public int PublicationYear => Book.PublicationYear;
    public int CopyCount => Copies.Count;
    public int AvailableCopyCount => Copies.Count(copy => copy.Status == BookCopyStatus.Available);
    public string AvailabilityLabel => new BookAvailability(CopyCount, AvailableCopyCount).DisplayText;
}
