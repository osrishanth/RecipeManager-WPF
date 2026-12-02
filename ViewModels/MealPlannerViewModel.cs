using System.Collections.ObjectModel;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class MealPlannerViewModel : ViewModelBase
{
    private readonly IMealPlannerService _mealPlannerService;
    private readonly IRecipeService _recipeService;
    private readonly IShoppingListService _shoppingListService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    private DateTime _currentWeekStart;
    private string _weekRangeTitle = string.Empty;
    private DayPlanModel? _selectedDay;
    private string _toastMessage = string.Empty;
    private bool _showToast;

    public MealPlannerViewModel(
        IMealPlannerService mealPlannerService,
        IRecipeService recipeService,
        IShoppingListService shoppingListService,
        INavigationService navigationService,
        IDialogService dialogService)
    {
        _mealPlannerService = mealPlannerService;
        _recipeService = recipeService;
        _shoppingListService = shoppingListService;
        _navigationService = navigationService;
        _dialogService = dialogService;

        // Start week on Monday
        var today = DateTime.Today;
        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
        _currentWeekStart = today.AddDays(-1 * diff).Date;

        Days = new ObservableCollection<DayPlanModel>();
        AvailableRecipes = new ObservableCollection<Recipe>();

        PreviousWeekCommand = new AsyncRelayCommand(OnPreviousWeekAsync);
        NextWeekCommand = new AsyncRelayCommand(OnNextWeekAsync);
        ThisWeekCommand = new AsyncRelayCommand(OnThisWeekAsync);
        SelectDayCommand = new RelayCommand(OnSelectDay);
        AddBreakfastCommand = new AsyncRelayCommand(p => OnAddMealToDayAsync(p as DayPlanModel, MealType.Breakfast));
        AddLunchCommand = new AsyncRelayCommand(p => OnAddMealToDayAsync(p as DayPlanModel, MealType.Lunch));
        AddEveningSnacksCommand = new AsyncRelayCommand(p => OnAddMealToDayAsync(p as DayPlanModel, MealType.EveningSnacks));
        AddDinnerCommand = new AsyncRelayCommand(p => OnAddMealToDayAsync(p as DayPlanModel, MealType.Dinner));
        RemoveMealPlanCommand = new AsyncRelayCommand(OnRemoveMealPlanAsync);
        OpenRecipeDetailsCommand = new RelayCommand(OnOpenRecipeDetails);
        GenerateShoppingListCommand = new AsyncRelayCommand(OnGenerateShoppingListAsync);
    }

    public ObservableCollection<DayPlanModel> Days { get; }
    public ObservableCollection<Recipe> AvailableRecipes { get; }

    public string WeekRangeTitle
    {
        get => _weekRangeTitle;
        set => SetProperty(ref _weekRangeTitle, value);
    }

    public DayPlanModel? SelectedDay
    {
        get => _selectedDay;
        set => SetProperty(ref _selectedDay, value);
    }

    public string ToastMessage
    {
        get => _toastMessage;
        set => SetProperty(ref _toastMessage, value);
    }

    public bool ShowToast
    {
        get => _showToast;
        set => SetProperty(ref _showToast, value);
    }

    public ICommand PreviousWeekCommand { get; }
    public ICommand NextWeekCommand { get; }
    public ICommand ThisWeekCommand { get; }
    public ICommand SelectDayCommand { get; }
    public ICommand AddBreakfastCommand { get; }
    public ICommand AddLunchCommand { get; }
    public ICommand AddEveningSnacksCommand { get; }
    public ICommand AddDinnerCommand { get; }
    public ICommand RemoveMealPlanCommand { get; }
    public ICommand OpenRecipeDetailsCommand { get; }
    public ICommand GenerateShoppingListCommand { get; }

    public override async Task InitializeAsync()
    {
        await LoadAvailableRecipesAsync();
        await LoadWeekPlansAsync();
    }

    private async Task LoadAvailableRecipesAsync()
    {
        try
        {
            var recipes = await _recipeService.GetRecipesAsync();
            AvailableRecipes.Clear();
            foreach (var r in recipes) AvailableRecipes.Add(r);
        }
        catch
        {
            // Ignore during startup
        }
    }

    private async Task LoadWeekPlansAsync()
    {
        IsBusy = true;
        try
        {
            var endOfWeek = _currentWeekStart.AddDays(6);
            WeekRangeTitle = $"{_currentWeekStart:MMM d} – {endOfWeek:MMM d, yyyy}";

            var plans = await _mealPlannerService.GetMealPlansForWeekAsync(_currentWeekStart);

            Days.Clear();
            for (int i = 0; i < 7; i++)
            {
                var date = _currentWeekStart.AddDays(i);
                var dayModel = new DayPlanModel(date);

                var dayPlans = plans.Where(p => p.PlannedDate.Date == date.Date).ToList();

                dayModel.Breakfast = dayPlans.FirstOrDefault(p => p.MealType == MealType.Breakfast);
                dayModel.Lunch = dayPlans.FirstOrDefault(p => p.MealType == MealType.Lunch);
                dayModel.EveningSnacks = dayPlans.FirstOrDefault(p => p.MealType == MealType.EveningSnacks);
                dayModel.Dinner = dayPlans.FirstOrDefault(p => p.MealType == MealType.Dinner);

                Days.Add(dayModel);
            }

            // Select today if in view, otherwise Monday
            SelectedDay = Days.FirstOrDefault(d => d.Date.Date == DateTime.Today) ?? Days.FirstOrDefault();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnPreviousWeekAsync()
    {
        _currentWeekStart = _currentWeekStart.AddDays(-7);
        await LoadWeekPlansAsync();
    }

    private async Task OnNextWeekAsync()
    {
        _currentWeekStart = _currentWeekStart.AddDays(7);
        await LoadWeekPlansAsync();
    }

    private async Task OnThisWeekAsync()
    {
        var today = DateTime.Today;
        int diff = (7 + (today.DayOfWeek - DayOfWeek.Monday)) % 7;
        _currentWeekStart = today.AddDays(-1 * diff).Date;
        await LoadWeekPlansAsync();
    }

    private void OnSelectDay(object? parameter)
    {
        if (parameter is DayPlanModel day)
        {
            SelectedDay = day;
        }
    }

    private async Task OnAddMealToDayAsync(DayPlanModel? day, MealType mealType)
    {
        if (day == null) return;

        if (AvailableRecipes.Count == 0)
        {
            await LoadAvailableRecipesAsync();
        }

        // Show meal plan dialog or quick picker
        var dialog = new Views.Dialogs.SelectRecipeForSlotDialog(AvailableRecipes.ToList(), day.Date, mealType);
        if (System.Windows.Application.Current?.MainWindow != null)
        {
            dialog.Owner = System.Windows.Application.Current.MainWindow;
        }

        if (dialog.ShowDialog() == true && dialog.SelectedRecipe != null)
        {
            var plan = new MealPlan
            {
                RecipeId = dialog.SelectedRecipe.RecipeId,
                PlannedDate = day.Date,
                MealType = mealType,
                PlannedServings = dialog.SelectedServings > 0 ? dialog.SelectedServings : 4
            };

            await _mealPlannerService.AddMealPlanAsync(plan);
            await LoadWeekPlansAsync();
            ShowNotification($"Planned '{dialog.SelectedRecipe.RecipeName}' for {mealType} on {day.Date:ddd, MMM d}!");
        }
    }

    private async Task OnRemoveMealPlanAsync(object? parameter)
    {
        if (parameter is MealPlan plan)
        {
            var confirmed = _dialogService.ShowConfirmation(
                "Remove Meal Plan",
                $"Remove '{plan.RecipeName}' from {plan.MealTypeName} on {plan.PlannedDate:ddd, MMM d}?");

            if (confirmed)
            {
                await _mealPlannerService.RemoveMealPlanAsync(plan.MealPlanId);
                await LoadWeekPlansAsync();
                ShowNotification("Meal plan removed.");
            }
        }
    }

    private void OnOpenRecipeDetails(object? parameter)
    {
        if (parameter is MealPlan plan && plan.RecipeId > 0)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(plan.RecipeId);
        }
        else if (parameter is int recipeId && recipeId > 0)
        {
            _navigationService.NavigateTo<RecipeDetailsViewModel>(recipeId);
        }
    }

    private async Task OnGenerateShoppingListAsync(object? _)
    {
        IsBusy = true;
        try
        {
            var list = await _shoppingListService.GetOrCreateDefaultListAsync();
            var endOfWeek = _currentWeekStart.AddDays(6);
            int count = await _shoppingListService.GenerateFromDateRangeAsync(list.ShoppingListId, _currentWeekStart, endOfWeek);

            _dialogService.ShowMessage(
                "Shopping List Generated",
                $"Successfully added and combined {count} ingredients from this week's planned meals into your shopping list!");

            _navigationService.NavigateTo<ShoppingListViewModel>();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowNotification(string message)
    {
        ToastMessage = message;
        ShowToast = true;
        Task.Delay(3000).ContinueWith(_ =>
        {
            ShowToast = false;
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }
}

public class MealSlotParam
{
    public DateTime Date { get; set; }
    public MealType MealType { get; set; }
}

public class DayPlanModel : ViewModelBase
{
    private MealPlan? _breakfast;
    private MealPlan? _lunch;
    private MealPlan? _eveningSnacks;
    private MealPlan? _dinner;

    public DayPlanModel(DateTime date)
    {
        Date = date;
    }

    public DateTime Date { get; }
    public string DayName => Date.ToString("dddd");
    public string ShortDate => Date.ToString("MMM d");
    public bool IsToday => Date.Date == DateTime.Today;

    public MealPlan? Breakfast
    {
        get => _breakfast;
        set
        {
            if (SetProperty(ref _breakfast, value))
            {
                NotifyCalculatedProperties();
            }
        }
    }

    public MealPlan? Lunch
    {
        get => _lunch;
        set
        {
            if (SetProperty(ref _lunch, value))
            {
                NotifyCalculatedProperties();
            }
        }
    }

    public MealPlan? EveningSnacks
    {
        get => _eveningSnacks;
        set
        {
            if (SetProperty(ref _eveningSnacks, value))
            {
                NotifyCalculatedProperties();
            }
        }
    }

    public MealPlan? Dinner
    {
        get => _dinner;
        set
        {
            if (SetProperty(ref _dinner, value))
            {
                NotifyCalculatedProperties();
            }
        }
    }

    public int PlannedMealsCount => 
        (Breakfast != null ? 1 : 0) + 
        (Lunch != null ? 1 : 0) + 
        (EveningSnacks != null ? 1 : 0) + 
        (Dinner != null ? 1 : 0);

    public int TotalEstimatedCookingTime =>
        (Breakfast?.EstimatedTotalTime ?? 0) +
        (Lunch?.EstimatedTotalTime ?? 0) +
        (EveningSnacks?.EstimatedTotalTime ?? 0) +
        (Dinner?.EstimatedTotalTime ?? 0);

    public string FormattedTotalTime => $"{TotalEstimatedCookingTime} mins";

    private void NotifyCalculatedProperties()
    {
        OnPropertyChanged(nameof(PlannedMealsCount));
        OnPropertyChanged(nameof(TotalEstimatedCookingTime));
        OnPropertyChanged(nameof(FormattedTotalTime));
    }
}
