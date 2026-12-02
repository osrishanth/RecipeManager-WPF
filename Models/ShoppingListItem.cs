using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class ShoppingListItem : INotifyPropertyChanged
{
    private int _shoppingListItemId;
    private int _shoppingListId;
    private string _ingredientName = string.Empty;
    private double _quantity;
    private string _unit = string.Empty;
    private IngredientCategory _category = IngredientCategory.Other;
    private bool _isPurchased;

    public int ShoppingListItemId
    {
        get => _shoppingListItemId;
        set => SetProperty(ref _shoppingListItemId, value);
    }

    public int ShoppingListId
    {
        get => _shoppingListId;
        set => SetProperty(ref _shoppingListId, value);
    }

    public string IngredientName
    {
        get => _ingredientName;
        set => SetProperty(ref _ingredientName, value);
    }

    public double Quantity
    {
        get => _quantity;
        set
        {
            if (SetProperty(ref _quantity, value))
            {
                OnPropertyChanged(nameof(DisplayQuantity));
            }
        }
    }

    public string Unit
    {
        get => _unit;
        set
        {
            if (SetProperty(ref _unit, value))
            {
                OnPropertyChanged(nameof(DisplayQuantity));
            }
        }
    }

    public IngredientCategory Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public bool IsPurchased
    {
        get => _isPurchased;
        set => SetProperty(ref _isPurchased, value);
    }

    public string DisplayQuantity
    {
        get
        {
            if (Quantity <= 0 && string.IsNullOrWhiteSpace(Unit)) return string.Empty;
            string qtyStr = (Quantity % 1 == 0) ? $"{Quantity:0}" : $"{Quantity:0.##}";
            return string.IsNullOrWhiteSpace(Unit) ? qtyStr : $"{qtyStr} {Unit}";
        }
    }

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
