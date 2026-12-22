using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;
using SchoolLibrary.Storage;

namespace SchoolLibrary.Application;

/// <summary>Atomically loads a Bulgarian school-library demo dataset into an empty database.</summary>
public sealed class DatabaseSeeder
{
    private readonly ILibraryRepository _repository;

    public DatabaseSeeder(ILibraryRepository repository)
    {
        _repository = repository;
    }

    public void SeedIfEmpty()
    {
        _repository.ExecuteInTransaction(transaction =>
        {
            if (transaction.GetAllBooks().Count != 0 ||
                transaction.GetAllCopies().Count != 0 ||
                transaction.GetAllReaders().Count != 0 ||
                transaction.GetAllLoans().Count != 0)
            {
                return false;
            }

            var books = new[]
            {
                NewBook("Под игото", "Иван Вазов", "Роман", 1894),
                NewBook("Бай Ганьо", "Алеко Константинов", "Сатира", 1895),
                NewBook("Железният светилник", "Димитър Талев", "Роман", 1952),
                NewBook("Тютюн", "Димитър Димов", "Роман", 1951),
                NewBook("Малкият принц", "Антоан дьо Сент-Екзюпери", "Повест", 1943),
                NewBook("Ян Бибиян", "Елин Пелин", "Детска литература", 1933)
            };

            foreach (var book in books)
            {
                Ensure(transaction.AddBook(book), "Неуспешно зареждане на примерна книга.");
            }

            var readers = new[]
            {
                NewReader("ST-1001", "Георги Петров", ReaderType.Student, "10а", ReaderStatus.Active),
                NewReader("ST-1002", "Мария Иванова", ReaderType.Student, "9б", ReaderStatus.Active),
                NewReader("T-0201", "Елена Димитрова", ReaderType.Teacher, null, ReaderStatus.Active),
                NewReader("ST-1004", "Николай Георгиев", ReaderType.Student, "11а", ReaderStatus.Inactive),
                NewReader("ST-1005", "Анна Николова", ReaderType.Student, "8в", ReaderStatus.Active)
            };

            foreach (var reader in readers)
            {
                Ensure(transaction.AddReader(reader), "Неуспешно зареждане на примерен читател.");
            }

            var copies = new List<BookCopy>();
            var inventory = 1;
            foreach (var (book, bookIndex) in books.Select((book, index) => (book, index)))
            {
                for (var copyNumber = 0; copyNumber < 2; copyNumber++)
                {
                    var status = bookIndex == 2 && copyNumber == 1
                        ? BookCopyStatus.Damaged
                        : bookIndex < 2 && copyNumber == 0
                            ? BookCopyStatus.OnLoan
                            : BookCopyStatus.Available;
                    var copy = new BookCopy(
                        Guid.NewGuid(),
                        book.Id,
                        $"INV-{inventory++:000}",
                        status,
                        status == BookCopyStatus.Damaged ? "Повредена подвързия." : null);
                    Ensure(transaction.AddBookCopy(copy), "Неуспешно зареждане на примерен екземпляр.");
                    copies.Add(copy);
                }
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var loans = new[]
            {
                new Loan(
                    Guid.NewGuid(), readers[0].Id, copies[0].Id,
                    today.AddDays(-20), today.AddDays(-6), returnDate: null),
                new Loan(
                    Guid.NewGuid(), readers[1].Id, copies[2].Id,
                    today.AddDays(-4), today.AddDays(10), returnDate: null),
                new Loan(
                    Guid.NewGuid(), readers[2].Id, copies[6].Id,
                    today.AddDays(-30), today.AddDays(-16), today.AddDays(-10))
            };

            foreach (var loan in loans)
            {
                Ensure(transaction.AddLoan(loan), "Неуспешно зареждане на примерно заемане.");
            }

            transaction.Commit();
            return true;
        });
    }

    private static Book NewBook(string title, string author, string genre, int year) =>
        new(Guid.NewGuid(), title, author, genre, year);

    private static Reader NewReader(
        string number,
        string name,
        ReaderType type,
        string? className,
        ReaderStatus status) =>
        new(Guid.NewGuid(), number, name, type, className, null, null, status);

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
