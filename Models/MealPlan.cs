using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class MealPlan : INotifyPropertyChanged
{
    private int _mealPlanId;
    private int _recipeId;
    private DateTime _plannedDate = DateTime.Today;
    private MealType _mealType = MealType.Dinner;
    private int _plannedServings = 4;
    private Recipe? _recipe;

    public int MealPlanId
    {
        get => _mealPlanId;
        set => SetProperty(ref _mealPlanId, value);
    }

    public int RecipeId
    {
        get => _recipeId;
        set => SetProperty(ref _recipeId, value);
    }

    public DateTime PlannedDate
    {
        get => _plannedDate;
        set => SetProperty(ref _plannedDate, value);
    }

    public MealType MealType
    {
        get => _mealType;
        set
        {
            if (SetProperty(ref _mealType, value))
            {
                OnPropertyChanged(nameof(MealTypeName));
            }
        }
    }

    public int PlannedServings
    {
        get => _plannedServings;
        set => SetProperty(ref _plannedServings, value);
    }

    public Recipe? Recipe
    {
        get => _recipe;
        set
        {
            if (SetProperty(ref _recipe, value))
            {
                OnPropertyChanged(nameof(RecipeName));
                OnPropertyChanged(nameof(RecipeImage));
                OnPropertyChanged(nameof(EstimatedPrepTime));
                OnPropertyChanged(nameof(EstimatedCookTime));
                OnPropertyChanged(nameof(EstimatedTotalTime));
                OnPropertyChanged(nameof(FormattedEstimatedTime));
            }
        }
    }

    public string MealTypeName => MealType switch
    {
        MealType.Breakfast => "Breakfast",
        MealType.Lunch => "Lunch",
        MealType.EveningSnacks => "Evening Snacks",
        MealType.Dinner => "Dinner",
        _ => MealType.ToString()
    };

    public string RecipeName => Recipe?.RecipeName ?? "No recipe selected";
    public string RecipeImage => Recipe?.DisplayImageUrl ?? string.Empty;
    public int EstimatedPrepTime => Recipe?.PreparationTime ?? 0;
    public int EstimatedCookTime => Recipe?.CookingTime ?? 0;
    public int EstimatedTotalTime => Recipe?.TotalTime ?? 0;
    public string FormattedEstimatedTime => Recipe != null ? $"{Recipe.TotalTime} mins" : "--";

    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
