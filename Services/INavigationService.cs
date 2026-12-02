using RecipeManager.ViewModels;

namespace RecipeManager.Services;

public interface INavigationService
{
    ViewModelBase? CurrentViewModel { get; }
    event Action<ViewModelBase>? CurrentViewModelChanged;

    void NavigateTo<TViewModel>(object? parameter = null) where TViewModel : ViewModelBase;
    void NavigateBack();
    bool CanNavigateBack { get; }
}

public class NavigationService : INavigationService
{
    private readonly Func<Type, ViewModelBase> _viewModelFactory;
    private readonly Stack<ViewModelBase> _history = new();
    private ViewModelBase? _currentViewModel;

    public NavigationService(Func<Type, ViewModelBase> viewModelFactory)
    {
        _viewModelFactory = viewModelFactory;
    }

    public ViewModelBase? CurrentViewModel
    {
        get => _currentViewModel;
        private set
        {
            _currentViewModel = value;
            CurrentViewModelChanged?.Invoke(_currentViewModel!);
        }
    }

    public event Action<ViewModelBase>? CurrentViewModelChanged;

    public bool CanNavigateBack => _history.Count > 0;

    public void NavigateTo<TViewModel>(object? parameter = null) where TViewModel : ViewModelBase
    {
        if (_currentViewModel != null)
        {
            _history.Push(_currentViewModel);
        }

        var nextVm = _viewModelFactory(typeof(TViewModel));
        if (parameter != null && nextVm is IParameterReceiver receiver)
        {
            receiver.ReceiveParameter(parameter);
        }

        CurrentViewModel = nextVm;
    }

    public void NavigateBack()
    {
        if (_history.Count > 0)
        {
            CurrentViewModel = _history.Pop();
        }
    }
}

public interface IParameterReceiver
{
    void ReceiveParameter(object parameter);
}
