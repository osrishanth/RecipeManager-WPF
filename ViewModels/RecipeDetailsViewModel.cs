using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class RecipeDetailsViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IRecipeService _recipeService;
    private readonly IMealPlannerService _mealPlannerService;
    private readonly IShoppingListService _shoppingListService;
    private readonly IYouTubeService _youTubeService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    private int _recipeId;
    private Recipe? _recipe;
    private int _currentServings = 4;
    private int _originalServings = 4;
    private string _notificationMessage = string.Empty;
    private bool _showNotification;

    public RecipeDetailsViewModel(
        IRecipeService recipeService,
        IMealPlannerService mealPlannerService,
        IShoppingListService shoppingListService,
        IYouTubeService youTubeService,
        INavigationService navigationService,
        IDialogService dialogService)
    {
        _recipeService = recipeService;
        _mealPlannerService = mealPlannerService;
        _shoppingListService = shoppingListService;
        _youTubeService = youTubeService;
        _navigationService = navigationService;
        _dialogService = dialogService;

        IncreaseServingsCommand = new RelayCommand(OnIncreaseServings);
        DecreaseServingsCommand = new RelayCommand(OnDecreaseServings);
        ResetServingsCommand = new RelayCommand(OnResetServings);
        ToggleFavoriteCommand = new AsyncRelayCommand(OnToggleFavoriteAsync);
        WatchVideoCommand = new RelayCommand(OnWatchVideo);
        WatchInAppCommand = new RelayCommand(OnWatchVideo);
        OpenInBrowserCommand = new RelayCommand(OnOpenInBrowser);
        EditRecipeCommand = new RelayCommand(OnEditRecipe);
        DeleteRecipeCommand = new AsyncRelayCommand(OnDeleteRecipeAsync);
        AddToMealPlanCommand = new AsyncRelayCommand(OnAddToMealPlanAsync);
        AddToShoppingListCommand = new AsyncRelayCommand(OnAddToShoppingListAsync);
        BackCommand = new RelayCommand(_ => _navigationService.NavigateBack());
    }

    public Recipe? Recipe
    {
        get => _recipe;
        set
        {
            if (SetProperty(ref _recipe, value))
            {
                OnPropertyChanged(nameof(EmbedVideoUrl));
            }
        }
    }

    public string EmbedVideoUrl => Recipe != null ? _youTubeService.GetEmbedUrl(Recipe.YouTubeUrl) : string.Empty;

    public int CurrentServings
    {
        get => _currentServings;
        set
        {
            if (value < 1) value = 1;
            if (value > 50) value = 50;
            if (SetProperty(ref _currentServings, value))
            {
                RecalculateIngredients();
            }
        }
    }

    public string NotificationMessage
    {
        get => _notificationMessage;
        set => SetProperty(ref _notificationMessage, value);
    }

    public bool ShowNotification
    {
        get => _showNotification;
        set => SetProperty(ref _showNotification, value);
    }

    public ICommand IncreaseServingsCommand { get; }
    public ICommand DecreaseServingsCommand { get; }
    public ICommand ResetServingsCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand WatchVideoCommand { get; }
    public ICommand WatchInAppCommand { get; }
    public ICommand OpenInBrowserCommand { get; }
    public ICommand EditRecipeCommand { get; }
    public ICommand DeleteRecipeCommand { get; }
    public ICommand AddToMealPlanCommand { get; }
    public ICommand AddToShoppingListCommand { get; }
    public ICommand BackCommand { get; }

    public void ReceiveParameter(object parameter)
    {
        if (parameter is int id)
        {
            _recipeId = id;
        }
    }

    public override async Task InitializeAsync()
    {
        if (_recipeId <= 0) return;

        IsBusy = true;
        try
        {
            Recipe = await _recipeService.GetRecipeByIdAsync(_recipeId);
            if (Recipe != null)
            {
                // Fix any legacy search URL or missing URL to a real YouTube video watch URL
                if (string.IsNullOrWhiteSpace(Recipe.YouTubeUrl) || Recipe.YouTubeUrl.Contains("results?search_query"))
                {
                    try
                    {
                        Recipe.YouTubeUrl = await _youTubeService.ResolveOrFindVideoUrlAsync(Recipe.RecipeName);
                        await _recipeService.SaveRecipeAsync(Recipe);
                    }
                    catch
                    {
                        Recipe.YouTubeUrl = "https://www.youtube.com/watch?v=w2z5bL8l2t4";
                    }
                }

                _originalServings = Recipe.Servings > 0 ? Recipe.Servings : 4;
                _currentServings = _originalServings;
                OnPropertyChanged(nameof(CurrentServings));
                OnPropertyChanged(nameof(EmbedVideoUrl));
                RecalculateIngredients();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnIncreaseServings(object? _)
    {
        CurrentServings++;
    }

    private void OnDecreaseServings(object? _)
    {
        if (CurrentServings > 1) CurrentServings--;
    }

    private void OnResetServings(object? _)
    {
        CurrentServings = _originalServings;
    }

    private void RecalculateIngredients()
    {
        if (Recipe == null) return;
        foreach (var ing in Recipe.Ingredients)
        {
            ing.RecalculateForServings(_originalServings, CurrentServings);
        }
    }

    private async Task OnToggleFavoriteAsync(object? _)
    {
        if (Recipe == null) return;
        await _recipeService.ToggleFavoriteAsync(Recipe.RecipeId);
        Recipe.IsFavorite = !Recipe.IsFavorite;
    }

    private void OnWatchVideo(object? _)
    {
        if (Recipe == null) return;

        if (string.IsNullOrWhiteSpace(Recipe.YouTubeUrl))
        {
            Recipe.YouTubeUrl = "https://www.youtube.com/watch?v=w2z5bL8l2t4";
        }

        var embedUrl = _youTubeService.GetEmbedUrl(Recipe.YouTubeUrl);
        var watchUrl = Recipe.YouTubeUrl;

        _dialogService.ShowVideoPlayer(Recipe.RecipeName, watchUrl, embedUrl);
    }

    private void OnOpenInBrowser(object? _)
    {
        if (Recipe == null || string.IsNullOrWhiteSpace(Recipe.YouTubeUrl)) return;
        _youTubeService.OpenVideoInBrowser(Recipe.YouTubeUrl);
    }

    private void OnEditRecipe(object? _)
    {
        if (Recipe == null) return;
        _navigationService.NavigateTo<AddEditRecipeViewModel>(Recipe.RecipeId);
    }

    private async Task OnDeleteRecipeAsync(object? _)
    {
        if (Recipe == null) return;

        var confirmed = _dialogService.ShowConfirmation(
            "Delete Recipe",
            $"Are you sure you want to delete '{Recipe.RecipeName}'? This action cannot be undone.");

        if (confirmed)
        {
            await _recipeService.DeleteRecipeAsync(Recipe.RecipeId);
            _dialogService.ShowMessage("Recipe Deleted", $"'{Recipe.RecipeName}' has been deleted successfully.");
            _navigationService.NavigateTo<RecipeLibraryViewModel>();
        }
    }

    private async Task OnAddToMealPlanAsync(object? _)
    {
        if (Recipe == null) return;

        var result = _dialogService.ShowAddToMealPlanDialog(Recipe.RecipeId, Recipe.RecipeName);
        if (result.HasValue)
        {
            var plan = new MealPlan
            {
                RecipeId = Recipe.RecipeId,
                PlannedDate = result.Value.Date,
                MealType = result.Value.MealType,
                PlannedServings = result.Value.Servings
            };

            var added = await _mealPlannerService.AddMealPlanAsync(plan);
            if (added)
            {
                ShowToast($"Added to Meal Planner for {result.Value.Date:ddd, MMM d} ({plan.MealTypeName})!");
            }
        }
    }

    private async Task OnAddToShoppingListAsync(object? _)
    {
        if (Recipe == null) return;

        IsBusy = true;
        try
        {
            var list = await _shoppingListService.GetOrCreateDefaultListAsync();
            int count = await _shoppingListService.GenerateFromRecipeAsync(list.ShoppingListId, Recipe.RecipeId, CurrentServings);
            ShowToast($"Added {count} ingredients to your Shopping List (scaled for {CurrentServings} servings)!");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowToast(string message)
    {
        NotificationMessage = message;
        ShowNotification = true;

        Task.Delay(3500).ContinueWith(_ =>
        {
            ShowNotification = false;
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }
}
