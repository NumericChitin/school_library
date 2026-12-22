# Архитектура и модел на данните

## Архитектурен преглед

Приложението използва MVVM за WPF представянето и разделя UI, Application, Domain и Storage. ViewModel-ите изпращат командите към `LibraryService`; услугата валидира входа и връща типизиран `OperationResult<T>`. `ILibraryRepository` предоставя достъп до данните, така че бизнес операциите да се тестват без WPF.

| Слой | Отговорност | Компоненти |
|---|---|---|
| UI / Presentation | Български WPF изгледи, навигация, таблици и форми. Code-behind единствено получава сглобения ViewModel. | `MainWindow`, `MainViewModel`, `BooksViewModel`, `ReadersViewModel`, `LoansViewModel` |
| Application | Валидира и координира CRUD и процесите по заемане/връщане; бизнес операциите за заеми се изпълняват през транзакционна repository сесия. | `LibraryService`, `OperationResult<T>`, `DatabaseSeeder` |
| Domain Models | Данни за заглавие, физически екземпляр, читател и история на заеманията; статусите са enum типове. | `Book`, `BookCopy`, `Reader`, `Loan`, `LoanStatus` |
| Storage / Persistence | SQLite схема, ограничения и транзакционно хранилище; всяка връзка активира foreign keys. | `ILibraryRepository`, `SqliteLibraryRepository`, `ILibraryRepositoryTransaction` |

```mermaid
flowchart LR
    User[Библиотекар] --> View[WPF изглед<br/>MainWindow]
    View -->     VM[MVVM ViewModels<br/>Books · Readers · Loans]
    VM --> Service[Application<br/>LibraryService]
    Service --> Result[OperationResult]
    Service --> Models[Domain Models<br/>Book · BookCopy · Reader · Loan]
    Service --> Contract[ILibraryRepository]
    Contract -. реализира се от .-> Storage[SqliteLibraryRepository]
    Storage --> Data[(school_library.db<br/>LocalApplicationData)]
    Seeder[DatabaseSeeder] --> Contract
```

## Основни компоненти и отговорности

| Компонент / клас | Отговорност | Зависимости |
|---|---|---|
| `Book` | Представя каталожно заглавие с идентификатор, заглавие, автор, категория и година. ISBN не е включен, защото не присъства във FR-02 и прототипа. | Няма зависимости към други слоеве; може да бъде създадено преди първия физически екземпляр. |
| `BookCopy` | Представя отделен физически екземпляр, свързан с `BookId`, с уникален инвентарен номер, статус и бележки. | Принадлежи на едно `Book`. |
| `Reader` | Представя ученик или учител с вътрешен GUID, уникален номер на читателска карта, роля, клас, контакт и статус. | Няма зависимости към други слоеве. |
| `Loan` | Проследява един екземпляр, зает от един читател, с дата на заемане, срок, дата на връщане и статус. | Свързан е с един `Reader` и един `BookCopy`. |
| `LibraryService` | CRUD, валидации, право на заемане (активен читател, до 3 активни книги, без просрочие и без дубликат на заглавие), срок 14 дни и транзакционни заемане/връщане. | `ILibraryRepository`, домейн моделите. |
| `OperationResult<T>` | Представя успех или потребителско съобщение за неуспех, без невалидните данни да стигат до UI като необработено изключение. | Application слой. |
| `ILibraryRepository` / `ILibraryRepositoryTransaction` | Дефинират CRUD достъпа и ограничената транзакционна сесия, в която услугата проверява правилата и записва заемане/връщане атомарно. | Домейн моделите. |
| `SqliteLibraryRepository` | Създава схемата при стартиране, активира FK-проверки при всяка връзка и съхранява всички домейн записи в SQLite. Уникалните идентификатори имат DB ограничения. | Реализира repository договорите; използва `Microsoft.Data.Sqlite`. |
| `DatabaseSeeder` | В една транзакция при напълно празна база добавя примерни книги, екземпляри, читатели и синхронизирани заеми. Повторно или конкурентно стартиране не добавя дубликати. | `ILibraryRepositoryTransaction`. |
| `MainWindow` | WPF изглед с активни модули „Книги“, „Читатели“ и „Заемания“. | `MainViewModel`. |
| `BooksViewModel` | Управлява каталог, търсене, екземпляри и формите; обновява опциите за заемане след промени. | `LibraryService`. |
| `ReadersViewModel` | Управлява списъка и формата за читатели; обновява опциите за заемане след промени. | `LibraryService`. |
| `LoansViewModel` | Избира читател/екземпляр, показва срока, филтрира заеманията и регистрира връщане; обновява останалите модули. | `LibraryService`, callback за синхронизация. |

## Домейн обекти и връзки

| Обект | Основни данни | Връзки |
|---|---|---|
| `Book` | `Id`, `Title`, `Author`, `Genre`, `PublicationYear` | Едно заглавие може да има нула или повече физически `BookCopy`; всеки екземпляр принадлежи на едно заглавие. |
| `BookCopy` | `Id`, `BookId`, `InventoryNumber`, `Status`, `Notes` | Принадлежи на точно едно заглавие; може да има нула или повече бъдещи исторически `Loan` записи. |
| `Reader` | `Id`, `ReaderNumber`, `FullName`, `Type`, `ClassName`, `ClassNumber`, `Contact`, `Status` | Може да има нула или повече бъдещи `Loan` записи. |
| `Loan` | `Id`, `ReaderId`, `BookCopyId`, `LoanDate`, `DueDate`, `ReturnDate`, `Status` | Всеки запис се отнася до точно един читател и един екземпляр; `ReturnDate` е празна само при активно заемане. |

Кратностите `0..*` позволяват заглавие, читател или екземпляр да съществуват преди първо заемане; книга може временно да няма екземпляр, докато библиотекарят ги въвежда отделно. Всеки `BookCopy` обаче задължително сочи към точно една съществуваща книга. Инвентарните номера и `ReaderNumber` се нормализират с `Trim()` и се сравняват с `StringComparison.OrdinalIgnoreCase`. При редакция текущият запис се изключва от проверката за дубликат, но идентификатор, използван от друг запис, се отказва. Добавяне на екземпляр е позволено само ако съответният `BookId` съществува.

## SQLite схема и ограничения

При стартиране се създават таблиците с `CREATE TABLE IF NOT EXISTS` в `%LOCALAPPDATA%\SchoolLibrary\school_library.db`. Не са нужни ръчни миграции за текущата схема. Всяка SQLite връзка изпълнява `PRAGMA foreign_keys = ON`.

| Таблица | Основни колони и ограничения |
|---|---|
| `Books` | `Id` (PK), `Title`, `Author`, `Genre`, `PublicationYear` (`CHECK 1000..9999`) |
| `BookCopies` | `Id` (PK), `BookId` (FK → `Books.Id`, `ON DELETE RESTRICT`), `InventoryNumber` (`UNIQUE COLLATE NOCASE`), `InventoryNumberKey` (`UNIQUE`, `Trim()` + invariant uppercase), `Status`, `Notes` |
| `Readers` | `Id` (PK), `ReaderNumber` (`UNIQUE COLLATE NOCASE`), `ReaderNumberKey` (`UNIQUE`, `Trim()` + invariant uppercase), `FullName`, `Type`, `ClassName`, `ClassNumber`, `Contact`, `Status` |
| `Loans` | `Id` (PK), `ReaderId` (FK → `Readers.Id`), `BookCopyId` (FK → `BookCopies.Id`), `LoanDate`, `DueDate`, `ReturnDate`, `Status`; `CHECK` съгласува статуса с датата на връщане |

Допълнителен частичен уникален индекс допуска най-много един активен заем за даден `BookCopy`. Заемането и връщането ползват една SQLite транзакция, която включва проверките за право на заемане, записа на `Loan` и промяната на статуса на екземпляра. При връщане същата транзакция попълва `ReturnDate`, приключва заема и освобождава екземпляра.

Бизнес правила от BR-01..BR-07: максимално 3 активни заема, краен срок след 14 календарни дни, отказ при неактивен читател, просрочено активно заемане, липса на наличен екземпляр или втори екземпляр от същото заглавие. Просрочено е активно заемане с `DueDate < днешната дата`.

```mermaid
erDiagram
    Books ||--o{ BookCopies : contains
    Readers ||--o{ Loans : borrows
    BookCopies ||--o{ Loans : history
    Books {
        TEXT Id PK
        TEXT Title
        TEXT Author
        TEXT Genre
        INTEGER PublicationYear
    }
    BookCopies {
        TEXT Id PK
        TEXT BookId FK
        TEXT InventoryNumber UK
        INTEGER Status
        TEXT Notes
    }
    Readers {
        TEXT Id PK
        TEXT ReaderNumber UK
        TEXT FullName
        INTEGER Type
        TEXT ClassName
        INTEGER ClassNumber
        TEXT Contact
        INTEGER Status
    }
    Loans {
        TEXT Id PK
        TEXT ReaderId FK
        TEXT BookCopyId FK
        TEXT LoanDate
        TEXT DueDate
        TEXT ReturnDate
        INTEGER Status
    }
```

## UML клас диаграма

```mermaid
classDiagram
    class Book {
        +Guid Id
        +string Title
        +string Author
        +string Genre
        +int PublicationYear
    }

    class BookCopy {
        +Guid Id
        +Guid BookId
        +string InventoryNumber
        +BookCopyStatus Status
        +string? Notes
    }

    class Reader {
        +Guid Id
        +string ReaderNumber
        +string FullName
        +ReaderType Type
        +string? ClassName
        +int? ClassNumber
        +string? Contact
        +ReaderStatus Status
    }

    class Loan {
        +Guid Id
        +Guid ReaderId
        +Guid BookCopyId
        +DateOnly LoanDate
        +DateOnly DueDate
        +DateOnly? ReturnDate
        +LoanStatus Status
    }

    class LibraryService {
        +GetAllBooks() IReadOnlyList~Book~
        +GetBookById(Guid id) Book?
        +AddBook(Book book) OperationResult~Book~
        +UpdateBook(Book book) OperationResult~Book~
        +GetAllCopies() IReadOnlyList~BookCopy~
        +GetCopiesByBookId(Guid bookId) IReadOnlyList~BookCopy~
        +GetBookCopyById(Guid id) BookCopy?
        +AddBookCopy(BookCopy copy) OperationResult~BookCopy~
        +UpdateBookCopy(BookCopy copy) OperationResult~BookCopy~
        +GetAllReaders() IReadOnlyList~Reader~
        +GetReaderById(Guid id) Reader
        +AddReader(Reader reader) OperationResult~Reader~
        +UpdateReader(Reader reader) OperationResult~Reader~
        +BorrowCopy(Guid readerId, Guid bookCopyId) OperationResult~Loan~
        +ReturnLoan(Guid loanId) OperationResult~Loan~
        +GetOverdueLoans(DateOnly asOfDate) IReadOnlyList~Loan~
    }

    class ILibraryRepository {
        <<interface>>
        +GetAllBooks() IReadOnlyList~Book~
        +GetBookById(Guid id) Book
        +AddBook(Book book) bool
        +UpdateBook(Book book) bool
        +GetAllCopies() IReadOnlyList~BookCopy~
        +GetCopiesByBookId(Guid bookId) IReadOnlyList~BookCopy~
        +AddBookCopy(BookCopy copy) bool
        +UpdateBookCopy(BookCopy copy) bool
        +GetAllReaders() IReadOnlyList~Reader~
        +GetReaderById(Guid id) Reader
        +AddReader(Reader reader) bool
        +UpdateReader(Reader reader) bool
        +GetAllLoans() IReadOnlyList~Loan~
        +GetActiveLoans() IReadOnlyList~Loan~
        +ExecuteInTransaction(operation) TResult
    }

    class ILibraryRepositoryTransaction {
        <<interface>>
        +GetLoanById(Guid id) Loan
        +AddLoan(Loan loan) bool
        +UpdateLoan(Loan loan) bool
        +UpdateBookCopy(BookCopy copy) bool
        +Commit()
    }

    class SqliteLibraryRepository
    class SqliteLibraryRepositorySession
    class DatabaseSeeder
    class App
    class MainWindow
    class MainViewModel
    class BooksViewModel
    class ReadersViewModel
    class LoansViewModel
    class OperationResult

    class BookCopyStatus {
        <<enumeration>>
        Available
        OnLoan
        Damaged
        Lost
    }

    class ReaderType {
        <<enumeration>>
        Student
        Teacher
    }

    class ReaderStatus {
        <<enumeration>>
        Active
        Inactive
    }

    class LoanStatus {
        <<enumeration>>
        Active
        Returned
    }

    Book "1" --> "0..*" BookCopy : има екземпляри
    Reader "1" --> "0..*" Loan : история
    BookCopy "1" --> "0..*" Loan : история
    BookCopy ..> BookCopyStatus
    Reader ..> ReaderType
    Reader ..> ReaderStatus
    Loan ..> LoanStatus
    LibraryService ..> Book
    LibraryService ..> BookCopy
    LibraryService ..> Reader
    LibraryService ..> Loan
    LibraryService ..> OperationResult
    LibraryService --> ILibraryRepository : използва
    ILibraryRepositoryTransaction ..> Loan
    SqliteLibraryRepository ..|> ILibraryRepository : реализира
    SqliteLibraryRepository --> ILibraryRepositoryTransaction : изпълнява транзакция чрез
    SqliteLibraryRepositorySession ..|> ILibraryRepositoryTransaction : реализира
    App --> DatabaseSeeder : стартира при празна база
    DatabaseSeeder --> ILibraryRepository : транзакционно зареждане
    MainWindow --> MainViewModel : DataContext
    MainViewModel --> BooksViewModel
    MainViewModel --> ReadersViewModel
    MainViewModel --> LoansViewModel
    BooksViewModel --> LibraryService
    ReadersViewModel --> LibraryService
    LoansViewModel --> LibraryService
```

## Спринтове

Sprint 5 реализира CRUD за книги, екземпляри и читатели. Sprint 6 добавя SQLite persistence, примерни данни и завършен заем/връщане процес. Удължаване, вход на библиотекар, експорт и отделен екран за просрочия остават за следващи итерации.
