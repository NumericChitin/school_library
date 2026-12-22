using SchoolLibrary.Application;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Tests;

public sealed class LibraryServiceTests
{
    [Fact]
    public void AddGetAndUpdateBook()
    {
        var service = CreateService();
        var book = CreateBook(title: "  Под игото  ");

        var added = service.AddBook(book);

        Assert.True(added.IsSuccess);
        Assert.Equal("Под игото", added.Value!.Title);
        Assert.Same(added.Value, service.GetBookById(book.Id));
        Assert.Single(service.GetAllBooks());

        var updated = service.UpdateBook(
            new Book(book.Id, "Ново заглавие", book.Author, book.Genre, book.PublicationYear));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Ново заглавие", service.GetBookById(book.Id)!.Title);
    }

    [Theory]
    [InlineData("", "Автор", "Жанр", 2020, "Заглавието на книгата е задължително.")]
    [InlineData("Книга", "  ", "Жанр", 2020, "Авторът на книгата е задължителен.")]
    [InlineData("Книга", "Автор", " ", 2020, "Категорията на книгата е задължителна.")]
    [InlineData("Книга", "Автор", "Жанр", 999, "Годината на издаване")]
    public void AddBookRejectsInvalidData(
        string title,
        string author,
        string genre,
        int year,
        string expectedMessage)
    {
        var service = CreateService();
        var result = service.AddBook(new Book(Guid.NewGuid(), title, author, genre, year));

        Assert.False(result.IsSuccess);
        Assert.Contains(expectedMessage, result.ErrorMessage);
        Assert.Empty(service.GetAllBooks());
    }

    [Fact]
    public void AddGetAndUpdateBookCopyAllowsKeepingItsInventoryNumber()
    {
        var service = CreateService();
        var book = CreateBook();
        Assert.True(service.AddBook(book).IsSuccess);
        var copy = new BookCopy(
            Guid.NewGuid(),
            book.Id,
            " INV-001 ",
            BookCopyStatus.Available,
            "Почти нова");

        var added = service.AddBookCopy(copy);

        Assert.True(added.IsSuccess);
        Assert.Equal("INV-001", added.Value!.InventoryNumber);
        Assert.Same(added.Value, service.GetCopiesByBookId(book.Id).Single());
        Assert.Single(service.GetAllCopies());

        var updated = service.UpdateBookCopy(
            new BookCopy(copy.Id, book.Id, " inv-001 ", BookCopyStatus.Damaged, "Поправена корица"));

        Assert.True(updated.IsSuccess);
        Assert.Equal(BookCopyStatus.Damaged, service.GetCopiesByBookId(book.Id).Single().Status);
        Assert.Equal("Поправена корица", updated.Value!.Notes);
    }

    [Fact]
    public void AddBookCopyRejectsBlankInventoryNumber()
    {
        var service = CreateService();
        var book = CreateBook();
        Assert.True(service.AddBook(book).IsSuccess);

        var result = service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), book.Id, " \t ", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Equal("Инвентарният номер е задължителен.", result.ErrorMessage);
    }

    [Fact]
    public void AddBookCopyRejectsMissingBook()
    {
        var service = CreateService();

        var result = service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), Guid.NewGuid(), "INV-001", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Equal("Не може да се добави екземпляр към несъществуваща книга.", result.ErrorMessage);
        Assert.Empty(service.GetAllCopies());
    }

    [Fact]
    public void AddBookCopyRejectsInventoryNumberWithDifferentCaseAndWhitespace()
    {
        var service = CreateService();
        var book = CreateBook();
        Assert.True(service.AddBook(book).IsSuccess);
        Assert.True(service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), book.Id, "INV-001", BookCopyStatus.Available)).IsSuccess);

        var result = service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), book.Id, " inv-001 ", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Equal("Инвентарният номер 'inv-001' вече съществува.", result.ErrorMessage);
        Assert.Single(service.GetAllCopies());
    }

    [Fact]
    public void UpdateBookCopyRejectsAnotherCopiesInventoryNumber()
    {
        var service = CreateService();
        var book = CreateBook();
        Assert.True(service.AddBook(book).IsSuccess);
        var firstCopy = new BookCopy(Guid.NewGuid(), book.Id, "INV-001", BookCopyStatus.Available);
        var secondCopy = new BookCopy(Guid.NewGuid(), book.Id, "INV-002", BookCopyStatus.Available);
        Assert.True(service.AddBookCopy(firstCopy).IsSuccess);
        Assert.True(service.AddBookCopy(secondCopy).IsSuccess);

        var result = service.UpdateBookCopy(
            new BookCopy(secondCopy.Id, book.Id, " inv-001 ", BookCopyStatus.Available));

        Assert.False(result.IsSuccess);
        Assert.Contains("Инвентарният номер", result.ErrorMessage);
        Assert.Equal("INV-002", service.GetBookCopyById(secondCopy.Id)!.InventoryNumber);
    }

    [Fact]
    public void AddGetAndUpdateReaderAllowsKeepingTheirReaderNumber()
    {
        var service = CreateService();
        var reader = CreateReader(readerNumber: "  R-001  ");

        var added = service.AddReader(reader);

        Assert.True(added.IsSuccess);
        Assert.Equal("R-001", added.Value!.ReaderNumber);
        Assert.Same(added.Value, service.GetReaderById(reader.Id));
        Assert.Single(service.GetAllReaders());

        var updated = service.UpdateReader(
            new Reader(
                reader.Id,
                " R-001 ",
                "Мария Иванова",
                ReaderType.Student,
                "9б",
                12,
                "maria@example.test"));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Мария Иванова", service.GetReaderById(reader.Id)!.FullName);
        Assert.Equal("R-001", updated.Value!.ReaderNumber);
    }

    [Theory]
    [InlineData("", "Мария Иванова", "Номерът на читателската карта е задължителен.")]
    [InlineData("R-002", "  ", "Името на читателя е задължително.")]
    public void AddReaderRejectsMissingRequiredData(
        string readerNumber,
        string fullName,
        string expectedMessage)
    {
        var service = CreateService();
        var result = service.AddReader(
            new Reader(Guid.NewGuid(), readerNumber, fullName, ReaderType.Student, "10а", 1, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedMessage, result.ErrorMessage);
        Assert.Empty(service.GetAllReaders());
    }

    [Fact]
    public void AddReaderRejectsDuplicateNumberIgnoringCaseAndWhitespace()
    {
        var service = CreateService();
        Assert.True(service.AddReader(CreateReader(readerNumber: "CARD-7")).IsSuccess);

        var result = service.AddReader(CreateReader(readerNumber: " card-7 "));

        Assert.False(result.IsSuccess);
        Assert.Equal("Идентификаторът на читателя 'card-7' вече съществува.", result.ErrorMessage);
        Assert.Single(service.GetAllReaders());
    }

    [Fact]
    public void UpdateReaderRejectsAnotherReadersNumber()
    {
        var service = CreateService();
        var firstReader = CreateReader(readerNumber: "CARD-1");
        var secondReader = CreateReader(readerNumber: "CARD-2");
        Assert.True(service.AddReader(firstReader).IsSuccess);
        Assert.True(service.AddReader(secondReader).IsSuccess);

        var result = service.UpdateReader(
            new Reader(
                secondReader.Id,
                " card-1 ",
                secondReader.FullName,
                secondReader.Type,
                secondReader.ClassName,
                secondReader.ClassNumber,
                secondReader.Contact));

        Assert.False(result.IsSuccess);
        Assert.Contains("Идентификаторът на читателя", result.ErrorMessage);
        Assert.Equal("CARD-2", service.GetReaderById(secondReader.Id)!.ReaderNumber);
    }

    [Fact]
    public void UpdateReaderCanKeepOwnIdentifierAfterOtherReaderIsAdded()
    {
        var service = CreateService();
        var reader = CreateReader(readerNumber: "CARD-1");
        Assert.True(service.AddReader(reader).IsSuccess);
        Assert.True(service.AddReader(CreateReader(readerNumber: "CARD-2")).IsSuccess);

        var result = service.UpdateReader(
            new Reader(
                reader.Id,
                " card-1 ",
                "Променено име",
                reader.Type,
                reader.ClassName,
                reader.ClassNumber,
                reader.Contact));

        Assert.True(result.IsSuccess);
        Assert.Equal("card-1", service.GetReaderById(reader.Id)!.ReaderNumber);
    }

    private static LibraryService CreateService() =>
        new(new InMemoryLibraryRepository());

    private static Book CreateBook(string title = "Книга") =>
        new(Guid.NewGuid(), title, "Автор", "Роман", 2020);

    private static Reader CreateReader(string readerNumber = "R-001") =>
        new(
            Guid.NewGuid(),
            readerNumber,
            "Мария Иванова",
            ReaderType.Student,
            "10а",
            1,
            "maria@example.test");
}
