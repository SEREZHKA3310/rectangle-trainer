using System.Windows.Input;

namespace RectangleTrainer.App.ViewModels;

internal sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter)) execute();
    }

    public void UpdateAvailability() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
