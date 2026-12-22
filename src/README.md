# C# скелет на приложението

## Структура

```text
src/
  Application/
    LibraryService.cs
  Domain/
    Enums/
      BookCopyStatus.cs
      ReaderType.cs
    Models/
      Book.cs
      BookCopy.cs
      Loan.cs
      Reader.cs
  Storage/
    ILibraryRepository.cs
    InMemoryLibraryRepository.cs
  UI/
    LibraryConsoleUi.cs
  Program.cs
  SchoolLibrary.csproj
```

`Domain` съдържа моделите, `Application` оркестрира операциите, `Storage` дефинира достъпа до данни, а `UI` предоставя временна конзолна входна точка. Сигнатурите са скелетни и бизнес операциите са оставени за следващите спринтове. Архитектурните решения и Mermaid диаграмите са в `docs/05_architecture_and_data.md`.

## Стартиране и проверка

Необходими са .NET 9 SDK или съвместима по-нова версия. От корена на хранилището:

```powershell
dotnet build src/SchoolLibrary.csproj
dotnet run --project src/SchoolLibrary.csproj
```

## Git екипни правила

Използвайте отделен клон на задача (`feature/<ID>-short-description`, `fix/<ID>-short-description` или `docs/<ID>-short-description`) и Conventional Commits: `<type>(<scope>): <кратко описание>`. Не добавяйте `bin/`, `obj/`, тестови резултати, локални конфигурации или база данни. Подробните правила са в основния `README.md`.
