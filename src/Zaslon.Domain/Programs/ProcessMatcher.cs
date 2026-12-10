using Zaslon.Domain.Processes;

namespace Zaslon.Domain.Programs;

public sealed record ProcessMatcher(MatchKind Kind, string Pattern)
{
    public bool Matches(ProcessInfo process) => Kind switch
    {
        MatchKind.ExecutableName => IsNamed(process.Name),
        MatchKind.PathPart => IsPartOf(process.Path),
        MatchKind.CommandLinePart => IsPartOf(process.CommandLine),
        _ => false,
    };

    /// <summary>A command line identifies a process, not its executable: blocking node.exe would block every node.</summary>
    public bool MatchesExecutable(string path) => Kind switch
    {
        MatchKind.ExecutableName => IsNamed(ExecutableName.FromPath(path)),
        MatchKind.PathPart => IsPartOf(path),
        _ => false,
    };

    private bool IsNamed(string name) =>
        !string.IsNullOrWhiteSpace(Pattern) && ExecutableName.AreEqual(name, Pattern);

    private bool IsPartOf(string? text) =>
        !string.IsNullOrWhiteSpace(Pattern) && text is not null && text.Contains(Pattern, StringComparison.OrdinalIgnoreCase);
}
