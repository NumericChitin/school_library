using System.Windows;
using SchoolLibrary.UI.ViewModels;

namespace SchoolLibrary.UI;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
