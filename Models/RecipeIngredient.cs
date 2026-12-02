using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class RecipeIngredient : INotifyPropertyChanged
{
    private double _quantity;
    private string _unit = string.Empty;
    private string _ingredientName = string.Empty;
    private IngredientCategory _category = IngredientCategory.Other;
    private double _adjustedQuantity;

    public int RecipeIngredientId { get; set; }
    public int RecipeId { get; set; }
    public int IngredientId { get; set; }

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
                AdjustedQuantity = value;
                OnPropertyChanged(nameof(DisplayQuantity));
            }
        }
    }

    public double AdjustedQuantity
    {
        get => _adjustedQuantity > 0 ? _adjustedQuantity : _quantity;
        set
        {
            if (SetProperty(ref _adjustedQuantity, value))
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

    public string DisplayQuantity
    {
        get
        {
            var qty = AdjustedQuantity;
            string qtyStr = (qty % 1 == 0) ? $"{qty:0}" : $"{qty:0.##}";
            return string.IsNullOrWhiteSpace(Unit) ? qtyStr : $"{qtyStr} {Unit}";
        }
    }

    public void RecalculateForServings(int baseServings, int targetServings)
    {
        if (baseServings <= 0 || targetServings <= 0)
        {
            AdjustedQuantity = Quantity;
            return;
        }

        AdjustedQuantity = Math.Round((Quantity * targetServings) / (double)baseServings, 2);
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
