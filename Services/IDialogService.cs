using Microsoft.Win32;
using RecipeManager.Models;
using System.Windows;

namespace RecipeManager.Services;

public interface IDialogService
{
    void ShowMessage(string title, string message);
    bool ShowConfirmation(string title, string message);
    string? OpenImageFileDialog();
    string? SaveTextFileDialog(string defaultFileName);
    (DateTime Date, MealType MealType, int Servings)? ShowAddToMealPlanDialog(int recipeId, string recipeName);
    void ShowVideoPlayer(string title, string videoUrl, string embedUrl);
}

public class DialogService : IDialogService
{
    public void ShowVideoPlayer(string title, string videoUrl, string embedUrl)
    {
        var dialog = new RecipeManager.Views.Dialogs.VideoPlayerDialog(title, videoUrl, embedUrl);
        if (Application.Current?.MainWindow != null)
        {
            dialog.Owner = Application.Current.MainWindow;
        }
        dialog.ShowDialog();
    }
    public void ShowMessage(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public bool ShowConfirmation(string title, string message)
    {
        var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public string? OpenImageFileDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Recipe Image",
            Filter = "Image Files (*.jpg;*.jpeg;*.png;*.webp;*.bmp)|*.jpg;*.jpeg;*.png;*.webp;*.bmp|All Files (*.*)|*.*"
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveTextFileDialog(string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Shopping List",
            Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*",
            FileName = defaultFileName
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public (DateTime Date, MealType MealType, int Servings)? ShowAddToMealPlanDialog(int recipeId, string recipeName)
    {
        var dialog = new RecipeManager.Views.Dialogs.AddToMealPlanDialog(recipeName);
        if (Application.Current?.MainWindow != null)
        {
            dialog.Owner = Application.Current.MainWindow;
        }

        if (dialog.ShowDialog() == true)
        {
            return (dialog.SelectedDate, dialog.SelectedMealType, dialog.SelectedServings);
        }

        return null;
    }
}
