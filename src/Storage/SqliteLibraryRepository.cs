using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using SchoolLibrary.Domain.Enums;
using SchoolLibrary.Domain.Models;

namespace SchoolLibrary.Storage;

/// <summary>Persists library records in a local SQLite database.</summary>
public sealed class SqliteLibraryRepository : ILibraryRepository
{
    private readonly string _connectionString;

    public SqliteLibraryRepository(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        var fullPath = Path.GetFullPath(databasePath);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
        DatabasePath = fullPath;
    }

    public string DatabasePath { get; }

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Books (
                Id TEXT NOT NULL PRIMARY KEY,
                Title TEXT NOT NULL,
                Author TEXT NOT NULL,
                Genre TEXT NOT NULL,
                PublicationYear INTEGER NOT NULL CHECK (PublicationYear BETWEEN 1000 AND 9999)
            );
            CREATE TABLE IF NOT EXISTS BookCopies (
                Id TEXT NOT NULL PRIMARY KEY,
                BookId TEXT NOT NULL REFERENCES Books(Id) ON DELETE RESTRICT,
                InventoryNumber TEXT NOT NULL COLLATE NOCASE UNIQUE,
                InventoryNumberKey TEXT NOT NULL UNIQUE,
                Status INTEGER NOT NULL CHECK (Status BETWEEN 0 AND 3),
                Notes TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS Readers (
                Id TEXT NOT NULL PRIMARY KEY,
                ReaderNumber TEXT NOT NULL COLLATE NOCASE UNIQUE,
                ReaderNumberKey TEXT NOT NULL UNIQUE,
                FullName TEXT NOT NULL,
                Type INTEGER NOT NULL CHECK (Type BETWEEN 0 AND 1),
                ClassName TEXT NULL,
                ClassNumber INTEGER NULL CHECK (ClassNumber IS NULL OR ClassNumber > 0),
                Contact TEXT NULL,
                Status INTEGER NOT NULL CHECK (Status BETWEEN 0 AND 1)
            );
            CREATE TABLE IF NOT EXISTS Loans (
                Id TEXT NOT NULL PRIMARY KEY,
                ReaderId TEXT NOT NULL REFERENCES Readers(Id) ON DELETE RESTRICT,
                BookCopyId TEXT NOT NULL REFERENCES BookCopies(Id) ON DELETE RESTRICT,
                LoanDate TEXT NOT NULL,
                DueDate TEXT NOT NULL,
                ReturnDate TEXT NULL,
                Status INTEGER NOT NULL CHECK (Status BETWEEN 0 AND 1),
                CHECK (
                    (Status = 0 AND ReturnDate IS NULL) OR
                    (Status = 1 AND ReturnDate IS NOT NULL)
                )
            );
            CREATE UNIQUE INDEX IF NOT EXISTS UX_Loans_ActiveCopy
                ON Loans(BookCopyId) WHERE Status = 0;
            CREATE INDEX IF NOT EXISTS IX_Loans_ReaderStatus
                ON Loans(ReaderId, Status);
            """;
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<Book> GetAllBooks() =>
        Read(session => session.GetAllBooks());

    public Book? GetBookById(Guid id) =>
        Read(session => session.GetBookById(id));

    public bool AddBook(Book book) =>
        Write(session => session.AddBook(book));

    public bool UpdateBook(Book book) =>
        Write(session => session.UpdateBook(book));

    public IReadOnlyList<BookCopy> GetAllCopies() =>
        Read(session => session.GetAllCopies());

    public IReadOnlyList<BookCopy> GetCopiesByBookId(Guid bookId) =>
        Read(session => session.GetCopiesByBookId(bookId));

    public BookCopy? GetBookCopyById(Guid id) =>
        Read(session => session.GetBookCopyById(id));

    public bool AddBookCopy(BookCopy copy) =>
        Write(session => session.AddBookCopy(copy));

    public bool UpdateBookCopy(BookCopy copy) =>
        Write(session => session.UpdateBookCopy(copy));

    public IReadOnlyList<Reader> GetAllReaders() =>
        Read(session => session.GetAllReaders());

    public Reader? GetReaderById(Guid id) =>
        Read(session => session.GetReaderById(id));

    public bool AddReader(Reader reader) =>
        Write(session => session.AddReader(reader));

    public bool UpdateReader(Reader reader) =>
        Write(session => session.UpdateReader(reader));

    public IReadOnlyList<Loan> GetAllLoans() =>
        Read(session => session.GetAllLoans());

    public Loan? GetLoanById(Guid id) =>
        Read(session => session.GetLoanById(id));

    public IReadOnlyList<Loan> GetActiveLoans() =>
        GetAllLoans().Where(loan => loan.Status == LoanStatus.Active).ToList();

    public TResult ExecuteInTransaction<TResult>(
        Func<ILibraryRepositoryTransaction, TResult> operation)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        var session = new SqliteLibraryRepositorySession(connection, transaction);
        var result = operation(session);
        if (session.IsCommitted)
        {
            transaction.Commit();
        }

        return result;
    }

    private TResult Read<TResult>(Func<SqliteLibraryRepositorySession, TResult> operation)
    {
        using var connection = OpenConnection();
        return operation(new SqliteLibraryRepositorySession(connection, transaction: null));
    }

    private TResult Write<TResult>(Func<SqliteLibraryRepositorySession, TResult> operation) =>
        Read(operation);

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();
        return connection;
    }
}

internal sealed class SqliteLibraryRepositorySession : ILibraryRepositoryTransaction
{
    private readonly SqliteConnection _connection;
    private readonly SqliteTransaction? _transaction;

    public SqliteLibraryRepositorySession(
        SqliteConnection connection,
        SqliteTransaction? transaction)
    {
        _connection = connection;
        _transaction = transaction;
    }

    public bool IsCommitted { get; private set; }

    public IReadOnlyList<Book> GetAllBooks()
    {
        using var command = CreateCommand(
            "SELECT Id, Title, Author, Genre, PublicationYear FROM Books ORDER BY Title;");
        using var reader = command.ExecuteReader();
        var books = new List<Book>();
        while (reader.Read())
        {
            books.Add(ReadBook(reader));
        }

        return books;
    }

    public Book? GetBookById(Guid id)
    {
        using var command = CreateCommand(
            "SELECT Id, Title, Author, Genre, PublicationYear FROM Books WHERE Id = $id;");
        command.Parameters.AddWithValue("$id", id.ToString());
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadBook(reader) : null;
    }

    public bool AddBook(Book book) =>
        ExecuteInsert(
            "INSERT INTO Books (Id, Title, Author, Genre, PublicationYear) " +
            "VALUES ($id, $title, $author, $genre, $year);",
            ("$id", book.Id.ToString()),
            ("$title", book.Title),
            ("$author", book.Author),
            ("$genre", book.Genre),
            ("$year", book.PublicationYear));

    public bool UpdateBook(Book book) =>
        ExecuteUpdate(
            "UPDATE Books SET Title = $title, Author = $author, Genre = $genre, " +
            "PublicationYear = $year WHERE Id = $id;",
            ("$id", book.Id.ToString()),
            ("$title", book.Title),
            ("$author", book.Author),
            ("$genre", book.Genre),
            ("$year", book.PublicationYear));

    public IReadOnlyList<BookCopy> GetAllCopies()
    {
        using var command = CreateCommand(
            "SELECT Id, BookId, InventoryNumber, Status, Notes FROM BookCopies ORDER BY InventoryNumber;");
        using var reader = command.ExecuteReader();
        var copies = new List<BookCopy>();
        while (reader.Read())
        {
            copies.Add(ReadBookCopy(reader));
        }

        return copies;
    }

    public IReadOnlyList<BookCopy> GetCopiesByBookId(Guid bookId)
    {
        using var command = CreateCommand(
            "SELECT Id, BookId, InventoryNumber, Status, Notes FROM BookCopies " +
            "WHERE BookId = $bookId ORDER BY InventoryNumber;");
        command.Parameters.AddWithValue("$bookId", bookId.ToString());
        using var reader = command.ExecuteReader();
        var copies = new List<BookCopy>();
        while (reader.Read())
        {
            copies.Add(ReadBookCopy(reader));
        }

        return copies;
    }

    public BookCopy? GetBookCopyById(Guid id)
    {
        using var command = CreateCommand(
            "SELECT Id, BookId, InventoryNumber, Status, Notes FROM BookCopies WHERE Id = $id;");
        command.Parameters.AddWithValue("$id", id.ToString());
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadBookCopy(reader) : null;
    }

    public bool AddBookCopy(BookCopy copy) =>
        ExecuteInsert(
            "INSERT INTO BookCopies (Id, BookId, InventoryNumber, InventoryNumberKey, Status, Notes) " +
            "VALUES ($id, $bookId, $inventoryNumber, $inventoryNumberKey, $status, $notes);",
            ("$id", copy.Id.ToString()),
            ("$bookId", copy.BookId.ToString()),
            ("$inventoryNumber", copy.InventoryNumber),
            ("$inventoryNumberKey", NormalizeUniqueKey(copy.InventoryNumber)),
            ("$status", (int)copy.Status),
            ("$notes", DbValue(copy.Notes)));

    public bool UpdateBookCopy(BookCopy copy) =>
        ExecuteUpdate(
            "UPDATE BookCopies SET BookId = $bookId, InventoryNumber = $inventoryNumber, " +
            "InventoryNumberKey = $inventoryNumberKey, " +
            "Status = $status, Notes = $notes WHERE Id = $id;",
            ("$id", copy.Id.ToString()),
            ("$bookId", copy.BookId.ToString()),
            ("$inventoryNumber", copy.InventoryNumber),
            ("$inventoryNumberKey", NormalizeUniqueKey(copy.InventoryNumber)),
            ("$status", (int)copy.Status),
            ("$notes", DbValue(copy.Notes)));

    public IReadOnlyList<Reader> GetAllReaders()
    {
        using var command = CreateCommand(
            "SELECT Id, ReaderNumber, FullName, Type, ClassName, ClassNumber, Contact, Status " +
            "FROM Readers ORDER BY FullName;");
        using var reader = command.ExecuteReader();
        var readers = new List<Reader>();
        while (reader.Read())
        {
            readers.Add(ReadReader(reader));
        }

        return readers;
    }

    public Reader? GetReaderById(Guid id)
    {
        using var command = CreateCommand(
            "SELECT Id, ReaderNumber, FullName, Type, ClassName, ClassNumber, Contact, Status " +
            "FROM Readers WHERE Id = $id;");
        command.Parameters.AddWithValue("$id", id.ToString());
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadReader(reader) : null;
    }

    public bool AddReader(Reader reader) =>
        ExecuteInsert(
            "INSERT INTO Readers (Id, ReaderNumber, ReaderNumberKey, FullName, Type, ClassName, ClassNumber, Contact, Status) " +
            "VALUES ($id, $readerNumber, $readerNumberKey, $fullName, $type, $className, $classNumber, $contact, $status);",
            ("$id", reader.Id.ToString()),
            ("$readerNumber", reader.ReaderNumber),
            ("$readerNumberKey", NormalizeUniqueKey(reader.ReaderNumber)),
            ("$fullName", reader.FullName),
            ("$type", (int)reader.Type),
            ("$className", DbValue(reader.ClassName)),
            ("$classNumber", DbValue(reader.ClassNumber)),
            ("$contact", DbValue(reader.Contact)),
            ("$status", (int)reader.Status));

    public bool UpdateReader(Reader reader) =>
        ExecuteUpdate(
            "UPDATE Readers SET ReaderNumber = $readerNumber, ReaderNumberKey = $readerNumberKey, " +
            "FullName = $fullName, Type = $type, " +
            "ClassName = $className, ClassNumber = $classNumber, Contact = $contact, Status = $status " +
            "WHERE Id = $id;",
            ("$id", reader.Id.ToString()),
            ("$readerNumber", reader.ReaderNumber),
            ("$readerNumberKey", NormalizeUniqueKey(reader.ReaderNumber)),
            ("$fullName", reader.FullName),
            ("$type", (int)reader.Type),
            ("$className", DbValue(reader.ClassName)),
            ("$classNumber", DbValue(reader.ClassNumber)),
            ("$contact", DbValue(reader.Contact)),
            ("$status", (int)reader.Status));

    public IReadOnlyList<Loan> GetAllLoans()
    {
        using var command = CreateCommand(
            "SELECT Id, ReaderId, BookCopyId, LoanDate, DueDate, ReturnDate FROM Loans ORDER BY LoanDate DESC;");
        using var reader = command.ExecuteReader();
        var loans = new List<Loan>();
        while (reader.Read())
        {
            loans.Add(ReadLoan(reader));
        }

        return loans;
    }

    public Loan? GetLoanById(Guid id)
    {
        using var command = CreateCommand(
            "SELECT Id, ReaderId, BookCopyId, LoanDate, DueDate, ReturnDate FROM Loans WHERE Id = $id;");
        command.Parameters.AddWithValue("$id", id.ToString());
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadLoan(reader) : null;
    }

    public bool AddLoan(Loan loan) =>
        ExecuteInsert(
            "INSERT INTO Loans (Id, ReaderId, BookCopyId, LoanDate, DueDate, ReturnDate, Status) " +
            "VALUES ($id, $readerId, $copyId, $loanDate, $dueDate, $returnDate, $status);",
            ("$id", loan.Id.ToString()),
            ("$readerId", loan.ReaderId.ToString()),
            ("$copyId", loan.BookCopyId.ToString()),
            ("$loanDate", FormatDate(loan.LoanDate)),
            ("$dueDate", FormatDate(loan.DueDate)),
            ("$returnDate", loan.ReturnDate.HasValue ? FormatDate(loan.ReturnDate.Value) : DBNull.Value),
            ("$status", (int)loan.Status));

    public bool UpdateLoan(Loan loan) =>
        ExecuteUpdate(
            "UPDATE Loans SET ReaderId = $readerId, BookCopyId = $copyId, LoanDate = $loanDate, " +
            "DueDate = $dueDate, ReturnDate = $returnDate, Status = $status WHERE Id = $id;",
            ("$id", loan.Id.ToString()),
            ("$readerId", loan.ReaderId.ToString()),
            ("$copyId", loan.BookCopyId.ToString()),
            ("$loanDate", FormatDate(loan.LoanDate)),
            ("$dueDate", FormatDate(loan.DueDate)),
            ("$returnDate", loan.ReturnDate.HasValue ? FormatDate(loan.ReturnDate.Value) : DBNull.Value),
            ("$status", (int)loan.Status));

    public void Commit()
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("Commit е достъпен само в транзакция.");
        }

        IsCommitted = true;
    }

    private SqliteCommand CreateCommand(string text)
    {
        var command = _connection.CreateCommand();
        command.Transaction = _transaction;
        command.CommandText = text;
        return command;
    }

    private bool ExecuteInsert(string sql, params (string Name, object Value)[] parameters) =>
        ExecuteWrite(sql, parameters) == 1;

    private bool ExecuteUpdate(string sql, params (string Name, object Value)[] parameters) =>
        ExecuteWrite(sql, parameters) == 1;

    private int ExecuteWrite(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        try
        {
            return command.ExecuteNonQuery();
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            return 0;
        }
    }

    private static Book ReadBook(SqliteDataReader reader) =>
        new(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4));

    private static BookCopy ReadBookCopy(SqliteDataReader reader) =>
        new(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            reader.GetString(2),
            (BookCopyStatus)reader.GetInt32(3),
            reader.IsDBNull(4) ? null : reader.GetString(4));

    private static Reader ReadReader(SqliteDataReader reader) =>
        new(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            (ReaderType)reader.GetInt32(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetInt32(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            (ReaderStatus)reader.GetInt32(7));

    private static Loan ReadLoan(SqliteDataReader reader) =>
        new(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            Guid.Parse(reader.GetString(2)),
            ParseDate(reader.GetString(3)),
            ParseDate(reader.GetString(4)),
            reader.IsDBNull(5) ? null : ParseDate(reader.GetString(5)));

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string NormalizeUniqueKey(string value) =>
        value.Trim().ToUpperInvariant();

    private static DateOnly ParseDate(string date) =>
        DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static object DbValue(object? value) => value ?? DBNull.Value;
}
