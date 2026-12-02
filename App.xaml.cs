using System.Windows;
using RecipeManager.Data;
using RecipeManager.Services;
using RecipeManager.ViewModels;

namespace RecipeManager;

public partial class App : Application
{
    private IDatabaseService? _databaseService;
    private IRecipeService? _recipeService;
    private IMealPlannerService? _mealPlannerService;
    private IShoppingListService? _shoppingListService;
    private IYouTubeService? _youTubeService;
    private IDialogService? _dialogService;
    private INavigationService? _navigationService;
    private MainViewModel? _mainViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 1. Initialize SQLite Database Schema & Seed Data
        DatabaseContext.InitializeDatabase();

        // 2. Instantiate Services
        _databaseService = new DatabaseService();
        var aiRecipeGenerator = new AiRecipeGeneratorService();
        _recipeService = new RecipeService(_databaseService, aiRecipeGenerator);
        _mealPlannerService = new MealPlannerService(_databaseService);
        _shoppingListService = new ShoppingListService(_databaseService);
        _youTubeService = new YouTubeService();
        _dialogService = new DialogService();

        // 3. Navigation Service with ViewModel factory
        _navigationService = new NavigationService(CreateViewModel);

        // 4. MainViewModel
        _mainViewModel = new MainViewModel(
            _navigationService,
            _recipeService,
            _mealPlannerService,
            _shoppingListService);

        // 5. Create and Show MainWindow
        var mainWindow = new MainWindow(_mainViewModel);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private ViewModelBase CreateViewModel(Type type)
    {
        if (type == typeof(HomeViewModel))
        {
            return new HomeViewModel(_recipeService!, _mealPlannerService!, _navigationService!);
        }

        if (type == typeof(RecipeLibraryViewModel))
        {
            return new RecipeLibraryViewModel(_recipeService!, _navigationService!);
        }

        if (type == typeof(RecipeDetailsViewModel))
        {
            return new RecipeDetailsViewModel(
                _recipeService!,
                _mealPlannerService!,
                _shoppingListService!,
                _youTubeService!,
                _navigationService!,
                _dialogService!);
        }

        if (type == typeof(AddEditRecipeViewModel))
        {
            return new AddEditRecipeViewModel(
                _recipeService!,
                _youTubeService!,
                _navigationService!,
                _dialogService!);
        }

        if (type == typeof(MealPlannerViewModel))
        {
            return new MealPlannerViewModel(
                _mealPlannerService!,
                _recipeService!,
                _shoppingListService!,
                _navigationService!,
                _dialogService!);
        }

        if (type == typeof(ShoppingListViewModel))
        {
            return new ShoppingListViewModel(
                _shoppingListService!,
                _mealPlannerService!,
                _dialogService!);
        }

        if (type == typeof(FavoritesViewModel))
        {
            return new FavoritesViewModel(_recipeService!, _navigationService!);
        }

        throw new InvalidOperationException($"Unknown ViewModel type: {type.FullName}");
    }
}
