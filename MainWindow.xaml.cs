using System.Windows;
using RecipeManager.ViewModels;

namespace RecipeManager;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel mainViewModel)
    {
        InitializeComponent();
        DataContext = mainViewModel;
        Loaded += async (s, e) =>
        {
            await mainViewModel.InitializeAsync();
        };
    }
}
