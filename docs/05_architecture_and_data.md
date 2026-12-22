# Архитектура и модел на данните

## Архитектурен преглед

Приложението следва слоеста архитектура с отделени UI, приложни услуги, домейн модели и хранилище. Зависимостите сочат към вътрешните слоеве: UI използва `LibraryService`, услугата използва интерфейс за хранилище и домейн моделите, а конкретното хранилище реализира интерфейса. Това позволява по-късно подмяна на хранилището без промяна на бизнес услугата.

| Слой | Отговорност | Компоненти |
|---|---|---|
| UI | Представяне на информацията и приемане на действията на потребителя. Текущият C# Console UI е само стартиращ скелет; `docs/prototype.html` остава визуална референция за бъдещия интерфейс. | `LibraryConsoleUi` |
| Service / Application | Оркестриране на операциите по каталог, читатели и заемания; бъдещото прилагане на бизнес правилата. | `LibraryService` |
| Domain Models | Представяне на книгите, физическите екземпляри, читателите и заеманията. Не зависи от UI или хранилището. | `Book`, `BookCopy`, `Reader`, `Loan` |
| Storage / Persistence | Договор за четене и запис на данни и негова сменяема имплементация. Текущата in-memory имплементация е незавършен скелет; изборът на постоянна база данни е отложен. | `ILibraryRepository`, `InMemoryLibraryRepository` |

```mermaid
flowchart LR
    User[Библиотекар / Читател] --> UI[UI слой<br/>LibraryConsoleUi]
    UI --> Service[Service слой<br/>LibraryService]
    Service --> Domain[Домейн модели<br/>Book · BookCopy · Reader · Loan]
    Service --> Repository[Интерфейс за хранилище<br/>ILibraryRepository]
    Repository -. реализира се от .-> Storage[Storage / Persistence<br/>InMemoryLibraryRepository]
    Storage -. бъдещо постоянно съхранение .-> Database[(База данни<br/>изборът предстои)]
```

## Основни компоненти и отговорности

| Компонент / клас | Отговорност | Зависимости |
|---|---|---|
| `Book` | Описва заглавие в каталога: заглавие, автор, жанр и година на издаване. | Няма зависимости към други слоеве. |
| `BookCopy` | Описва конкретен физически екземпляр с уникален инвентарен номер и статус. | Свързан е с точно едно `Book`. |
| `Reader` | Описва ученик или учител и съответните данни за идентификация и контакт. | Няма зависимости към други слоеве. |
| `Loan` | Записва заемането на един екземпляр от един читател, датите и евентуалното връщане. | Свързан е с точно един `Reader` и един `BookCopy`. |
| `LibraryService` | Предоставя операции за каталог, читатели, заемане, връщане и просрочия. Бизнес правилата ще бъдат реализирани в следващи спринтове. | `ILibraryRepository` и домейн моделите. |
| `ILibraryRepository` | Дефинира договор за достъп и промяна на книгите, екземплярите, читателите и заеманията. | Домейн моделите. |
| `InMemoryLibraryRepository` | Предназначен е за временна имплементация на договора за хранилище без постоянство на данните. Методите остават TODO в текущия скелет. | `ILibraryRepository` и домейн моделите. |
| `LibraryConsoleUi` | Входна точка за временен UI; по-късно ще приема потребителски действия и ще представя резултатите от услугата. | `LibraryService`. |

## Домейн обекти и връзки

| Обект | Основни данни | Връзки |
|---|---|---|
| `Book` | Идентификатор, заглавие, автор, жанр, година на издаване | Едно заглавие има един или повече `BookCopy`. |
| `BookCopy` | Идентификатор, инвентарен номер, идентификатор на заглавието, статус | Всеки екземпляр принадлежи на едно `Book` и може да фигурира в нула или повече исторически `Loan` записа. |
| `Reader` | Идентификатор, име, тип читател, клас, номер в клас, контакт | Един читател може да има нула или повече `Loan` записа. |
| `Loan` | Идентификатор, идентификатори на читател и екземпляр, дата на заемане, краен срок, дата на връщане | Всеки запис се отнася до точно един `Reader` и един `BookCopy`. |

Кратностите `0..*` за заеманията позволяват нов читател и нов екземпляр да съществуват преди първо заемане. Връзката `Book`–`BookCopy` е `1` към `1..*`, защото заглавие в каталога има поне един инвентаризиран екземпляр. Това са целеви домейн ограничения; проверките не са реализирани в техническия скелет.

## UML клас диаграма

```mermaid
classDiagram
    class Book {
        +Guid Id
        +string Title
        +string Author
        +string Genre
        +int PublicationYear
        +Book(Guid id, string title, string author, string genre, int publicationYear)
    }

    class BookCopy {
        +Guid Id
        +Guid BookId
        +string InventoryNumber
        +BookCopyStatus Status
        +BookCopy(Guid id, Guid bookId, string inventoryNumber, BookCopyStatus status)
    }

    class Reader {
        +Guid Id
        +string FullName
        +ReaderType Type
        +string? ClassName
        +int? ClassNumber
        +string? Contact
        +Reader(Guid id, string fullName, ReaderType type, string className, int classNumber, string contact)
    }

    class Loan {
        +Guid Id
        +Guid ReaderId
        +Guid BookCopyId
        +DateOnly LoanDate
        +DateOnly DueDate
        +DateOnly? ReturnedOn
        +Loan(Guid id, Guid readerId, Guid bookCopyId, DateOnly loanDate, DateOnly dueDate, DateOnly? returnedOn)
    }

    class LibraryService {
        +LibraryService(ILibraryRepository repository)
        +AddBookAsync(Book book, CancellationToken) Task
        +AddBookCopyAsync(BookCopy copy, CancellationToken) Task
        +SearchBooksAsync(string query, CancellationToken) Task~IReadOnlyList~Book~~
        +RegisterReaderAsync(Reader reader, CancellationToken) Task
        +BorrowCopyAsync(Guid readerId, Guid bookCopyId, CancellationToken) Task~Loan~
        +ReturnLoanAsync(Guid loanId, DateOnly returnedOn, CancellationToken) Task
        +GetOverdueLoansAsync(DateOnly asOfDate, CancellationToken) Task~IReadOnlyList~Loan~~
    }

    class ILibraryRepository {
        <<interface>>
        +GetBookAsync(Guid id, CancellationToken) Task~Book?~
        +GetBookCopyAsync(Guid id, CancellationToken) Task~BookCopy?~
        +GetReaderAsync(Guid id, CancellationToken) Task~Reader?~
        +GetLoanAsync(Guid id, CancellationToken) Task~Loan?~
        +SearchBooksAsync(string query, CancellationToken) Task~IReadOnlyList~Book~~
        +GetLoansForReaderAsync(Guid readerId, CancellationToken) Task~IReadOnlyList~Loan~~
        +GetActiveLoansAsync(CancellationToken) Task~IReadOnlyList~Loan~~
        +AddBookAsync(Book book, CancellationToken) Task
        +AddBookCopyAsync(BookCopy copy, CancellationToken) Task
        +AddReaderAsync(Reader reader, CancellationToken) Task
        +AddLoanAsync(Loan loan, CancellationToken) Task
        +UpdateLoanAsync(Loan loan, CancellationToken) Task
    }

    class InMemoryLibraryRepository {
        +InMemoryLibraryRepository()
    }

    class LibraryConsoleUi {
        +LibraryConsoleUi(LibraryService libraryService)
        +RunAsync(CancellationToken) Task
    }

    class ReaderType {
        <<enumeration>>
        Student
        Teacher
    }

    class BookCopyStatus {
        <<enumeration>>
        Available
        OnLoan
        Damaged
        Lost
    }

    Book "1" --> "1..*" BookCopy : contains
    Reader "1" --> "0..*" Loan : borrows
    BookCopy "1" --> "0..*" Loan : loan history
    Reader ..> ReaderType
    BookCopy ..> BookCopyStatus
    LibraryService ..> Book
    LibraryService ..> BookCopy
    LibraryService ..> Reader
    LibraryService ..> Loan
    LibraryService --> ILibraryRepository : uses
    InMemoryLibraryRepository ..|> ILibraryRepository : implements
    LibraryConsoleUi --> LibraryService : uses
```

## Граница на текущия спринт

В `src/` има компилируем .NET 9 проект със скелети на изброените класове, интерфейс за хранилище, временен Console UI и входна точка. Сигнатурите са налични, но операциите по запис, търсене, заемане, връщане и валидация са маркирани за бъдеща работа. Прототипът `docs/prototype.html` е самостоятелен HTML демонстратор, а не имплементация на C# UI.
