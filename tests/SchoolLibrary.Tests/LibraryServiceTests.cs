using System.Diagnostics;
using System.Runtime.ExceptionServices;
using SchoolLibrary;
using SchoolLibrary.Application;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;
using SchoolLibrary.UI;
using SchoolLibrary.UI.ViewModels;

namespace SchoolLibrary.Tests;

public sealed class LibraryServiceTests
{
    [Fact]
    public void AddGetAndUpdateBookPersistsInSqlite()
    {
        using var database = CreateDatabase();
        var book = CreateBook(title: "  Под игото  ");

        var added = database.Service.AddBook(book);

        Assert.True(added.IsSuccess);
        Assert.Equal("Под игото", added.Value!.Title);
        Assert.Single(database.Service.GetAllBooks());

        var updated = database.Service.UpdateBook(
            new Book(book.Id, "Ново заглавие", book.Author, book.Genre, book.PublicationYear));

        Assert.True(updated.IsSuccess);
        var reopened = new LibraryService(new SqliteLibraryRepository(database.Path));
        Assert.Equal("Ново заглавие", reopened.GetBookById(book.Id)!.Title);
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
        using var database = CreateDatabase();
        var result = database.Service.AddBook(new Book(Guid.NewGuid(), title, author, genre, year));

        Assert.False(result.IsSuccess);
        Assert.Contains(expectedMessage, result.ErrorMessage);
        Assert.Empty(database.Service.GetAllBooks());
    }

    [Fact]
    public void SearchBooksTrimsAndMatchesTitleAuthorAndInventoryNumberWithoutCaseSensitivity()
    {
        using var database = CreateDatabase();
        var firstBook = new Book(Guid.NewGuid(), "Под игото", "Иван Вазов", "Роман", 1894);
        var secondBook = new Book(
            Guid.NewGuid(),
            "Бай Ганьо",
            "Алеко Константинов",
            "Сатира",
            1895);
        Assert.True(database.Service.AddBook(firstBook).IsSuccess);
        Assert.True(database.Service.AddBook(secondBook).IsSuccess);
        Assert.True(database.Service.AddBookCopy(CreateCopy(firstBook.Id, "BG-001")).IsSuccess);

        Assert.Equal(firstBook.Id, Assert.Single(database.Service.SearchBooks(" поД ")).Id);
        Assert.Equal(secondBook.Id, Assert.Single(database.Service.SearchBooks(" КОНСТАНТИНОВ ")).Id);
        Assert.Equal(firstBook.Id, Assert.Single(database.Service.SearchBooks(" bg-001 ")).Id);
        Assert.Equal(2, database.Service.SearchBooks(null).Count);
        Assert.Equal(2, database.Service.SearchBooks("   ").Count);
        Assert.Empty(database.Service.SearchBooks("няма такова заглавие"));
    }

    [Fact]
    public void BookAvailabilityCountsCopiesAndUpdatesAfterLoanAndReturn()
    {
        using var database = CreateDatabase();
        var emptyBook = CreateBook("Без екземпляри");
        var book = CreateBook("Екземпляри");
        Assert.True(database.Service.AddBook(emptyBook).IsSuccess);
        Assert.True(database.Service.AddBook(book).IsSuccess);

        var firstCopy = CreateCopy(book.Id, "AV-001");
        var secondCopy = CreateCopy(book.Id, "AV-002");
        var damagedCopy = CreateCopy(book.Id, "AV-003", BookCopyStatus.Damaged);
        Assert.True(database.Service.AddBookCopy(firstCopy).IsSuccess);
        Assert.True(database.Service.AddBookCopy(secondCopy).IsSuccess);
        Assert.True(database.Service.AddBookCopy(damagedCopy).IsSuccess);
        var firstReader = CreateReader("AV-R1");
        var secondReader = CreateReader("AV-R2");
        Assert.True(database.Service.AddReader(firstReader).IsSuccess);
        Assert.True(database.Service.AddReader(secondReader).IsSuccess);

        Assert.Equal(new BookAvailability(0, 0), database.Service.GetBookAvailability(emptyBook.Id));
        Assert.Equal("Няма екземпляри", database.Service.GetBookAvailability(emptyBook.Id).DisplayText);
        Assert.Equal(new BookAvailability(3, 2), database.Service.GetBookAvailability(book.Id));

        var firstLoan = database.Service.BorrowCopy(
            firstReader.Id,
            firstCopy.Id,
            new DateOnly(2026, 12, 22));
        var secondLoan = database.Service.BorrowCopy(
            secondReader.Id,
            secondCopy.Id,
            new DateOnly(2026, 12, 22));
        Assert.True(firstLoan.IsSuccess);
        Assert.True(secondLoan.IsSuccess);
        Assert.Equal(new BookAvailability(3, 0), database.Service.GetBookAvailability(book.Id));
        Assert.Equal("Няма налични", database.Service.GetBookAvailability(book.Id).DisplayText);

        Assert.True(database.Service.ReturnLoan(
            firstLoan.Value!.Id,
            new DateOnly(2026, 12, 22)).IsSuccess);
        Assert.Equal(new BookAvailability(3, 1), database.Service.GetBookAvailability(book.Id));
        Assert.Equal("1 / 3 налични", database.Service.GetBookAvailability(book.Id).DisplayText);
    }

    [Fact]
    public void NullInputsAndInvalidDatabasePathsAreHandledExplicitly()
    {
        using var database = CreateDatabase();

        Assert.Equal(
            "Данните за книгата са задължителни.",
            database.Service.AddBook(null).ErrorMessage);
        Assert.Equal(
            "Данните за книгата са задължителни.",
            database.Service.UpdateBook(null).ErrorMessage);
        Assert.Equal(
            "Данните за екземпляра са задължителни.",
            database.Service.AddBookCopy(null).ErrorMessage);
        Assert.Equal(
            "Данните за екземпляра са задължителни.",
            database.Service.UpdateBookCopy(null).ErrorMessage);
        Assert.Equal(
            "Данните за читателя са задължителни.",
            database.Service.AddReader(null).ErrorMessage);
        Assert.Equal(
            "Данните за читателя са задължителни.",
            database.Service.UpdateReader(null).ErrorMessage);
        Assert.Empty(database.Service.SearchBooks(null));
        Assert.Throws<ArgumentNullException>(() => new LibraryService(null!));
        Assert.Throws<ArgumentException>(() => new SqliteLibraryRepository("\0"));
    }

    [Fact]
    public void StartupInitializesDatabaseAndInitialWpfListsOnFirstAndSecondLaunch()
    {
        var dataDirectory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"school-library-startup-{Guid.NewGuid():N}");

        try
        {
            RunOnSta(() =>
            {
                var application = new App();
                application.InitializeComponent();

                var firstService = LibraryStartup.Initialize(dataDirectory);
                _ = CreateAndVerifyInitialWindow(firstService);

                var secondService = LibraryStartup.Initialize(dataDirectory);
                _ = CreateAndVerifyInitialWindow(secondService);
            });
        }
        finally
        {
            if (Directory.Exists(dataDirectory))
            {
                Directory.Delete(dataDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public void AddGetAndUpdateBookCopyAllowsKeepingItsInventoryNumber()
    {
        using var database = CreateDatabase();
        var book = CreateBook();
        Assert.True(database.Service.AddBook(book).IsSuccess);
        var copy = new BookCopy(
            Guid.NewGuid(),
            book.Id,
            " INV-001 ",
            BookCopyStatus.Available,
            "Почти нова");

        var added = database.Service.AddBookCopy(copy);

        Assert.True(added.IsSuccess);
        Assert.Equal("INV-001", added.Value!.InventoryNumber);
        Assert.Single(database.Service.GetCopiesByBookId(book.Id));
        var manuallyOnLoan = database.Service.AddBookCopy(
            CreateCopy(book.Id, "INV-MANUAL", BookCopyStatus.OnLoan));
        Assert.False(manuallyOnLoan.IsSuccess);
        Assert.Contains("само чрез регистриране на заемане", manuallyOnLoan.ErrorMessage);

        var updated = database.Service.UpdateBookCopy(
            new BookCopy(copy.Id, book.Id, " inv-001 ", BookCopyStatus.Damaged, "Поправена корица"));

        Assert.True(updated.IsSuccess);
        Assert.Equal(BookCopyStatus.Damaged, database.Service.GetBookCopyById(copy.Id)!.Status);
        Assert.Equal("Поправена корица", updated.Value!.Notes);
    }

    [Fact]
    public void AddBookCopyRejectsBlankInventoryNumberAndMissingBook()
    {
        using var database = CreateDatabase();

        var blank = database.Service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), Guid.NewGuid(), " \t ", BookCopyStatus.Available));
        Assert.False(blank.IsSuccess);
        Assert.Equal("Инвентарният номер е задължителен.", blank.ErrorMessage);

        var missingBook = database.Service.AddBookCopy(
            new BookCopy(Guid.NewGuid(), Guid.NewGuid(), "INV-001", BookCopyStatus.Available));
        Assert.False(missingBook.IsSuccess);
        Assert.Equal("Не може да се добави екземпляр към несъществуваща книга.", missingBook.ErrorMessage);
        Assert.Empty(database.Service.GetAllCopies());
    }

    [Fact]
    public void AddAndUpdateBookCopyEnforceCaseInsensitiveUniqueInventoryNumbers()
    {
        using var database = CreateDatabase();
        var book = CreateBook();
        Assert.True(database.Service.AddBook(book).IsSuccess);
        var firstCopy = CreateCopy(book.Id, "INV-001");
        var secondCopy = CreateCopy(book.Id, "INV-002");
        Assert.True(database.Service.AddBookCopy(firstCopy).IsSuccess);
        Assert.True(database.Service.AddBookCopy(secondCopy).IsSuccess);

        var duplicate = database.Service.AddBookCopy(CreateCopy(book.Id, " inv-001 "));
        Assert.False(duplicate.IsSuccess);
        Assert.Equal("Инвентарният номер 'inv-001' вече съществува.", duplicate.ErrorMessage);

        var duplicateUpdate = database.Service.UpdateBookCopy(
            new BookCopy(secondCopy.Id, book.Id, " inv-001 ", BookCopyStatus.Available));
        Assert.False(duplicateUpdate.IsSuccess);
        Assert.Equal("INV-002", database.Service.GetBookCopyById(secondCopy.Id)!.InventoryNumber);
    }

    [Fact]
    public void SqliteConstraintsRejectMissingParentAndDuplicateIdentifiers()
    {
        using var database = CreateDatabase();
        var book = CreateBook();
        var copy = CreateCopy(book.Id, "INV-001");
        var reader = CreateReader("CARD-1");
        Assert.True(database.Service.AddBook(book).IsSuccess);
        Assert.True(database.Service.AddBookCopy(copy).IsSuccess);
        Assert.True(database.Service.AddReader(reader).IsSuccess);

        var invalidForeignKey = database.Repository.ExecuteInTransaction(
            transaction => transaction.AddBookCopy(
                CreateCopy(Guid.NewGuid(), "INV-MISSING-PARENT")));
        var duplicateInventory = database.Repository.ExecuteInTransaction(
            transaction => transaction.AddBookCopy(CreateCopy(book.Id, " inv-001 ")));
        var duplicateReaderNumber = database.Repository.ExecuteInTransaction(
            transaction => transaction.AddReader(CreateReader(" card-1 ")));

        Assert.False(invalidForeignKey);
        Assert.False(duplicateInventory);
        Assert.False(duplicateReaderNumber);
        Assert.Single(database.Service.GetAllCopies());
        Assert.Single(database.Service.GetAllReaders());
    }

    [Fact]
    public void AddGetAndUpdateReaderAllowsKeepingTheirReaderNumber()
    {
        using var database = CreateDatabase();
        var reader = CreateReader(readerNumber: "  R-001  ");

        var added = database.Service.AddReader(reader);

        Assert.True(added.IsSuccess);
        Assert.Equal("R-001", added.Value!.ReaderNumber);
        Assert.Single(database.Service.GetAllReaders());

        var updated = database.Service.UpdateReader(
            new Reader(
                reader.Id,
                " R-001 ",
                "Мария Иванова",
                ReaderType.Student,
                "9б",
                12,
                "maria@example.test"));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Мария Иванова", database.Service.GetReaderById(reader.Id)!.FullName);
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
        using var database = CreateDatabase();
        var result = database.Service.AddReader(
            new Reader(Guid.NewGuid(), readerNumber, fullName, ReaderType.Student, "10а", 1, null));

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedMessage, result.ErrorMessage);
        Assert.Empty(database.Service.GetAllReaders());
    }

    [Fact]
    public void AddAndUpdateReaderEnforceCaseInsensitiveUniqueNumbers()
    {
        using var database = CreateDatabase();
        var firstReader = CreateReader(readerNumber: "CARD-1");
        var secondReader = CreateReader(readerNumber: "CARD-2");
        Assert.True(database.Service.AddReader(firstReader).IsSuccess);
        Assert.True(database.Service.AddReader(secondReader).IsSuccess);

        var duplicate = database.Service.AddReader(CreateReader(readerNumber: " card-1 "));
        Assert.False(duplicate.IsSuccess);
        Assert.Contains("Идентификаторът на читателя", duplicate.ErrorMessage);

        var duplicateUpdate = database.Service.UpdateReader(
            new Reader(
                secondReader.Id,
                " card-1 ",
                secondReader.FullName,
                secondReader.Type,
                secondReader.ClassName,
                secondReader.ClassNumber,
                secondReader.Contact));
        Assert.False(duplicateUpdate.IsSuccess);
        Assert.Equal("CARD-2", database.Service.GetReaderById(secondReader.Id)!.ReaderNumber);

        var ownNumberUpdate = database.Service.UpdateReader(
            new Reader(firstReader.Id, " card-1 ", "Променено име", firstReader.Type,
                firstReader.ClassName, firstReader.ClassNumber, firstReader.Contact));
        Assert.True(ownNumberUpdate.IsSuccess);
        Assert.Equal("card-1", database.Service.GetReaderById(firstReader.Id)!.ReaderNumber);
    }

    [Fact]
    public void BorrowCopyCreatesFourteenDayLoanAndPersistsCopyStatus()
    {
        using var database = CreateDatabase();
        var (book, copy, reader) = AddBorrowableRecords(database.Service);
        var loanDate = new DateOnly(2026, 12, 1);

        var result = database.Service.BorrowCopy(reader.Id, copy.Id, loanDate);

        Assert.True(result.IsSuccess);
        Assert.Equal(loanDate, result.Value!.LoanDate);
        Assert.Equal(loanDate.AddDays(14), result.Value.DueDate);
        Assert.Equal(LoanStatus.Active, result.Value.Status);

        var restartedService = new LibraryService(new SqliteLibraryRepository(database.Path));
        Assert.Equal(BookCopyStatus.OnLoan, restartedService.GetBookCopyById(copy.Id)!.Status);
        Assert.Equal(result.Value.Id, restartedService.GetAllLoans().Single().Id);
        Assert.Equal(book.Id, restartedService.GetBookCopyById(copy.Id)!.BookId);
        Assert.Equal(reader.Id, restartedService.GetAllLoans().Single().ReaderId);
        Assert.Equal(reader.ReaderNumber, restartedService.GetReaderById(reader.Id)!.ReaderNumber);
        var manualStatusChange = restartedService.UpdateBookCopy(
            new BookCopy(copy.Id, book.Id, copy.InventoryNumber, BookCopyStatus.Available));
        Assert.False(manualStatusChange.IsSuccess);
    }

    [Fact]
    public void BorrowingAnAlreadyLoanedCopyIsRejectedWithoutSecondActiveLoan()
    {
        using var database = CreateDatabase();
        var (_, copy, reader) = AddBorrowableRecords(database.Service);
        Assert.True(database.Service.BorrowCopy(reader.Id, copy.Id).IsSuccess);

        var duplicate = database.Service.BorrowCopy(reader.Id, copy.Id);

        Assert.False(duplicate.IsSuccess);
        Assert.Contains("не е наличен", duplicate.ErrorMessage);
        Assert.Single(database.Service.GetAllLoans());
        Assert.Single(database.Service.GetAllLoans(), loan => loan.Status == LoanStatus.Active);
    }

    [Theory]
    [InlineData(BookCopyStatus.Damaged)]
    [InlineData(BookCopyStatus.Lost)]
    public void BorrowingUnavailableCopyIsRejected(BookCopyStatus status)
    {
        using var database = CreateDatabase();
        var (book, _, reader) = AddBorrowableRecords(database.Service);
        var unavailableCopy = CreateCopy(book.Id, "INV-NO", status);
        Assert.True(database.Service.AddBookCopy(unavailableCopy).IsSuccess);

        var result = database.Service.BorrowCopy(reader.Id, unavailableCopy.Id);

        Assert.False(result.IsSuccess);
        Assert.Contains("не е наличен", result.ErrorMessage);
        Assert.Empty(database.Service.GetAllLoans());
    }

    [Fact]
    public void BorrowingRejectsMissingReaderOrCopyAndInactiveReader()
    {
        using var database = CreateDatabase();
        var (book, copy, reader) = AddBorrowableRecords(database.Service);

        var missingReader = database.Service.BorrowCopy(Guid.NewGuid(), copy.Id);
        Assert.False(missingReader.IsSuccess);
        Assert.Equal("Избраният читател не съществува.", missingReader.ErrorMessage);

        var missingCopy = database.Service.BorrowCopy(reader.Id, Guid.NewGuid());
        Assert.False(missingCopy.IsSuccess);
        Assert.Equal("Избраният екземпляр не съществува.", missingCopy.ErrorMessage);

        var inactiveReader = CreateReader("INACTIVE", status: ReaderStatus.Inactive);
        Assert.True(database.Service.AddReader(inactiveReader).IsSuccess);
        var inactiveResult = database.Service.BorrowCopy(inactiveReader.Id, copy.Id);
        Assert.False(inactiveResult.IsSuccess);
        Assert.Contains("неактивен", inactiveResult.ErrorMessage);
        Assert.Empty(database.Service.GetAllLoans());
        Assert.Equal(book.Id, database.Service.GetBookCopyById(copy.Id)!.BookId);
    }

    [Fact]
    public void BorrowingIsBlockedForOverdueReaderOrWhenThreeLoansAreActive()
    {
        using var database = CreateDatabase();
        var reader = CreateReader();
        Assert.True(database.Service.AddReader(reader).IsSuccess);
        var books = Enumerable.Range(1, 5).Select(index => CreateBook($"Книга {index}")).ToArray();
        foreach (var book in books)
        {
            Assert.True(database.Service.AddBook(book).IsSuccess);
        }

        var copies = books.Select((book, index) => CreateCopy(book.Id, $"INV-{index}")).ToArray();
        foreach (var copy in copies)
        {
            Assert.True(database.Service.AddBookCopy(copy).IsSuccess);
        }

        var today = new DateOnly(2026, 12, 22);
        Assert.True(database.Service.BorrowCopy(reader.Id, copies[0].Id, today.AddDays(-20)).IsSuccess);
        Assert.Single(database.Service.GetOverdueLoans(today));
        var overdueAttempt = database.Service.BorrowCopy(reader.Id, copies[1].Id, today);
        Assert.False(overdueAttempt.IsSuccess);
        Assert.Contains("просрочено", overdueAttempt.ErrorMessage);

        using var limitDatabase = CreateDatabase();
        var limitReader = CreateReader();
        Assert.True(limitDatabase.Service.AddReader(limitReader).IsSuccess);
        var limitBooks = Enumerable.Range(1, 4).Select(index => CreateBook($"Заглавие {index}")).ToArray();
        foreach (var book in limitBooks)
        {
            Assert.True(limitDatabase.Service.AddBook(book).IsSuccess);
        }

        var limitCopies = limitBooks.Select((book, index) => CreateCopy(book.Id, $"LIM-{index}")).ToArray();
        foreach (var copy in limitCopies)
        {
            Assert.True(limitDatabase.Service.AddBookCopy(copy).IsSuccess);
        }

        for (var index = 0; index < LibraryService.MaximumActiveLoans; index++)
        {
            Assert.True(limitDatabase.Service.BorrowCopy(limitReader.Id, limitCopies[index].Id, today).IsSuccess);
        }

        var atLimit = limitDatabase.Service.BorrowCopy(limitReader.Id, limitCopies[3].Id, today);
        Assert.False(atLimit.IsSuccess);
        Assert.Contains("лимит от 3", atLimit.ErrorMessage);
        Assert.Equal(3, limitDatabase.Service.GetActiveLoans().Count);
    }

    [Fact]
    public void BorrowingAnotherCopyOfSameTitleIsRejected()
    {
        using var database = CreateDatabase();
        var (book, firstCopy, reader) = AddBorrowableRecords(database.Service);
        var secondCopy = CreateCopy(book.Id, "INV-002");
        Assert.True(database.Service.AddBookCopy(secondCopy).IsSuccess);
        Assert.True(database.Service.BorrowCopy(reader.Id, firstCopy.Id).IsSuccess);

        var duplicateTitle = database.Service.BorrowCopy(reader.Id, secondCopy.Id);

        Assert.False(duplicateTitle.IsSuccess);
        Assert.Contains("вече има активно заемане", duplicateTitle.ErrorMessage);
        Assert.Single(database.Service.GetActiveLoans());
    }

    [Fact]
    public async Task ConcurrentBorrowingOfOneCopyCreatesOnlyOneActiveLoan()
    {
        using var database = CreateDatabase();
        var (book, copy, firstReader) = AddBorrowableRecords(database.Service);
        var secondReader = CreateReader("R-002");
        Assert.True(database.Service.AddReader(secondReader).IsSuccess);

        var results = await Task.WhenAll(
            Task.Run(() => database.Service.BorrowCopy(firstReader.Id, copy.Id)),
            Task.Run(() => database.Service.BorrowCopy(secondReader.Id, copy.Id)));

        Assert.Single(results, result => result.IsSuccess);
        Assert.Single(database.Service.GetActiveLoans());
        Assert.Equal(BookCopyStatus.OnLoan, database.Service.GetBookCopyById(copy.Id)!.Status);
        Assert.Equal(book.Id, database.Service.GetBookCopyById(copy.Id)!.BookId);
    }

    [Fact]
    public void ReturnLoanReleasesCopyAndAllowsSubsequentBorrow()
    {
        using var database = CreateDatabase();
        var (_, copy, reader) = AddBorrowableRecords(database.Service);
        var borrowed = database.Service.BorrowCopy(reader.Id, copy.Id, new DateOnly(2026, 12, 1));
        Assert.True(borrowed.IsSuccess);

        var returnDate = new DateOnly(2026, 12, 16);
        var returned = database.Service.ReturnLoan(borrowed.Value!.Id, returnDate);

        Assert.True(returned.IsSuccess);
        Assert.Equal(LoanStatus.Returned, returned.Value!.Status);
        Assert.Equal(returnDate, returned.Value.ReturnDate);
        Assert.Equal(BookCopyStatus.Available, database.Service.GetBookCopyById(copy.Id)!.Status);
        Assert.Empty(database.Service.GetOverdueLoans(new DateOnly(2026, 12, 22)));
        Assert.True(database.Service.BorrowCopy(reader.Id, copy.Id, returnDate).IsSuccess);
    }

    [Fact]
    public void OverdueDaysRespectTodayBoundariesAndExcludeReturnedLoans()
    {
        using var database = CreateDatabase();
        var today = new DateOnly(2026, 12, 22);
        var service = new LibraryService(
            database.Repository,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)));

        var tomorrowRecords = AddBorrowableRecords(service, "R-TOMORROW");
        var tomorrowLoan = service.BorrowCopy(
            tomorrowRecords.Reader.Id,
            tomorrowRecords.Copy.Id,
            today.AddDays(-13)).Value!;
        var todayRecords = AddBorrowableRecords(service, "R-TODAY");
        var todayLoan = service.BorrowCopy(
            todayRecords.Reader.Id,
            todayRecords.Copy.Id,
            today.AddDays(-14)).Value!;
        var yesterdayRecords = AddBorrowableRecords(service, "R-YESTERDAY");
        var yesterdayLoan = service.BorrowCopy(
            yesterdayRecords.Reader.Id,
            yesterdayRecords.Copy.Id,
            today.AddDays(-15)).Value!;

        Assert.Equal(0, service.GetDaysOverdue(tomorrowLoan));
        Assert.Equal(0, service.GetDaysOverdue(todayLoan));
        Assert.Equal(1, service.GetDaysOverdue(yesterdayLoan));
        var overdueRow = new SchoolLibrary.UI.ViewModels.LoanRowViewModel(
            yesterdayLoan,
            "Книга",
            "INV-001",
            "Мария Иванова",
            "R-001",
            service.GetDaysOverdue(yesterdayLoan));
        Assert.True(overdueRow.IsOverdue);
        Assert.Equal(1, overdueRow.DaysOverdue);
        Assert.Contains("Просрочено", overdueRow.StatusLabel);
        Assert.Single(service.GetOverdueLoans());
        Assert.Equal(yesterdayLoan.Id, service.GetOverdueLoans().Single().Id);

        var returned = service.ReturnLoan(yesterdayLoan.Id);

        Assert.True(returned.IsSuccess);
        Assert.Equal(0, service.GetDaysOverdue(returned.Value!));
        Assert.DoesNotContain(returned.Value, service.GetOverdueLoans());
    }

    [Fact]
    public void ReturningOverdueLoanRestoresBorrowingEligibility()
    {
        using var database = CreateDatabase();
        var today = new DateOnly(2026, 12, 22);
        var service = new LibraryService(
            database.Repository,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)));
        var reader = CreateReader();
        var overdueBook = CreateBook("Просрочена");
        var availableBook = CreateBook("Свободна");
        var overdueCopy = CreateCopy(overdueBook.Id, "OD-001");
        var availableCopy = CreateCopy(availableBook.Id, "OD-002");
        Assert.True(service.AddReader(reader).IsSuccess);
        Assert.True(service.AddBook(overdueBook).IsSuccess);
        Assert.True(service.AddBook(availableBook).IsSuccess);
        Assert.True(service.AddBookCopy(overdueCopy).IsSuccess);
        Assert.True(service.AddBookCopy(availableCopy).IsSuccess);
        var overdueLoan = service.BorrowCopy(
            reader.Id,
            overdueCopy.Id,
            today.AddDays(-15)).Value!;

        var blocked = service.BorrowCopy(reader.Id, availableCopy.Id);
        Assert.False(blocked.IsSuccess);
        Assert.Contains("просрочено", blocked.ErrorMessage);

        var returned = service.ReturnLoan(overdueLoan.Id);

        Assert.True(returned.IsSuccess);
        Assert.Equal(today, returned.Value!.ReturnDate);
        Assert.Empty(service.GetOverdueLoans());
        Assert.True(service.BorrowCopy(reader.Id, availableCopy.Id).IsSuccess);
    }

    [Fact]
    public void PersistenceRoundTripRestoresBookCopyReaderAndLoanAcrossRepositoryInstances()
    {
        using var database = CreateDatabase();
        var (book, copy, reader) = AddBorrowableRecords(database.Service);
        var loanDate = new DateOnly(2026, 12, 1);
        var loan = database.Service.BorrowCopy(reader.Id, copy.Id, loanDate).Value!;

        var reopenedService = new LibraryService(new SqliteLibraryRepository(database.Path));
        var persistedBook = reopenedService.GetBookById(book.Id);
        var persistedCopy = reopenedService.GetBookCopyById(copy.Id);
        var persistedReader = reopenedService.GetReaderById(reader.Id);
        var persistedLoan = reopenedService.GetLoanById(loan.Id);

        Assert.NotNull(persistedBook);
        Assert.Equal(book.Title, persistedBook.Title);
        Assert.NotNull(persistedCopy);
        Assert.Equal(book.Id, persistedCopy.BookId);
        Assert.Equal(BookCopyStatus.OnLoan, persistedCopy.Status);
        Assert.NotNull(persistedReader);
        Assert.Equal(reader.ReaderNumber, persistedReader.ReaderNumber);
        Assert.NotNull(persistedLoan);
        Assert.Equal(reader.Id, persistedLoan.ReaderId);
        Assert.Equal(copy.Id, persistedLoan.BookCopyId);
        Assert.Equal(LoanStatus.Active, persistedLoan.Status);
        Assert.Equal(loanDate.AddDays(14), persistedLoan.DueDate);

        Assert.True(reopenedService.ReturnLoan(loan.Id, loanDate.AddDays(15)).IsSuccess);
        var returnedService = new LibraryService(new SqliteLibraryRepository(database.Path));
        Assert.Equal(LoanStatus.Returned, returnedService.GetLoanById(loan.Id)!.Status);
        Assert.Equal(loanDate.AddDays(15), returnedService.GetLoanById(loan.Id)!.ReturnDate);
        Assert.Equal(BookCopyStatus.Available, returnedService.GetBookCopyById(copy.Id)!.Status);
    }

    [Fact]
    public void ReturningUnknownOrAlreadyReturnedLoanIsRejected()
    {
        using var database = CreateDatabase();
        var (_, copy, reader) = AddBorrowableRecords(database.Service);
        var unknown = database.Service.ReturnLoan(Guid.NewGuid());
        Assert.False(unknown.IsSuccess);
        Assert.Equal("Заемането не съществува.", unknown.ErrorMessage);

        var borrowed = database.Service.BorrowCopy(reader.Id, copy.Id);
        Assert.True(borrowed.IsSuccess);
        Assert.True(database.Service.ReturnLoan(borrowed.Value!.Id).IsSuccess);

        var returnedAgain = database.Service.ReturnLoan(borrowed.Value.Id);
        Assert.False(returnedAgain.IsSuccess);
        Assert.Equal("Това заемане вече е приключено.", returnedAgain.ErrorMessage);
        Assert.Equal(BookCopyStatus.Available, database.Service.GetBookCopyById(copy.Id)!.Status);
    }

    [Fact]
    public void SeederLoadsDemoDataOnlyOnceWithConsistentLoanStatuses()
    {
        using var database = CreateDatabase();
        var seeder = new DatabaseSeeder(database.Repository);

        seeder.SeedIfEmpty();
        seeder.SeedIfEmpty();

        Assert.Equal(6, database.Service.GetAllBooks().Count);
        Assert.Equal(12, database.Service.GetAllCopies().Count);
        Assert.Equal(5, database.Service.GetAllReaders().Count);
        Assert.Equal(3, database.Service.GetAllLoans().Count);
        Assert.Equal(2, database.Service.GetActiveLoans().Count);
        var returnedLoan = Assert.Single(
            database.Service.GetAllLoans(),
            loan => loan.Status == LoanStatus.Returned);
        Assert.NotNull(returnedLoan.ReturnDate);
        Assert.Equal(
            BookCopyStatus.Available,
            database.Service.GetBookCopyById(returnedLoan.BookCopyId)!.Status);
        Assert.All(
            database.Service.GetActiveLoans(),
            loan => Assert.Equal(BookCopyStatus.OnLoan, database.Service.GetBookCopyById(loan.BookCopyId)!.Status));
        Assert.Contains(database.Service.GetAllCopies(), copy => copy.Status == BookCopyStatus.Damaged);
        Assert.Contains(database.Service.GetAllReaders(), reader => reader.Status == ReaderStatus.Inactive);
    }

    private static TestDatabase CreateDatabase() => new();

    private static MainWindow CreateAndVerifyInitialWindow(LibraryService service)
    {
        var viewModel = new MainViewModel(service);
        var bindingTrace = PresentationTraceSources.DataBindingSource;
        var previousLevel = bindingTrace.Switch.Level;
        var bindingOutput = new StringWriter();
        using var listener = new TextWriterTraceListener(bindingOutput);
        bindingTrace.Switch.Level = SourceLevels.Error;
        bindingTrace.Listeners.Add(listener);

        try
        {
            var window = new MainWindow(viewModel);

            Assert.Same(viewModel, window.DataContext);
            Assert.Equal(6, viewModel.Books.Books.Count);
            Assert.Equal(2, viewModel.Books.Copies.Count);
            Assert.Equal(5, viewModel.Readers.Readers.Count);
            Assert.Equal(12, viewModel.Loans.Copies.Count);
            Assert.Equal(3, viewModel.Loans.Loans.Count);
            Assert.True(viewModel.Loans.OverdueCount > 0);

            window.Show();
            window.UpdateLayout();
            window.Close();
            listener.Flush();
            Assert.DoesNotContain(
                "error",
                bindingOutput.ToString(),
                StringComparison.OrdinalIgnoreCase);
            return window;
        }
        finally
        {
            bindingTrace.Listeners.Remove(listener);
            bindingTrace.Switch.Level = previousLevel;
        }
    }

    private static void RunOnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static (Book Book, BookCopy Copy, Reader Reader) AddBorrowableRecords(
        LibraryService service,
        string readerNumber = "R-001")
    {
        var book = CreateBook();
        var copy = CreateCopy(book.Id, $"INV-{readerNumber}");
        var reader = CreateReader(readerNumber);
        Assert.True(service.AddBook(book).IsSuccess);
        Assert.True(service.AddBookCopy(copy).IsSuccess);
        Assert.True(service.AddReader(reader).IsSuccess);
        return (book, copy, reader);
    }

    private static Book CreateBook(string title = "Книга") =>
        new(Guid.NewGuid(), title, "Автор", "Роман", 2020);

    private static BookCopy CreateCopy(
        Guid bookId,
        string inventoryNumber,
        BookCopyStatus status = BookCopyStatus.Available) =>
        new(Guid.NewGuid(), bookId, inventoryNumber, status);

    private static Reader CreateReader(
        string readerNumber = "R-001",
        ReaderStatus status = ReaderStatus.Active) =>
        new(
            Guid.NewGuid(),
            readerNumber,
            "Мария Иванова",
            ReaderType.Student,
            "10а",
            1,
            "maria@example.test",
            status);

    private sealed class FixedTimeProvider(DateTimeOffset localNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => localNow;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class TestDatabase : IDisposable
    {
        public TestDatabase()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"school-library-test-{Guid.NewGuid():N}.db");
            Repository = new SqliteLibraryRepository(Path);
            Repository.Initialize();
            Service = new LibraryService(Repository);
        }

        public string Path { get; }
        public SqliteLibraryRepository Repository { get; }
        public LibraryService Service { get; }

        public void Dispose()
        {
            foreach (var file in new[] { Path, $"{Path}-shm", $"{Path}-wal" })
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}
