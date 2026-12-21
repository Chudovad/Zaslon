using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Zaslon.App.ViewModels;

namespace Zaslon.App.Views;

internal sealed partial class SettingsView : UserControl
{
    public SettingsView() => AvaloniaXamlLoader.Load(this);

    /// <summary>The folder dialog needs the window, so it is opened here rather than in the view model.</summary>
    private async void OnChooseBackupFolder(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } window || DataContext is not SettingsViewModel settings)
        {
            return;
        }

        var folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Папка для архива Claude",
        });
        if (folders is [var folder] && folder.TryGetLocalPath() is { } path)
        {
            await settings.ClaudeBackup.ChooseFolderAsync(path);
        }
    }
}
