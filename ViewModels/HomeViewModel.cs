using System.Collections.ObjectModel;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class HomeViewModel : ViewModelBase
{
    private readonly IRecipeService _recipeService;
    private readonly IMealPlannerService _mealPlannerService;
    private readonly INavigationService _navigationService;

    private string _searchBoxText = string.Empty;
    private Recipe? _heroRecipe;

    public HomeViewModel(
        IRecipeService recipeService,
        IMealPlannerService mealPlannerService,
        INavigationService navigationService)
    {
        _recipeService = recipeService;
        _mealPlannerService = mealPlannerService;
        _navigationService = navigationService;

        FeaturedRecipes = new ObservableCollection<Recipe>();
        RecentRecipes = new ObservableCollection<Recipe>();
        TodayMeals = new ObservableCollection<MealPlan>();

        OpenRecipeCommand = new RelayCommand(OnOpenRecipe);
        SelectCategoryCommand = new RelayCommand(OnSelectCategory);
        QuickSearchCommand = new RelayCommand(OnQuickSearch);
        NavigateToCommand = new RelayCommand(OnNavigateTo);
        ToggleFavoriteCommand = new AsyncRelayCommand(OnToggleFavoriteAsync);
    }

    public ObservableCollection<Recipe> FeaturedRecipes { get; }
    public ObservableCollection<Recipe> RecentRecipes { get; }
    public ObservableCollection<MealPlan> TodayMeals { get; }

    public Recipe? HeroRecipe
    {
        get => _heroRecipe;
        set => SetProperty(ref _heroRecipe, value);
    }

    public string SearchBoxText
    {
        get => _searchBoxText;
        set => SetProperty(ref _searchBoxText, value);
    }

    public bool HasTodayMeals => TodayMeals.Count > 0;

    public ICommand OpenRecipeCommand { get; }
    public ICommand SelectCategoryCommand { get; }
    public ICommand QuickSearchCommand { get; }
    public ICommand NavigateToCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }

    public override async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            // Featured recipes
            var featured = await _recipeService.GetFeaturedRecipesAsync(4);
            FeaturedRecipes.Clear();
            foreach (var r in featured) FeaturedRecipes.Add(r);

            HeroRecipe = featured.FirstOrDefault();

            // Recent recipes
            var recent = await _recipeService.GetRecentRecipesAsync(6);
            RecentRecipes.Clear();
            foreach (var r in recent) RecentRecipes.Add(r);

            // Today's meals
            var today = await _mealPlannerService.GetTodayMealPlansAsync();
            TodayMeals.Clear();
            foreach (var m in today) TodayMeals.Add(m);

            OnPropertyChanged(nameof(HasTodayMeals));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnOpenRecipe(object? parameter)
    {
        if (parameter is Recipe recipe)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(recipe.RecipeId);
        }
        else if (parameter is int recipeId)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(recipeId);
        }
    }

    private void OnSelectCategory(object? parameter)
    {
        if (parameter is string category)
        {
            _navigationService.NavigateTo<RecipeLibraryViewModel>(new RecipeFilterArgs { Category = category });
        }
    }

    private void OnQuickSearch(object? parameter)
    {
        if (!string.IsNullOrWhiteSpace(SearchBoxText))
        {
            _navigationService.NavigateTo<RecipeLibraryViewModel>(new RecipeFilterArgs { SearchText = SearchBoxText.Trim() });
        }
    }

    private void OnNavigateTo(object? parameter)
    {
        var target = parameter as string;
        switch (target)
        {
            case "Browse":
                _navigationService.NavigateTo<RecipeLibraryViewModel>();
                break;
            case "Add":
                _navigationService.NavigateTo<AddEditRecipeViewModel>();
                break;
            case "Planner":
                _navigationService.NavigateTo<MealPlannerViewModel>();
                break;
            case "Shopping":
                _navigationService.NavigateTo<ShoppingListViewModel>();
                break;
            case "Favorites":
                _navigationService.NavigateTo<FavoritesViewModel>();
                break;
        }
    }

    private async Task OnToggleFavoriteAsync(object? parameter)
    {
        if (parameter is Recipe recipe)
        {
            await _recipeService.ToggleFavoriteAsync(recipe.RecipeId);
            recipe.IsFavorite = !recipe.IsFavorite;
        }
    }
}

public class RecipeFilterArgs
{
    public string? SearchText { get; set; }
    public string? Category { get; set; }
    public string? Cuisine { get; set; }
}
