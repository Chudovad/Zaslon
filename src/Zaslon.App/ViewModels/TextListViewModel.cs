using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Zaslon.App.ViewModels;

/// <summary>A list of short texts that can be added and removed.</summary>
/// <param name="parse">Returns the text in its final form, or null when it is not valid.</param>
/// <param name="describe">How an item is shown.</param>
internal sealed partial class TextListViewModel(
    Func<string, string?> parse, string invalidText, Func<string, string>? describe = null) : ObservableObject
{
    public event Action? Changed;

    public ObservableCollection<TextItem> Items { get; } = [];

    public IReadOnlyList<string> Values => [.. Items.Select(item => item.Value)];

    [ObservableProperty]
    public partial string NewText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Error { get; private set; }

    public void Load(IEnumerable<string> values)
    {
        Items.Clear();
        foreach (var value in values)
        {
            Items.Add(CreateItem(value));
        }
    }

    public bool TryAdd(string text)
    {
        if (parse(text.Trim()) is not { } value)
        {
            return false;
        }

        if (!Values.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            Items.Add(CreateItem(value));
            Changed?.Invoke();
        }

        return true;
    }

    partial void OnNewTextChanged(string value) => Error = null;

    [RelayCommand]
    private void Add()
    {
        if (TryAdd(NewText))
        {
            NewText = string.Empty;
        }
        else
        {
            Error = invalidText;
        }
    }

    [RelayCommand]
    private void Remove(TextItem item)
    {
        Items.Remove(item);
        Changed?.Invoke();
    }

    private TextItem CreateItem(string value) => new(value, describe?.Invoke(value) ?? value, RemoveCommand);
}
