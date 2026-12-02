using System.Collections.ObjectModel;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class RecipeLibraryViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IRecipeService _recipeService;
    private readonly INavigationService _navigationService;

    private string _searchQuery = string.Empty;
    private string _selectedCategory = "All";
    private string _selectedCuisine = "All Cuisines";
    private string _selectedDifficulty = "All Difficulties";
    private string _selectedDietary = "All";
    private int _maxCookingTime = 120;
    private string _selectedSortBy = "Name (A-Z)";
    private int _resultsCount;
    private string _generatedNotice = string.Empty;
    private bool _showGeneratedNotice;

    public RecipeLibraryViewModel(
        IRecipeService recipeService,
        INavigationService navigationService)
    {
        _recipeService = recipeService;
        _navigationService = navigationService;

        Recipes = new ObservableCollection<Recipe>();
        Categories = new ObservableCollection<string> { "All", "Breakfast", "Lunch", "Dinner", "Snacks", "Desserts", "Vegetarian", "Non-Vegetarian" };
        Cuisines = new ObservableCollection<string> { "All Cuisines", "Indian", "Italian", "Asian", "American", "Continental", "Bakery" };
        Difficulties = new ObservableCollection<string> { "All Difficulties", "Easy", "Medium", "Hard" };
        DietaryOptions = new ObservableCollection<string> { "All", "Vegetarian", "Vegan", "Gluten-Free", "Non-Vegetarian" };
        SortOptions = new ObservableCollection<string> { "Name (A-Z)", "Name (Z-A)", "Time (Quickest)", "Time (Longest)", "Servings", "Recently Added" };

        ApplyFiltersCommand = new AsyncRelayCommand(ApplyFiltersAsync);
        ResetFiltersCommand = new AsyncRelayCommand(ResetFiltersAsync);
        OpenRecipeCommand = new RelayCommand(OnOpenRecipe);
        AddNewRecipeCommand = new RelayCommand(_ => _navigationService.NavigateTo<AddEditRecipeViewModel>());
        ToggleFavoriteCommand = new AsyncRelayCommand(OnToggleFavoriteAsync);
        GenerateWithAiCommand = new AsyncRelayCommand(OnGenerateWithAiAsync);
    }

    public ObservableCollection<Recipe> Recipes { get; }
    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> Cuisines { get; }
    public ObservableCollection<string> Difficulties { get; }
    public ObservableCollection<string> DietaryOptions { get; }
    public ObservableCollection<string> SortOptions { get; }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public string SelectedCuisine
    {
        get => _selectedCuisine;
        set
        {
            if (SetProperty(ref _selectedCuisine, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public string SelectedDifficulty
    {
        get => _selectedDifficulty;
        set
        {
            if (SetProperty(ref _selectedDifficulty, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public string SelectedDietary
    {
        get => _selectedDietary;
        set
        {
            if (SetProperty(ref _selectedDietary, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public int MaxCookingTime
    {
        get => _maxCookingTime;
        set
        {
            if (SetProperty(ref _maxCookingTime, value))
            {
                OnPropertyChanged(nameof(MaxCookingTimeLabel));
                _ = ApplyFiltersAsync();
            }
        }
    }

    public string MaxCookingTimeLabel => MaxCookingTime >= 120 ? "Any time" : $"Under {MaxCookingTime} mins";

    public string SelectedSortBy
    {
        get => _selectedSortBy;
        set
        {
            if (SetProperty(ref _selectedSortBy, value))
            {
                _ = ApplyFiltersAsync();
            }
        }
    }

    public int ResultsCount
    {
        get => _resultsCount;
        set => SetProperty(ref _resultsCount, value);
    }

    public string GeneratedNotice
    {
        get => _generatedNotice;
        set => SetProperty(ref _generatedNotice, value);
    }

    public bool ShowGeneratedNotice
    {
        get => _showGeneratedNotice;
        set => SetProperty(ref _showGeneratedNotice, value);
    }

    public bool HasNoResults => Recipes.Count == 0 && !IsBusy;

    public ICommand ApplyFiltersCommand { get; }
    public ICommand ResetFiltersCommand { get; }
    public ICommand OpenRecipeCommand { get; }
    public ICommand AddNewRecipeCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand GenerateWithAiCommand { get; }

    public void ReceiveParameter(object parameter)
    {
        if (parameter is string query)
        {
            SearchQuery = query;
        }
        else if (parameter is RecipeFilterArgs args)
        {
            if (!string.IsNullOrEmpty(args.Category)) _selectedCategory = args.Category;
            if (!string.IsNullOrEmpty(args.Cuisine)) _selectedCuisine = args.Cuisine;
            OnPropertyChanged(nameof(SelectedCategory));
            OnPropertyChanged(nameof(SelectedCuisine));
            SearchQuery = args.SearchText ?? string.Empty;
        }
    }

    public override async Task InitializeAsync()
    {
        await LoadDynamicFilterDataAsync();
        await ApplyFiltersAsync();
    }

    private async Task LoadDynamicFilterDataAsync()
    {
        try
        {
            var dbCuisines = await _recipeService.GetAllCuisinesAsync();
            foreach (var c in dbCuisines)
            {
                if (!Cuisines.Contains(c)) Cuisines.Add(c);
            }
        }
        catch
        {
            // Ignore during startup
        }
    }

    public async Task ApplyFiltersAsync()
    {
        IsBusy = true;
        try
        {
            DifficultyLevel? diff = SelectedDifficulty switch
            {
                "Easy" => DifficultyLevel.Easy,
                "Medium" => DifficultyLevel.Medium,
                "Hard" => DifficultyLevel.Hard,
                _ => null
            };

            int? maxTime = MaxCookingTime >= 120 ? null : MaxCookingTime;

            var results = await _recipeService.GetRecipesAsync(
                searchQuery: SearchQuery,
                category: SelectedCategory,
                cuisine: SelectedCuisine,
                difficulty: diff,
                maxCookingTime: maxTime,
                dietaryPreference: SelectedDietary,
                sortBy: SelectedSortBy);

            Recipes.Clear();
            foreach (var r in results)
            {
                Recipes.Add(r);
            }

            // AUTO-GENERATE RECIPE IF SEARCHED FOOD IS NOT FOUND
            if (Recipes.Count == 0 && !string.IsNullOrWhiteSpace(SearchQuery) && SearchQuery.Trim().Length >= 2)
            {
                var queryTrimmed = SearchQuery.Trim();
                try
                {
                    var generated = await _recipeService.GenerateAndSaveRecipeAsync(queryTrimmed);
                    if (generated != null)
                    {
                        Recipes.Add(generated);
                        GeneratedNotice = $"✨ Recipe for '{generated.RecipeName}' was created by the AI Chef & saved to your database!";
                        ShowGeneratedNotice = true;
                    }
                }
                catch
                {
                    // Fall back cleanly
                }
            }

            ResultsCount = Recipes.Count;
            OnPropertyChanged(nameof(HasNoResults));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnGenerateWithAiAsync(object? parameter)
    {
        var targetDish = parameter as string;
        if (string.IsNullOrWhiteSpace(targetDish))
        {
            targetDish = SearchQuery?.Trim();
        }

        if (string.IsNullOrWhiteSpace(targetDish))
        {
            targetDish = "Chef's Surprise Special";
        }

        IsBusy = true;
        try
        {
            var recipe = await _recipeService.GenerateAndSaveRecipeAsync(targetDish);
            if (recipe != null)
            {
                if (!Recipes.Any(r => r.RecipeId == recipe.RecipeId))
                {
                    Recipes.Insert(0, recipe);
                }
                GeneratedNotice = $"✨ AI Chef crafted '{recipe.RecipeName}' with complete ingredients, steps, and YouTube guide!";
                ShowGeneratedNotice = true;
                ResultsCount = Recipes.Count;
                OnPropertyChanged(nameof(HasNoResults));
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ResetFiltersAsync()
    {
        _searchQuery = string.Empty;
        _selectedCategory = "All";
        _selectedCuisine = "All Cuisines";
        _selectedDifficulty = "All Difficulties";
        _selectedDietary = "All";
        _maxCookingTime = 120;
        _selectedSortBy = "Name (A-Z)";

        OnPropertyChanged(nameof(SearchQuery));
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(SelectedCuisine));
        OnPropertyChanged(nameof(SelectedDifficulty));
        OnPropertyChanged(nameof(SelectedDietary));
        OnPropertyChanged(nameof(MaxCookingTime));
        OnPropertyChanged(nameof(MaxCookingTimeLabel));
        OnPropertyChanged(nameof(SelectedSortBy));

        await ApplyFiltersAsync();
    }

    private void OnOpenRecipe(object? parameter)
    {
        if (parameter is Recipe recipe)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(recipe.RecipeId);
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
