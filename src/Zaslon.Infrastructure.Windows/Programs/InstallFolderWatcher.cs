using Zaslon.Domain.Programs;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Infrastructure.Windows.Programs;

/// <summary>Tells that an executable has appeared where preset programs are installed.</summary>
internal sealed class InstallFolderWatcher : IDisposable
{
    private readonly List<FileSystemWatcher> _watchers = [];

    public InstallFolderWatcher(ProtectedUser user)
    {
        var folders = new InstallFolders(user);
        var paths = ProgramPresets.All
            .SelectMany(preset => preset.InstallFolders)
            .Where(folder => folder.Parent.Length > 0)
            .Select(folders.GetParent)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths.Where(Directory.Exists))
        {
            TryWatch(path);
        }
    }

    public event Action? Changed;

    public void Dispose() => _watchers.ForEach(watcher => watcher.Dispose());

    /// <summary>Watching is only a speed-up: folders are also scanned from time to time.</summary>
    private void TryWatch(string path)
    {
        try
        {
            var watcher = new FileSystemWatcher(path, "*.exe") { IncludeSubdirectories = true };
            watcher.Created += (_, _) => Changed?.Invoke();
            watcher.Renamed += (_, _) => Changed?.Invoke();
            watcher.EnableRaisingEvents = true;
            _watchers.Add(watcher);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
        }
    }
}
