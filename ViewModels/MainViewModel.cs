using System.Windows.Input;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private readonly IRecipeService _recipeService;
    private readonly IMealPlannerService _mealPlannerService;
    private readonly IShoppingListService _shoppingListService;

    private string _searchQuery = string.Empty;
    private string _selectedNavTag = "Home";
    private int _recipeCount;
    private int _favoritesCount;
    private int _todayMealsCount;
    private int _shoppingItemsCount;
    private string _statusMessage = "Ready";

    public MainViewModel(
        INavigationService navigationService,
        IRecipeService recipeService,
        IMealPlannerService mealPlannerService,
        IShoppingListService shoppingListService)
    {
        _navigationService = navigationService;
        _recipeService = recipeService;
        _mealPlannerService = mealPlannerService;
        _shoppingListService = shoppingListService;

        _navigationService.CurrentViewModelChanged += OnCurrentViewModelChanged;

        NavigateCommand = new RelayCommand(OnNavigate);
        SearchCommand = new RelayCommand(OnSearch);
        NavigateBackCommand = new RelayCommand(_ => _navigationService.NavigateBack(), _ => _navigationService.CanNavigateBack);
        RefreshStatsCommand = new AsyncRelayCommand(RefreshStatsAsync);
    }

    public ViewModelBase? CurrentViewModel => _navigationService.CurrentViewModel;

    public string SearchQuery
    {
        get => _searchQuery;
        set => SetProperty(ref _searchQuery, value);
    }

    public string SelectedNavTag
    {
        get => _selectedNavTag;
        set => SetProperty(ref _selectedNavTag, value);
    }

    public int RecipeCount
    {
        get => _recipeCount;
        set => SetProperty(ref _recipeCount, value);
    }

    public int FavoritesCount
    {
        get => _favoritesCount;
        set => SetProperty(ref _favoritesCount, value);
    }

    public int TodayMealsCount
    {
        get => _todayMealsCount;
        set => SetProperty(ref _todayMealsCount, value);
    }

    public int ShoppingItemsCount
    {
        get => _shoppingItemsCount;
        set => SetProperty(ref _shoppingItemsCount, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand NavigateBackCommand { get; }
    public ICommand RefreshStatsCommand { get; }

    public override async Task InitializeAsync()
    {
        _navigationService.NavigateTo<HomeViewModel>();
        await RefreshStatsAsync();
    }

    public async Task RefreshStatsAsync()
    {
        try
        {
            var recipes = await _recipeService.GetRecipesAsync();
            RecipeCount = recipes.Count;
            FavoritesCount = recipes.Count(r => r.IsFavorite);

            var todayMeals = await _mealPlannerService.GetTodayMealPlansAsync();
            TodayMealsCount = todayMeals.Count;

            var list = await _shoppingListService.GetOrCreateDefaultListAsync();
            var items = await _shoppingListService.GetItemsAsync(list.ShoppingListId);
            ShoppingItemsCount = items.Count(i => !i.IsPurchased);
        }
        catch
        {
            // Database might be initializing
        }
    }

    private void OnNavigate(object? parameter)
    {
        var tag = parameter as string;
        if (string.IsNullOrEmpty(tag)) return;

        SelectedNavTag = tag;

        switch (tag)
        {
            case "Home":
                _navigationService.NavigateTo<HomeViewModel>();
                break;
            case "Recipes":
                _navigationService.NavigateTo<RecipeLibraryViewModel>();
                break;
            case "AddRecipe":
                _navigationService.NavigateTo<AddEditRecipeViewModel>();
                break;
            case "MealPlanner":
                _navigationService.NavigateTo<MealPlannerViewModel>();
                break;
            case "ShoppingList":
                _navigationService.NavigateTo<ShoppingListViewModel>();
                break;
            case "Favorites":
                _navigationService.NavigateTo<FavoritesViewModel>();
                break;
        }

        _ = RefreshStatsAsync();
    }

    private void OnSearch(object? parameter)
    {
        var query = SearchQuery?.Trim() ?? string.Empty;
        SelectedNavTag = "Recipes";
        _navigationService.NavigateTo<RecipeLibraryViewModel>(query);
    }

    private void OnCurrentViewModelChanged(ViewModelBase currentVm)
    {
        OnPropertyChanged(nameof(CurrentViewModel));

        // Sync sidebar tag
        SelectedNavTag = currentVm switch
        {
            HomeViewModel => "Home",
            RecipeLibraryViewModel => "Recipes",
            AddEditRecipeViewModel => "AddRecipe",
            MealPlannerViewModel => "MealPlanner",
            ShoppingListViewModel => "ShoppingList",
            FavoritesViewModel => "Favorites",
            _ => SelectedNavTag
        };

        _ = currentVm.InitializeAsync();
    }
}
