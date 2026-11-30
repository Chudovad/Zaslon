using CommunityToolkit.Mvvm.ComponentModel;

namespace Zaslon.App.ViewModels;

/// <summary>An option with a check box.</summary>
internal abstract partial class SelectableViewModel(string title, string details) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public string Title { get; } = title;

    public string Details { get; } = details;

    public bool HasDetails => Details.Length > 0;
}
