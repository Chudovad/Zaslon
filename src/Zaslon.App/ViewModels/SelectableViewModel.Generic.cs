namespace Zaslon.App.ViewModels;

internal sealed class SelectableViewModel<T>(T value, string title, string details) : SelectableViewModel(title, details)
{
    public T Value { get; } = value;
}
