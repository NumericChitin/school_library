namespace SchoolLibrary.Domain.Models;

/// <summary>Describes a title in the library catalogue.</summary>
public sealed class Book
{
    public Guid Id { get; }
    public string Title { get; }
    public string Author { get; }
    public string Genre { get; }
    public int PublicationYear { get; }

    public Book(
        Guid id,
        string title,
        string author,
        string genre,
        int publicationYear)
    {
        Id = id;
        Title = title;
        Author = author;
        Genre = genre;
        PublicationYear = publicationYear;
    }
}
