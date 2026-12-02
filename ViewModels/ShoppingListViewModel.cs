using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using RecipeManager.Models;
using RecipeManager.Services;

namespace RecipeManager.ViewModels;

public class ShoppingListViewModel : ViewModelBase
{
    private readonly IShoppingListService _shoppingListService;
    private readonly IMealPlannerService _mealPlannerService;
    private readonly IDialogService _dialogService;

    private ShoppingList? _currentList;
    private int _unpurchasedCount;
    private int _purchasedCount;

    // Manual item form properties
    private string _newItemName = string.Empty;
    private double _newItemQuantity = 1;
    private string _newItemUnit = "pieces";
    private IngredientCategory _newItemCategory = IngredientCategory.Vegetables;
    private bool _isAddingItem;

    // Date range generation properties
    private DateTime _startDate = DateTime.Today;
    private DateTime _endDate = DateTime.Today.AddDays(6);
    private bool _isGeneratingFromRange;

    // Notification toast
    private string _toastMessage = string.Empty;
    private bool _showToast;

    public ShoppingListViewModel(
        IShoppingListService shoppingListService,
        IMealPlannerService mealPlannerService,
        IDialogService dialogService)
    {
        _shoppingListService = shoppingListService;
        _mealPlannerService = mealPlannerService;
        _dialogService = dialogService;

        CategoryGroups = new ObservableCollection<ShoppingCategoryGroup>();
        PurchasedItems = new ObservableCollection<ShoppingListItem>();
        AvailableCategories = new ObservableCollection<IngredientCategory>
        {
            IngredientCategory.Vegetables,
            IngredientCategory.Fruits,
            IngredientCategory.Dairy,
            IngredientCategory.Meat,
            IngredientCategory.Grains,
            IngredientCategory.Spices,
            IngredientCategory.Other
        };

        TogglePurchasedCommand = new AsyncRelayCommand(OnTogglePurchasedAsync);
        RemoveItemCommand = new AsyncRelayCommand(OnRemoveItemAsync);
        ClearPurchasedCommand = new AsyncRelayCommand(OnClearPurchasedAsync);
        AddNewItemCommand = new AsyncRelayCommand(OnAddNewItemAsync);
        ShowAddItemCommand = new RelayCommand(_ => IsAddingItem = !IsAddingItem);
        ExportToFileCommand = new AsyncRelayCommand(OnExportToFileAsync);
        CopyToClipboardCommand = new AsyncRelayCommand(OnCopyToClipboardAsync);
        GenerateFromRangeCommand = new AsyncRelayCommand(OnGenerateFromRangeAsync);
        ToggleGeneratePanelCommand = new RelayCommand(_ => IsGeneratingFromRange = !IsGeneratingFromRange);
    }

    public ObservableCollection<ShoppingCategoryGroup> CategoryGroups { get; }
    public ObservableCollection<ShoppingListItem> PurchasedItems { get; }
    public ObservableCollection<IngredientCategory> AvailableCategories { get; }

    public ShoppingList? CurrentList
    {
        get => _currentList;
        set => SetProperty(ref _currentList, value);
    }

    public int UnpurchasedCount
    {
        get => _unpurchasedCount;
        set => SetProperty(ref _unpurchasedCount, value);
    }

    public int PurchasedCount
    {
        get => _purchasedCount;
        set => SetProperty(ref _purchasedCount, value);
    }

    public bool HasPurchasedItems => PurchasedCount > 0;
    public bool HasNoItems => (UnpurchasedCount + PurchasedCount) == 0 && !IsBusy;

    public string NewItemName
    {
        get => _newItemName;
        set => SetProperty(ref _newItemName, value);
    }

    public double NewItemQuantity
    {
        get => _newItemQuantity;
        set => SetProperty(ref _newItemQuantity, value);
    }

    public string NewItemUnit
    {
        get => _newItemUnit;
        set => SetProperty(ref _newItemUnit, value);
    }

    public IngredientCategory NewItemCategory
    {
        get => _newItemCategory;
        set => SetProperty(ref _newItemCategory, value);
    }

    public bool IsAddingItem
    {
        get => _isAddingItem;
        set => SetProperty(ref _isAddingItem, value);
    }

    public DateTime StartDate
    {
        get => _startDate;
        set => SetProperty(ref _startDate, value);
    }

    public DateTime EndDate
    {
        get => _endDate;
        set => SetProperty(ref _endDate, value);
    }

    public bool IsGeneratingFromRange
    {
        get => _isGeneratingFromRange;
        set => SetProperty(ref _isGeneratingFromRange, value);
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

    public ICommand TogglePurchasedCommand { get; }
    public ICommand RemoveItemCommand { get; }
    public ICommand ClearPurchasedCommand { get; }
    public ICommand AddNewItemCommand { get; }
    public ICommand ShowAddItemCommand { get; }
    public ICommand ExportToFileCommand { get; }
    public ICommand CopyToClipboardCommand { get; }
    public ICommand GenerateFromRangeCommand { get; }
    public ICommand ToggleGeneratePanelCommand { get; }

    public override async Task InitializeAsync()
    {
        await LoadShoppingListAsync();
    }

    public async Task LoadShoppingListAsync()
    {
        IsBusy = true;
        try
        {
            CurrentList = await _shoppingListService.GetOrCreateDefaultListAsync();
            var allItems = await _shoppingListService.GetItemsAsync(CurrentList.ShoppingListId);

            CategoryGroups.Clear();
            PurchasedItems.Clear();

            var unpurchased = allItems.Where(i => !i.IsPurchased).ToList();
            var purchased = allItems.Where(i => i.IsPurchased).ToList();

            foreach (var item in purchased)
            {
                PurchasedItems.Add(item);
            }

            var grouped = unpurchased.GroupBy(i => i.Category).OrderBy(g => g.Key);
            foreach (var grp in grouped)
            {
                var groupModel = new ShoppingCategoryGroup(grp.Key);
                foreach (var item in grp)
                {
                    groupModel.Items.Add(item);
                }
                CategoryGroups.Add(groupModel);
            }

            UnpurchasedCount = unpurchased.Count;
            PurchasedCount = purchased.Count;

            OnPropertyChanged(nameof(HasPurchasedItems));
            OnPropertyChanged(nameof(HasNoItems));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnTogglePurchasedAsync(object? parameter)
    {
        if (parameter is ShoppingListItem item)
        {
            await _shoppingListService.TogglePurchasedAsync(item.ShoppingListItemId, item.IsPurchased);
            await LoadShoppingListAsync();
        }
    }

    private async Task OnRemoveItemAsync(object? parameter)
    {
        if (parameter is ShoppingListItem item)
        {
            await _shoppingListService.RemoveItemAsync(item.ShoppingListItemId);
            await LoadShoppingListAsync();
            ShowNotification($"Removed '{item.IngredientName}' from list.");
        }
    }

    private async Task OnClearPurchasedAsync(object? _)
    {
        if (CurrentList == null || PurchasedCount == 0) return;

        var confirmed = _dialogService.ShowConfirmation(
            "Clear Purchased Items",
            $"Are you sure you want to delete all {PurchasedCount} purchased items?");

        if (confirmed)
        {
            int deleted = await _shoppingListService.ClearPurchasedItemsAsync(CurrentList.ShoppingListId);
            await LoadShoppingListAsync();
            ShowNotification($"Cleared {deleted} purchased items.");
        }
    }

    private async Task OnAddNewItemAsync(object? _)
    {
        if (CurrentList == null) return;

        if (string.IsNullOrWhiteSpace(NewItemName))
        {
            _dialogService.ShowMessage("Validation Error", "Please enter an item name.");
            return;
        }

        if (NewItemQuantity <= 0)
        {
            _dialogService.ShowMessage("Validation Error", "Quantity must be greater than 0.");
            return;
        }

        await _shoppingListService.AddItemAsync(
            CurrentList.ShoppingListId,
            NewItemName.Trim(),
            NewItemQuantity,
            NewItemUnit?.Trim() ?? string.Empty,
            NewItemCategory);

        NewItemName = string.Empty;
        NewItemQuantity = 1;
        IsAddingItem = false;

        await LoadShoppingListAsync();
        ShowNotification("Item added to shopping list!");
    }

    private async Task OnExportToFileAsync(object? _)
    {
        if (CurrentList == null) return;

        var text = await _shoppingListService.ExportShoppingListTextAsync(CurrentList.ShoppingListId);
        var filePath = _dialogService.SaveTextFileDialog($"ShoppingList_{DateTime.Now:yyyyMMdd}.txt");

        if (!string.IsNullOrEmpty(filePath))
        {
            await File.WriteAllTextAsync(filePath, text);
            _dialogService.ShowMessage("Export Complete", $"Shopping list successfully exported to:\n{filePath}");
        }
    }

    private async Task OnCopyToClipboardAsync(object? _)
    {
        if (CurrentList == null) return;

        var text = await _shoppingListService.ExportShoppingListTextAsync(CurrentList.ShoppingListId);
        Clipboard.SetText(text);
        ShowNotification("Shopping list copied to clipboard!");
    }

    private async Task OnGenerateFromRangeAsync(object? _)
    {
        if (CurrentList == null) return;

        if (EndDate < StartDate)
        {
            _dialogService.ShowMessage("Invalid Date Range", "End date must be greater than or equal to start date.");
            return;
        }

        IsBusy = true;
        try
        {
            int count = await _shoppingListService.GenerateFromDateRangeAsync(CurrentList.ShoppingListId, StartDate, EndDate);
            IsGeneratingFromRange = false;
            await LoadShoppingListAsync();

            _dialogService.ShowMessage(
                "List Updated",
                $"Successfully added and combined {count} items from meals planned between {StartDate:MMM d} and {EndDate:MMM d, yyyy}!");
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

public class ShoppingCategoryGroup : ViewModelBase
{
    public ShoppingCategoryGroup(IngredientCategory category)
    {
        Category = category;
        Items = new ObservableCollection<ShoppingListItem>();
    }

    public IngredientCategory Category { get; }
    public string CategoryName => Category.ToString();
    public ObservableCollection<ShoppingListItem> Items { get; }
}
