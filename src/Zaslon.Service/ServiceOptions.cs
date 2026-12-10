using Zaslon.Contracts;

namespace Zaslon.Service;

/// <summary>Where the service keeps its data, how windows reach it and whom it serves.</summary>
/// <param name="User">
/// Passed by the installer: the service runs under another account. A SID on Windows, a uid on macOS.
/// Null means the current user.
/// </param>
internal sealed record ServiceOptions(string DataFolder, ServiceAddress Address, string? User)
{
    private const string UserOption = "--user";

#if DEBUG
    private const string FolderName = "Zaslon.Dev";

    private static readonly ServiceAddress Service = ServiceAddress.Development;

    private static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName);
#else
    private const string FolderName = "Zaslon";

    private static readonly ServiceAddress Service = ServiceAddress.Installed;

    /// <summary>On macOS the common data folder of .NET is /usr/share, which is not for data.</summary>
    private static string Folder => OperatingSystem.IsMacOS()
        ? Path.Combine("/Library/Application Support", FolderName)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), FolderName);
#endif

    public string SettingsPath => Path.Combine(DataFolder, "settings.json");

    public string RuntimePath => Path.Combine(DataFolder, "runtime.json");

    public string FreezeJournalPath => Path.Combine(DataFolder, "frozen.json");

    public string EventJournalPath => Path.Combine(DataFolder, "journal.jsonl");

    public static ServiceOptions Parse(string[] args)
    {
        var index = Array.IndexOf(args, UserOption);
        var user = index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        return new ServiceOptions(Folder, Service, user);
    }
}
