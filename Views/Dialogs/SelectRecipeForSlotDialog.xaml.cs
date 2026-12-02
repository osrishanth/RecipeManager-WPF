using System.Windows;
using System.Windows.Controls;
using RecipeManager.Models;

namespace RecipeManager.Views.Dialogs;

public partial class SelectRecipeForSlotDialog : Window
{
    private readonly List<Recipe> _allRecipes;
    public Recipe? SelectedRecipe { get; private set; }
    public int SelectedServings { get; private set; } = 4;

    public SelectRecipeForSlotDialog(List<Recipe> recipes, DateTime date, MealType mealType)
    {
        InitializeComponent();
        _allRecipes = recipes;
        SlotInfoText.Text = $"Plan {mealType} for {date:ddd, MMM d}";
        RecipeListBox.ItemsSource = _allRecipes;
        if (_allRecipes.Count > 0) RecipeListBox.SelectedIndex = 0;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var q = SearchBox.Text.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(q))
        {
            RecipeListBox.ItemsSource = _allRecipes;
        }
        else
        {
            RecipeListBox.ItemsSource = _allRecipes.Where(r =>
                r.RecipeName.ToLowerInvariant().Contains(q) ||
                r.Cuisine.ToLowerInvariant().Contains(q) ||
                r.Category.ToLowerInvariant().Contains(q)).ToList();
        }

        if (RecipeListBox.Items.Count > 0) RecipeListBox.SelectedIndex = 0;
    }

    private void OnSelectClick(object sender, RoutedEventArgs e)
    {
        SelectedRecipe = RecipeListBox.SelectedItem as Recipe;
        if (SelectedRecipe == null)
        {
            MessageBox.Show("Please select a recipe from the list.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (int.TryParse(ServingsBox.Text, out int s) && s > 0)
        {
            SelectedServings = s;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
