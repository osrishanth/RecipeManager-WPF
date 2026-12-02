using System.Collections.ObjectModel;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class FavoritesViewModel : ViewModelBase
{
    private readonly IRecipeService _recipeService;
    private readonly INavigationService _navigationService;

    private string _searchFilter = string.Empty;
    private int _favoritesCount;

    public FavoritesViewModel(
        IRecipeService recipeService,
        INavigationService navigationService)
    {
        _recipeService = recipeService;
        _navigationService = navigationService;

        Favorites = new ObservableCollection<Recipe>();

        OpenRecipeCommand = new RelayCommand(OnOpenRecipe);
        RemoveFavoriteCommand = new AsyncRelayCommand(OnRemoveFavoriteAsync);
        BrowseRecipesCommand = new RelayCommand(_ => _navigationService.NavigateTo<RecipeLibraryViewModel>());
    }

    public ObservableCollection<Recipe> Favorites { get; }

    public string SearchFilter
    {
        get => _searchFilter;
        set
        {
            if (SetProperty(ref _searchFilter, value))
            {
                _ = FilterFavoritesAsync();
            }
        }
    }

    public int FavoritesCount
    {
        get => _favoritesCount;
        set => SetProperty(ref _favoritesCount, value);
    }

    public bool HasNoFavorites => Favorites.Count == 0 && !IsBusy;

    public ICommand OpenRecipeCommand { get; }
    public ICommand RemoveFavoriteCommand { get; }
    public ICommand BrowseRecipesCommand { get; }

    public override async Task InitializeAsync()
    {
        await LoadFavoritesAsync();
    }

    public async Task LoadFavoritesAsync()
    {
        IsBusy = true;
        try
        {
            var favs = await _recipeService.GetFavoriteRecipesAsync();
            Favorites.Clear();
            foreach (var r in favs)
            {
                Favorites.Add(r);
            }
            FavoritesCount = Favorites.Count;
            OnPropertyChanged(nameof(HasNoFavorites));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task FilterFavoritesAsync()
    {
        var favs = await _recipeService.GetFavoriteRecipesAsync();
        var q = SearchFilter?.Trim().ToLowerInvariant() ?? string.Empty;

        Favorites.Clear();
        foreach (var r in favs)
        {
            if (string.IsNullOrEmpty(q) ||
                r.RecipeName.ToLowerInvariant().Contains(q) ||
                r.Cuisine.ToLowerInvariant().Contains(q) ||
                r.Category.ToLowerInvariant().Contains(q))
            {
                Favorites.Add(r);
            }
        }
        FavoritesCount = Favorites.Count;
        OnPropertyChanged(nameof(HasNoFavorites));
    }

    private void OnOpenRecipe(object? parameter)
    {
        if (parameter is Recipe recipe)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(recipe.RecipeId);
        }
    }

    private async Task OnRemoveFavoriteAsync(object? parameter)
    {
        if (parameter is Recipe recipe)
        {
            await _recipeService.ToggleFavoriteAsync(recipe.RecipeId);
            Favorites.Remove(recipe);
            FavoritesCount = Favorites.Count;
            OnPropertyChanged(nameof(HasNoFavorites));
        }
    }
}
