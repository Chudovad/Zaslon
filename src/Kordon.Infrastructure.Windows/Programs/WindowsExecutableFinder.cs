using Kordon.Application.Abstractions;
using Kordon.Domain.Programs;
using Kordon.Infrastructure.Windows.Platform;

namespace Kordon.Infrastructure.Windows.Programs;

public sealed class WindowsExecutableFinder(ProtectedUser user) : IExecutableFinder
{
    private const int MaximumDepth = 8;

    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = true,
        MaxRecursionDepth = MaximumDepth,
        IgnoreInaccessible = true,
    };

    private readonly InstallFolders _folders = new(user);

    public IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs) =>
    [
        .. programs.SelectMany(program => program.InstallFolders)
            .SelectMany(FindExecutables)
            .Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    public bool Exists(string path) => File.Exists(path);

    /// <summary>A folder may disappear while it is being read, for example during an update.</summary>
    private IEnumerable<string> FindExecutables(InstallFolder folder)
    {
        try
        {
            return [.. _folders.FindExisting(folder).SelectMany(path => Directory.EnumerateFiles(path, "*.exe", Options))];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
