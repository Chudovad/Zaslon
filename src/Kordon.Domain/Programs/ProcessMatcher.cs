using Kordon.Domain.Processes;

namespace Kordon.Domain.Programs;

public sealed record ProcessMatcher(MatchKind Kind, string Pattern)
{
    /// <summary>A command line identifies a process, not its executable: blocking node.exe would block every node.</summary>
    public bool IdentifiesExecutable => Kind != MatchKind.CommandLinePart;

    public bool Matches(ProcessInfo process)
    {
        if (string.IsNullOrWhiteSpace(Pattern))
        {
            return false;
        }

        return Kind switch
        {
            MatchKind.ExecutableName => ExecutableName.AreEqual(process.Name, Pattern),
            MatchKind.PathPart => ContainsPattern(process.Path),
            MatchKind.CommandLinePart => ContainsPattern(process.CommandLine),
            _ => false,
        };
    }

    private bool ContainsPattern(string? text) =>
        text is not null && text.Contains(Pattern, StringComparison.OrdinalIgnoreCase);
}
