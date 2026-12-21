using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zaslon.App.ClaudeData;

namespace Zaslon.App.ViewModels;

/// <summary>Belongs to the app rather than to the service, so changes are applied at once.</summary>
internal sealed partial class ClaudeBackupViewModel : ObservableObject
{
    private readonly ClaudeBackup _backup;

    public ClaudeBackupViewModel(ClaudeBackup backup)
    {
        _backup = backup;
        backup.Changed += Update;
    }

    public bool IsEnabled
    {
        get => _backup.Options.IsEnabled;
        set => _ = _backup.SaveOptionsAsync(_backup.Options with { IsEnabled = value }, CancellationToken.None);
    }

    public string Folder => _backup.Options.Folder;

    public string State => Describe(_backup);

    public bool HasError => _backup.Error is not null;

    public Task ChooseFolderAsync(string folder) =>
        _backup.SaveOptionsAsync(_backup.Options with { Folder = folder }, CancellationToken.None);

    internal static string Describe(ClaudeBackup backup)
    {
        if (backup.IsRunning)
        {
            return "Сохраняется архив…";
        }

        if (backup.Error is { } error)
        {
            return $"Архив не сохранён: {error}";
        }

        var archive = new FileInfo(backup.ArchivePath);
        return archive.Exists
            ? string.Create(CultureInfo.CurrentCulture, $"Последний архив: {archive.LastWriteTime:dd.MM.yyyy HH:mm}, {archive.Length / 1024d / 1024:0} МБ")
            : "Архива пока нет.";
    }

    private bool CanExport() => !_backup.IsRunning;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private Task ExportAsync() => _backup.ExportAsync(CancellationToken.None);

    private void Update()
    {
        OnPropertyChanged(string.Empty);
        ExportCommand.NotifyCanExecuteChanged();
    }
}
