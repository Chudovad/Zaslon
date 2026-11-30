using Zaslon.Domain.Programs;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Infrastructure.Windows.Programs;

/// <summary>Turns install folders of programs into paths on this computer.</summary>
internal sealed class InstallFolders(ProtectedUser user)
{
    public IEnumerable<string> FindExisting(InstallFolder folder)
    {
        var parent = GetParent(folder);
        return parent is not null && Directory.Exists(parent)
            ? Directory.EnumerateDirectories(parent, folder.NamePattern)
            : [];
    }

    /// <summary>The folder where new versions appear, or null if it does not exist.</summary>
    public string? GetParent(InstallFolder folder)
    {
        var root = folder.Root switch
        {
            InstallRoot.ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            _ => user.GetLocalAppData(),
        };
        return root is null ? null : Path.Combine(root, folder.Parent);
    }
}
