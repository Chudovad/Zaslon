using Kordon.Domain.Processes;

namespace Kordon.Domain.Programs;

public sealed record ProtectedProgram(string Id, string Name, IReadOnlyList<ProcessMatcher> Matchers)
{
    public bool Matches(ProcessInfo process) => Matchers.Any(matcher => matcher.Matches(process));

    /// <summary>Whether the firewall must restrict the executable of this process.</summary>
    public bool MatchesExecutable(ProcessInfo process) =>
        Matchers.Any(matcher => matcher.IdentifiesExecutable && matcher.Matches(process));
}
