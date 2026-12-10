using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Zaslon.App.ViewModels;

namespace Zaslon.App.Views;

internal sealed partial class ProgramsView : UserControl
{
    private static readonly FilePickerOpenOptions Options = new()
    {
        Title = "Программа для защиты",
        FileTypeFilter = [new FilePickerFileType("Программы") { Patterns = [OperatingSystem.IsMacOS() ? "*.app" : "*.exe"] }],
    };

    public ProgramsView() => AvaloniaXamlLoader.Load(this);

    private async void ChooseFile(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is { } window
            && await window.StorageProvider.OpenFilePickerAsync(Options) is [var file]
            && DataContext is ProgramsViewModel model)
        {
            model.Custom.SuggestFile(file.Name);
        }
    }
}
