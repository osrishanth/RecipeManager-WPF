using System.Windows;
using System.Windows.Controls;
using RecipeManager.Models;

namespace RecipeManager.Views.Dialogs;

public partial class AddToMealPlanDialog : Window
{
    public DateTime SelectedDate { get; private set; } = DateTime.Today;
    public MealType SelectedMealType { get; private set; } = MealType.Dinner;
    public int SelectedServings { get; private set; } = 4;

    public AddToMealPlanDialog(string recipeName)
    {
        InitializeComponent();
        RecipeNameText.Text = recipeName;
        PlanDatePicker.SelectedDate = DateTime.Today;
    }

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        SelectedDate = PlanDatePicker.SelectedDate ?? DateTime.Today;

        if (MealTypeCombo.SelectedItem is ComboBoxItem item)
        {
            SelectedMealType = item.Content.ToString() switch
            {
                "Breakfast" => MealType.Breakfast,
                "Lunch" => MealType.Lunch,
                "Evening Snacks" => MealType.EveningSnacks,
                "Dinner" => MealType.Dinner,
                _ => MealType.Dinner
            };
        }

        if (int.TryParse(ServingsTextBox.Text, out int s) && s > 0)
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
