using System.Windows;
using System.Windows.Controls;
using RecipeManager.ViewModels;

namespace RecipeManager.Views;

public partial class RecipeLibraryView : UserControl
{
    public RecipeLibraryView()
    {
        InitializeComponent();
    }

    private void OnDismissNoticeClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is RecipeLibraryViewModel vm)
        {
            vm.ShowGeneratedNotice = false;
        }
    }
}
