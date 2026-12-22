using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.UI.ViewModels;

public sealed record BookCatalogItem(Book Book, int CopyCount)
{
    public Guid Id => Book.Id;
    public string Title => Book.Title;
    public string Author => Book.Author;
    public string Genre => Book.Genre;
    public int PublicationYear => Book.PublicationYear;
}
