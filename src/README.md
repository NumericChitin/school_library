# C# скелет на приложението

## Структура

```text
src/
  App.xaml
  App.xaml.cs
  Application/
    LibraryService.cs
    OperationResult.cs
  Domain/
    Enums/
      BookCopyStatus.cs
      ReaderType.cs
      ReaderStatus.cs
    Models/
      Book.cs
      BookCopy.cs
      Loan.cs
      Reader.cs
  Storage/
    ILibraryRepository.cs
    InMemoryLibraryRepository.cs
  UI/
    MainWindow.xaml
    MainWindow.xaml.cs
    ViewModels/
      BooksViewModel.cs
      ReadersViewModel.cs
      MainViewModel.cs
      BookCatalogItem.cs
      BookCopyRowViewModel.cs
      ReaderRowViewModel.cs
      EnumOption.cs
      ObservableObject.cs
      RelayCommand.cs
  SchoolLibrary.csproj
```

`Domain` съдържа моделите, `Application` валидира и оркестрира CRUD операциите, `Storage` реализира in-memory хранилището, а `UI` съдържа WPF изгледи и MVVM ViewModels. `Loan` остава непроменен; заеманията са извън текущия спринт. In-memory данните се губят при затваряне на приложението.

## Стартиране и проверка

Необходими са Windows 10/11 и .NET 9 SDK. От корена на хранилището:

```powershell
dotnet build SchoolLibrary.sln
dotnet test SchoolLibrary.sln
dotnet run --project src\SchoolLibrary.csproj
```

## Git екипни правила

Използвайте отделен клон на задача (`feature/<ID>-short-description`, `fix/<ID>-short-description` или `docs/<ID>-short-description`) и Conventional Commits: `<type>(<scope>): <кратко описание>`. Не добавяйте `bin/`, `obj/`, тестови резултати, локални конфигурации или база данни. Подробните правила са в основния `README.md`.
