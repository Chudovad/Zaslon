using System.Text.Json;

namespace Zaslon.App.ClaudeData;

/// <summary>
/// Keeps one archive of Claude data in the chosen folder and replaces it once a day.
/// Runs in the window app because the service works under another account and does not see the user's files.
/// Lives on the interface thread: only the export itself runs in the background.
/// </summary>
internal sealed class ClaudeBackup(string optionsPath, ClaudeExporter exporter)
{
    public const string FileName = "claude-backup.zip";

    public static readonly TimeSpan Period = TimeSpan.FromDays(1);

    private static readonly TimeSpan CheckPeriod = TimeSpan.FromMinutes(30);

    private readonly SemaphoreSlim _wake = new(0);

    public event Action? Changed;

    public BackupOptions Options { get; private set; } = BackupOptions.Default;

    public string ArchivePath => Path.Combine(Options.Folder, FileName);

    public bool IsRunning { get; private set; }

    public string? Error { get; private set; }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        Options = await LoadOptionsAsync(cancellationToken);
        Changed?.Invoke();
        while (!cancellationToken.IsCancellationRequested)
        {
            if (Options.IsEnabled && IsDue(DateTime.UtcNow))
            {
                await ExportAsync(cancellationToken);
            }

            await _wake.WaitAsync(CheckPeriod, cancellationToken);
        }
    }

    public async Task SaveOptionsAsync(BackupOptions options, CancellationToken cancellationToken)
    {
        Options = options;
        Error = null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(optionsPath)!);
            await File.WriteAllTextAsync(optionsPath, JsonSerializer.Serialize(options), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Error = $"Настройка не сохранена: {exception.Message}";
        }

        Changed?.Invoke();
        _wake.Release();
    }

    /// <summary>Writes a new archive next to the old one and then puts it in its place.</summary>
    public async Task ExportAsync(CancellationToken cancellationToken)
    {
        if (IsRunning)
        {
            return;
        }

        IsRunning = true;
        Error = null;
        Changed?.Invoke();
        var target = ArchivePath;
        var temporary = target + ".tmp";
        try
        {
            await Task.Run(() => Write(target, temporary, cancellationToken), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Error = exception.Message;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }

            IsRunning = false;
            Changed?.Invoke();
        }
    }

    internal bool IsDue(DateTime now) => !File.Exists(ArchivePath) || now - File.GetLastWriteTimeUtc(ArchivePath) >= Period;

    private void Write(string target, string temporary, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using (var stream = File.Create(temporary))
        {
            exporter.Export(stream, cancellationToken);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporary, target, overwrite: true);
    }

    private async Task<BackupOptions> LoadOptionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return File.Exists(optionsPath)
                ? JsonSerializer.Deserialize<BackupOptions>(await File.ReadAllTextAsync(optionsPath, cancellationToken)) ?? BackupOptions.Default
                : BackupOptions.Default;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return BackupOptions.Default;
        }
    }
}
