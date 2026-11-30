using Kordon.Domain.Processes;

namespace Kordon.Domain.Programs;

public sealed record ProtectedProgram(string Id, string Name, IReadOnlyList<ProcessMatcher> Matchers)
{
    public IReadOnlyList<InstallFolder> InstallFolders { get; init; } = [];

    public bool Matches(ProcessInfo process) => Matchers.Any(matcher => matcher.Matches(process));

    /// <summary>Whether the firewall must restrict this executable.</summary>
    public bool MatchesExecutable(string path) => Matchers.Any(matcher => matcher.MatchesExecutable(path));
}
