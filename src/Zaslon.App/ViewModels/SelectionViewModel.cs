using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Zaslon.App.ViewModels;

/// <summary>A list of options, any number of which may be selected.</summary>
internal sealed class SelectionViewModel<T> : ObservableObject
{
    public event Action? Changed;

    public ObservableCollection<SelectableViewModel> Items { get; } = [];

    public IReadOnlyList<T> Selected =>
        [.. Items.OfType<SelectableViewModel<T>>().Where(item => item.IsSelected).Select(item => item.Value)];

    public bool IsEmpty => Items.Count == 0;

    public void Load(IEnumerable<SelectableViewModel<T>> items)
    {
        foreach (var item in Items)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        Items.Clear();
        foreach (var item in items)
        {
            item.PropertyChanged += OnItemChanged;
            Items.Add(item);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e) => Changed?.Invoke();
}
