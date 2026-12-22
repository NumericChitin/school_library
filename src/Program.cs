using SchoolLibrary.Application;
using SchoolLibrary.Storage;
using SchoolLibrary.UI;

var repository = new InMemoryLibraryRepository();
var libraryService = new LibraryService(repository);
var ui = new LibraryConsoleUi(libraryService);

await ui.RunAsync();
