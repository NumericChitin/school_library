using System.Windows;
using SchoolLibrary.Application;
using SchoolLibrary.Storage;
using SchoolLibrary.UI.ViewModels;

namespace SchoolLibrary.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(new LibraryService(new InMemoryLibraryRepository()));
    }
}
