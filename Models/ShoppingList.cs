using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class ShoppingList : INotifyPropertyChanged
{
    private int _shoppingListId;
    private string _listName = "My Shopping List";
    private DateTime _createdAt = DateTime.Now;

    public int ShoppingListId
    {
        get => _shoppingListId;
        set => SetProperty(ref _shoppingListId, value);
    }

    public string ListName
    {
        get => _listName;
        set => SetProperty(ref _listName, value);
    }

    public DateTime CreatedAt
    {
        get => _createdAt;
        set => SetProperty(ref _createdAt, value);
    }

    public ObservableCollection<ShoppingListItem> Items { get; set; } = new();

    public int TotalItemsCount => Items.Count;
    public int PurchasedItemsCount => Items.Count(i => i.IsPurchased);
    public int UnpurchasedItemsCount => Items.Count(i => !i.IsPurchased);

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
