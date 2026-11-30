using System.Security.Principal;
using Zaslon.Contracts;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Service;

/// <summary>Where the service keeps its data and whom it serves.</summary>
internal sealed record ServiceOptions(string DataFolder, string PipeName, ProtectedUser User)
{
    private const string UserOption = "--user";

#if DEBUG
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Zaslon.Dev");

    private const string Pipe = ZaslonPipe.DevelopmentName;
#else
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Zaslon");

    private const string Pipe = ZaslonPipe.ServiceName;
#endif

    public string SettingsPath => Path.Combine(DataFolder, "settings.json");

    public string RuntimePath => Path.Combine(DataFolder, "runtime.json");

    public string FreezeJournalPath => Path.Combine(DataFolder, "frozen.json");

    public string EventJournalPath => Path.Combine(DataFolder, "journal.jsonl");

    /// <summary>The installer passes the SID of the user: the service runs under another account.</summary>
    public static ServiceOptions Parse(string[] args)
    {
        var index = Array.IndexOf(args, UserOption);
        var user = index >= 0 && index + 1 < args.Length
            ? new ProtectedUser(new SecurityIdentifier(args[index + 1]))
            : ProtectedUser.Current();
        return new ServiceOptions(Folder, Pipe, user);
    }
}
