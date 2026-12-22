# Архитектура и модел на данните

## Архитектурен преглед

Приложението използва MVVM за WPF представянето и разделя UI, Application, Domain и Storage. ViewModel-ите изпращат командите към `LibraryService`; услугата валидира входа и връща типизиран `OperationResult<T>`. `ILibraryRepository` предоставя достъп до данните, така че бизнес операциите да се тестват без WPF.

| Слой | Отговорност | Компоненти |
|---|---|---|
| UI / Presentation | Български WPF изгледи, навигация, таблици и форми. Code-behind единствено създава ViewModel-а. | `MainWindow`, `MainViewModel`, `BooksViewModel`, `ReadersViewModel` |
| Application | Валидира и координира операциите по книги, екземпляри и читатели; връща разбираеми резултати. Функциите за заемане остават извън текущия спринт. | `LibraryService`, `OperationResult<T>` |
| Domain Models | Данни за заглавие, физически екземпляр, читател и бъдещи заемания; статусите са enum типове. | `Book`, `BookCopy`, `Reader`, `Loan` |
| Storage / Persistence | Репозиторен договор и in-memory реализация за тестовете и текущата сесия на приложението. Данните не се запазват след затваряне на приложението. | `ILibraryRepository`, `InMemoryLibraryRepository` |

```mermaid
flowchart LR
    User[Библиотекар] --> View[WPF изглед<br/>MainWindow]
    View --> VM[MVVM ViewModels<br/>BooksViewModel · ReadersViewModel]
    VM --> Service[Application<br/>LibraryService]
    Service --> Result[OperationResult]
    Service --> Models[Domain Models<br/>Book · BookCopy · Reader]
    Service --> Contract[ILibraryRepository]
    Contract -. реализира се от .-> Storage[InMemoryLibraryRepository]
    Storage --> Data[(Данни в паметта<br/>до затваряне на приложението)]
```

## Основни компоненти и отговорности

| Компонент / клас | Отговорност | Зависимости |
|---|---|---|
| `Book` | Представя каталожно заглавие с идентификатор, заглавие, автор, категория и година. ISBN не е включен, защото не присъства във FR-02 и прототипа. | Няма зависимости към други слоеве; може да бъде създадено преди първия физически екземпляр. |
| `BookCopy` | Представя отделен физически екземпляр, свързан с `BookId`, с уникален инвентарен номер, статус и бележки. | Принадлежи на едно `Book`. |
| `Reader` | Представя ученик или учител с вътрешен GUID, уникален номер на читателска карта, роля, клас, контакт и статус. | Няма зависимости към други слоеве. |
| `Loan` | Запазен домейн модел за бъдещо проследяване на заеманията. Не се реализира в Sprint 5. | Свързан е с един `Reader` и един `BookCopy`. |
| `LibraryService` | Добавя, преглежда и редактира книги, екземпляри и читатели; проверява задължителни полета, граници и уникалност. | `ILibraryRepository`, домейн моделите. |
| `OperationResult<T>` | Представя успех или потребителско съобщение за неуспех, без невалидните данни да стигат до UI като необработено изключение. | Application слой. |
| `ILibraryRepository` | Дефинира операции за книги, екземпляри, читатели и запазените договори за бъдещи операции по заемания. | Домейн моделите. |
| `InMemoryLibraryRepository` | Съхранява книги, екземпляри и читатели за времето на процеса. Използва се от WPF приложението и тестовете; постоянна персистентност е следваща задача. | Реализира `ILibraryRepository`. |
| `MainWindow` | WPF изглед с модулите „Книги“ и „Читатели“ и неактивен placeholder „Заемания“. | `MainViewModel`. |
| `BooksViewModel` | Управлява каталог, търсене, броя екземпляри и формите за книга/екземпляр; показва валидационните съобщения. | `LibraryService`. |
| `ReadersViewModel` | Управлява списъка и формата за читатели, включително търсене и резултатите от валидацията. | `LibraryService`. |

## Домейн обекти и връзки

| Обект | Основни данни | Връзки |
|---|---|---|
| `Book` | `Id`, `Title`, `Author`, `Genre`, `PublicationYear` | Едно заглавие може да има нула или повече физически `BookCopy`; всеки екземпляр принадлежи на едно заглавие. |
| `BookCopy` | `Id`, `BookId`, `InventoryNumber`, `Status`, `Notes` | Принадлежи на точно едно заглавие; може да има нула или повече бъдещи исторически `Loan` записи. |
| `Reader` | `Id`, `ReaderNumber`, `FullName`, `Type`, `ClassName`, `ClassNumber`, `Contact`, `Status` | Може да има нула или повече бъдещи `Loan` записи. |
| `Loan` | `Id`, `ReaderId`, `BookCopyId`, `LoanDate`, `DueDate`, `ReturnedOn` | Всеки запис се отнася до точно един читател и един екземпляр. |

Кратностите `0..*` позволяват заглавие, читател или екземпляр да съществуват преди първо заемане; книга може временно да няма екземпляр, докато библиотекарят ги въвежда отделно. Всеки `BookCopy` обаче задължително сочи към точно една съществуваща книга. Инвентарните номера и `ReaderNumber` се нормализират с `Trim()` и се сравняват с `StringComparison.OrdinalIgnoreCase`. При редакция текущият запис се изключва от проверката за дубликат, но идентификатор, използван от друг запис, се отказва. Добавяне на екземпляр е позволено само ако съответният `BookId` съществува.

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
        +DateOnly? ReturnedOn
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
    }

    class InMemoryLibraryRepository
    class MainWindow
    class MainViewModel
    class BooksViewModel
    class ReadersViewModel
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

    Book "1" --> "0..*" BookCopy : има екземпляри
    Reader "1" --> "0..*" Loan : история
    BookCopy "1" --> "0..*" Loan : история
    BookCopy ..> BookCopyStatus
    Reader ..> ReaderType
    Reader ..> ReaderStatus
    LibraryService ..> Book
    LibraryService ..> BookCopy
    LibraryService ..> Reader
    LibraryService ..> OperationResult
    LibraryService --> ILibraryRepository : използва
    InMemoryLibraryRepository ..|> ILibraryRepository : реализира
    MainWindow --> MainViewModel : DataContext
    MainViewModel --> BooksViewModel
    MainViewModel --> ReadersViewModel
    BooksViewModel --> LibraryService
    ReadersViewModel --> LibraryService
```

## Граница на Sprint 5

Имплементирани са CRUD операциите и WPF формите за книги, физически екземпляри и читатели. Създаването и редакцията на `Loan`, както и трайното съхранение между стартирания, остават извън текущия спринт.
