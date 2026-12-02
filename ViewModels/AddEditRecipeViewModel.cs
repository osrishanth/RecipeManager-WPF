using System.Collections.ObjectModel;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class AddEditRecipeViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IRecipeService _recipeService;
    private readonly IYouTubeService _youTubeService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    private int _recipeId;
    private bool _isEditMode;
    private string _formTitle = "Add New Recipe";

    private string _recipeName = string.Empty;
    private string _description = string.Empty;
    private string _imagePath = string.Empty;
    private string _cuisine = "Indian";
    private string _category = "Dinner";
    private int _prepTime = 20;
    private int _cookTime = 30;
    private int _servings = 4;
    private DifficultyLevel _difficulty = DifficultyLevel.Medium;
    private string _youTubeUrl = string.Empty;
    private string _cookingTips = string.Empty;
    private bool _isFavorite;

    // Dietary checkboxes
    private bool _isVegetarian = true;
    private bool _isVegan;
    private bool _isGlutenFree;
    private bool _isNonVegetarian;

    private string _validationErrorMessage = string.Empty;
    private bool _hasValidationError;

    public AddEditRecipeViewModel(
        IRecipeService recipeService,
        IYouTubeService youTubeService,
        INavigationService navigationService,
        IDialogService dialogService)
    {
        _recipeService = recipeService;
        _youTubeService = youTubeService;
        _navigationService = navigationService;
        _dialogService = dialogService;

        Ingredients = new ObservableCollection<RecipeIngredient>();
        CookingSteps = new ObservableCollection<CookingStep>();

        Categories = new ObservableCollection<string> { "Breakfast", "Lunch", "Dinner", "Snacks", "Desserts" };
        Cuisines = new ObservableCollection<string> { "Indian", "Italian", "Asian", "American", "Mexican", "Continental", "Bakery", "Mediterranean" };
        Difficulties = new ObservableCollection<DifficultyLevel> { DifficultyLevel.Easy, DifficultyLevel.Medium, DifficultyLevel.Hard };
        IngredientCategories = new ObservableCollection<IngredientCategory>
        {
            IngredientCategory.Vegetables,
            IngredientCategory.Fruits,
            IngredientCategory.Dairy,
            IngredientCategory.Meat,
            IngredientCategory.Grains,
            IngredientCategory.Spices,
            IngredientCategory.Other
        };

        AddIngredientRowCommand = new RelayCommand(OnAddIngredientRow);
        RemoveIngredientRowCommand = new RelayCommand(OnRemoveIngredientRow);
        AddCookingStepCommand = new RelayCommand(OnAddCookingStep);
        RemoveCookingStepCommand = new RelayCommand(OnRemoveCookingStep);
        MoveStepUpCommand = new RelayCommand(OnMoveStepUp);
        MoveStepDownCommand = new RelayCommand(OnMoveStepDown);
        BrowseImageCommand = new RelayCommand(OnBrowseImage);
        SaveRecipeCommand = new AsyncRelayCommand(OnSaveRecipeAsync);
        CancelCommand = new RelayCommand(OnCancel);
    }

    public ObservableCollection<RecipeIngredient> Ingredients { get; }
    public ObservableCollection<CookingStep> CookingSteps { get; }
    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> Cuisines { get; }
    public ObservableCollection<DifficultyLevel> Difficulties { get; }
    public ObservableCollection<IngredientCategory> IngredientCategories { get; }

    public bool IsEditMode
    {
        get => _isEditMode;
        set => SetProperty(ref _isEditMode, value);
    }

    public string FormTitle
    {
        get => _formTitle;
        set => SetProperty(ref _formTitle, value);
    }

    public string RecipeName
    {
        get => _recipeName;
        set => SetProperty(ref _recipeName, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public string ImagePath
    {
        get => _imagePath;
        set => SetProperty(ref _imagePath, value);
    }

    public string Cuisine
    {
        get => _cuisine;
        set => SetProperty(ref _cuisine, value);
    }

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public int PreparationTime
    {
        get => _prepTime;
        set => SetProperty(ref _prepTime, value);
    }

    public int CookingTime
    {
        get => _cookTime;
        set => SetProperty(ref _cookTime, value);
    }

    public int Servings
    {
        get => _servings;
        set => SetProperty(ref _servings, value);
    }

    public DifficultyLevel Difficulty
    {
        get => _difficulty;
        set => SetProperty(ref _difficulty, value);
    }

    public string YouTubeUrl
    {
        get => _youTubeUrl;
        set => SetProperty(ref _youTubeUrl, value);
    }

    public string CookingTips
    {
        get => _cookingTips;
        set => SetProperty(ref _cookingTips, value);
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    public bool IsVegetarian
    {
        get => _isVegetarian;
        set
        {
            if (SetProperty(ref _isVegetarian, value) && value)
            {
                IsNonVegetarian = false;
            }
        }
    }

    public bool IsVegan
    {
        get => _isVegan;
        set
        {
            if (SetProperty(ref _isVegan, value) && value)
            {
                IsVegetarian = true;
                IsNonVegetarian = false;
            }
        }
    }

    public bool IsGlutenFree
    {
        get => _isGlutenFree;
        set => SetProperty(ref _isGlutenFree, value);
    }

    public bool IsNonVegetarian
    {
        get => _isNonVegetarian;
        set
        {
            if (SetProperty(ref _isNonVegetarian, value) && value)
            {
                IsVegetarian = false;
                IsVegan = false;
            }
        }
    }

    public string ValidationErrorMessage
    {
        get => _validationErrorMessage;
        set => SetProperty(ref _validationErrorMessage, value);
    }

    public bool HasValidationError
    {
        get => _hasValidationError;
        set => SetProperty(ref _hasValidationError, value);
    }

    public ICommand AddIngredientRowCommand { get; }
    public ICommand RemoveIngredientRowCommand { get; }
    public ICommand AddCookingStepCommand { get; }
    public ICommand RemoveCookingStepCommand { get; }
    public ICommand MoveStepUpCommand { get; }
    public ICommand MoveStepDownCommand { get; }
    public ICommand BrowseImageCommand { get; }
    public ICommand SaveRecipeCommand { get; }
    public ICommand CancelCommand { get; }

    public void ReceiveParameter(object parameter)
    {
        if (parameter is int id && id > 0)
        {
            _recipeId = id;
            IsEditMode = true;
            FormTitle = "Edit Recipe";
        }
    }

    public override async Task InitializeAsync()
    {
        if (IsEditMode && _recipeId > 0)
        {
            IsBusy = true;
            try
            {
                var recipe = await _recipeService.GetRecipeByIdAsync(_recipeId);
                if (recipe != null)
                {
                    RecipeName = recipe.RecipeName;
                    Description = recipe.Description;
                    ImagePath = recipe.ImagePath;
                    Cuisine = recipe.Cuisine;
                    Category = recipe.Category;
                    PreparationTime = recipe.PreparationTime;
                    CookingTime = recipe.CookingTime;
                    Servings = recipe.Servings;
                    Difficulty = recipe.Difficulty;
                    YouTubeUrl = recipe.YouTubeUrl;
                    CookingTips = recipe.CookingTips;
                    IsFavorite = recipe.IsFavorite;

                    // Parse dietary tags
                    var tags = recipe.DietaryTags ?? string.Empty;
                    IsVegetarian = tags.Contains("Vegetarian", StringComparison.OrdinalIgnoreCase) && !tags.Contains("Non-Vegetarian", StringComparison.OrdinalIgnoreCase);
                    IsVegan = tags.Contains("Vegan", StringComparison.OrdinalIgnoreCase);
                    IsGlutenFree = tags.Contains("Gluten-Free", StringComparison.OrdinalIgnoreCase);
                    IsNonVegetarian = tags.Contains("Non-Vegetarian", StringComparison.OrdinalIgnoreCase);

                    Ingredients.Clear();
                    foreach (var ing in recipe.Ingredients)
                    {
                        Ingredients.Add(new RecipeIngredient
                        {
                            IngredientName = ing.IngredientName,
                            Quantity = ing.Quantity,
                            Unit = ing.Unit,
                            Category = ing.Category
                        });
                    }

                    CookingSteps.Clear();
                    foreach (var s in recipe.CookingSteps)
                    {
                        CookingSteps.Add(new CookingStep
                        {
                            StepNumber = s.StepNumber,
                            Instruction = s.Instruction
                        });
                    }
                }
            }
            finally
            {
                IsBusy = false;
            }
        }
        else
        {
            // Defaults for new recipe
            FormTitle = "Add New Recipe";
            if (Ingredients.Count == 0)
            {
                Ingredients.Add(new RecipeIngredient { IngredientName = "", Quantity = 1, Unit = "pieces", Category = IngredientCategory.Vegetables });
                Ingredients.Add(new RecipeIngredient { IngredientName = "", Quantity = 1, Unit = "tsp", Category = IngredientCategory.Spices });
            }

            if (CookingSteps.Count == 0)
            {
                CookingSteps.Add(new CookingStep { StepNumber = 1, Instruction = "" });
                CookingSteps.Add(new CookingStep { StepNumber = 2, Instruction = "" });
            }
        }
    }

    private void OnAddIngredientRow(object? _)
    {
        Ingredients.Add(new RecipeIngredient
        {
            IngredientName = string.Empty,
            Quantity = 1,
            Unit = "pieces",
            Category = IngredientCategory.Vegetables
        });
    }

    private void OnRemoveIngredientRow(object? parameter)
    {
        if (parameter is RecipeIngredient ing)
        {
            Ingredients.Remove(ing);
        }
    }

    private void OnAddCookingStep(object? _)
    {
        CookingSteps.Add(new CookingStep
        {
            StepNumber = CookingSteps.Count + 1,
            Instruction = string.Empty
        });
    }

    private void OnRemoveCookingStep(object? parameter)
    {
        if (parameter is CookingStep step)
        {
            CookingSteps.Remove(step);
            // Re-index
            for (int i = 0; i < CookingSteps.Count; i++)
            {
                CookingSteps[i].StepNumber = i + 1;
            }
        }
    }

    private void OnMoveStepUp(object? parameter)
    {
        if (parameter is CookingStep step)
        {
            int index = CookingSteps.IndexOf(step);
            if (index > 0)
            {
                CookingSteps.Move(index, index - 1);
                for (int i = 0; i < CookingSteps.Count; i++) CookingSteps[i].StepNumber = i + 1;
            }
        }
    }

    private void OnMoveStepDown(object? parameter)
    {
        if (parameter is CookingStep step)
        {
            int index = CookingSteps.IndexOf(step);
            if (index < CookingSteps.Count - 1)
            {
                CookingSteps.Move(index, index + 1);
                for (int i = 0; i < CookingSteps.Count; i++) CookingSteps[i].StepNumber = i + 1;
            }
        }
    }

    private void OnBrowseImage(object? _)
    {
        var filePath = _dialogService.OpenImageFileDialog();
        if (!string.IsNullOrEmpty(filePath))
        {
            ImagePath = filePath;
        }
    }

    private async Task OnSaveRecipeAsync(object? _)
    {
        HasValidationError = false;
        ValidationErrorMessage = string.Empty;

        // Validation
        if (string.IsNullOrWhiteSpace(RecipeName))
        {
            ShowError("Please enter a recipe name.");
            return;
        }

        if (PreparationTime < 0 || CookingTime < 0)
        {
            ShowError("Preparation and cooking times must be 0 or greater.");
            return;
        }

        if (Servings <= 0)
        {
            ShowError("Servings must be at least 1.");
            return;
        }

        var validIngredients = Ingredients.Where(i => !string.IsNullOrWhiteSpace(i.IngredientName)).ToList();
        if (validIngredients.Count == 0)
        {
            ShowError("Please provide at least one ingredient with a name.");
            return;
        }

        var validSteps = CookingSteps.Where(s => !string.IsNullOrWhiteSpace(s.Instruction)).ToList();
        if (validSteps.Count == 0)
        {
            ShowError("Please provide at least one cooking instruction step.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(YouTubeUrl) && !_youTubeService.IsValidYouTubeUrl(YouTubeUrl))
        {
            ShowError("The entered YouTube URL is invalid. Please provide a valid YouTube link (e.g., https://www.youtube.com/watch?v=... or https://youtu.be/...).");
            return;
        }

        // Dietary tags
        var tags = new List<string>();
        if (IsNonVegetarian) tags.Add("Non-Vegetarian");
        else
        {
            if (IsVegetarian) tags.Add("Vegetarian");
            if (IsVegan) tags.Add("Vegan");
        }
        if (IsGlutenFree) tags.Add("Gluten-Free");

        var recipe = new Recipe
        {
            RecipeId = _recipeId,
            RecipeName = RecipeName.Trim(),
            Description = Description?.Trim() ?? string.Empty,
            ImagePath = ImagePath?.Trim() ?? string.Empty,
            Cuisine = Cuisine?.Trim() ?? "Indian",
            Category = Category?.Trim() ?? "Dinner",
            PreparationTime = PreparationTime,
            CookingTime = CookingTime,
            Servings = Servings,
            Difficulty = Difficulty,
            YouTubeUrl = YouTubeUrl?.Trim() ?? string.Empty,
            CookingTips = CookingTips?.Trim() ?? string.Empty,
            DietaryTags = string.Join(", ", tags),
            IsFavorite = IsFavorite
        };

        foreach (var ing in validIngredients)
        {
            recipe.Ingredients.Add(ing);
        }

        for (int i = 0; i < validSteps.Count; i++)
        {
            validSteps[i].StepNumber = i + 1;
            recipe.CookingSteps.Add(validSteps[i]);
        }

        IsBusy = true;
        try
        {
            int savedId = await _recipeService.SaveRecipeAsync(recipe);
            _dialogService.ShowMessage(
                "Recipe Saved",
                $"Recipe '{recipe.RecipeName}' was saved successfully!");

            _navigationService.NavigateTo<RecipeDetailsViewModel>(savedId);
        }
        catch (Exception ex)
        {
            ShowError($"Failed to save recipe: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowError(string message)
    {
        ValidationErrorMessage = message;
        HasValidationError = true;
    }

    private void OnCancel(object? _)
    {
        _navigationService.NavigateBack();
    }
}
