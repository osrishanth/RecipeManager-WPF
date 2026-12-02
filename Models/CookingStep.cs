using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class CookingStep : INotifyPropertyChanged
{
    private int _stepNumber;
    private string _instruction = string.Empty;

    public int StepId { get; set; }
    public int RecipeId { get; set; }

    public int StepNumber
    {
        get => _stepNumber;
        set => SetProperty(ref _stepNumber, value);
    }

    public string Instruction
    {
        get => _instruction;
        set => SetProperty(ref _instruction, value);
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
