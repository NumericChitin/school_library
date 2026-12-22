# School Library — C# / WPF

## Структура

```text
src/
  App.xaml(.cs)                 WPF старт и композиция на приложението
  Application/
    LibraryService.cs           CRUD, проверки и процеси по заемане/връщане
    OperationResult.cs          Резултат с потребителско съобщение
    DatabaseSeeder.cs           Идемпотентни демонстрационни данни
  Domain/
    Enums/                      Статуси за екземпляри, читатели и заеми
    Models/                     Book, BookCopy, Reader и Loan
  Storage/
    ILibraryRepository.cs       Repository и транзакционен договор
    SqliteLibraryRepository.cs  SQLite схема, заявки и транзакции
  UI/
    MainWindow.xaml             Български WPF табове
    ViewModels/                 MVVM логика за книги, читатели и заеми
  SchoolLibrary.csproj
```

Архитектурата разделя UI, Application, Domain и Storage. `LibraryService` прилага бизнес правилата, а `SqliteLibraryRepository` записва данните в SQLite. При заемане/връщане проверките, записът на `Loan` и смяната на статуса на екземпляра са в една транзакция.

## Стартиране и проверка

Необходими са Windows 10/11 и .NET 9 SDK. От корена на хранилището:

```powershell
dotnet build SchoolLibrary.sln
dotnet test SchoolLibrary.sln
dotnet run --project src\SchoolLibrary.csproj
```

Базата и таблиците се създават автоматично в `%LOCALAPPDATA%\SchoolLibrary\school_library.db`. При празна база се зареждат 6 примерни книги, 12 екземпляра, 5 читатели и 3 исторически заема (2 активни). Таблиците имат първични/външни ключове, уникални читателски и инвентарни номера; външните ключове се включват за всяка връзка.

Срокът за заемане е 14 календарни дни. Читателят може да има до 3 активни заема и се блокира при просрочие; не може да заеме втори екземпляр от същото заглавие. В таба „Заемания“ тествайте нормално заемане и връщане, както и отказ при повреден екземпляр, неактивен читател или просрочено заемане. След връщането статусът се обновява в таба „Книги“ без рестарт.

Тестовете създават отделен временен SQLite файл и не използват базата на приложението. Файловете `*.db`, `*.db-shm` и `*.db-wal` са локални и игнорирани от Git.

## Git екипни правила

Използвайте отделен клон за задача (`feature/<ID>-short-description`, `fix/<ID>-short-description` или `docs/<ID>-short-description`) и Conventional Commits: `<type>(<scope>): <кратко описание>`. Не добавяйте `bin/`, `obj/`, тестови резултати или локални бази данни.
