namespace Zaslon.Domain.Programs;

public enum MatchKind
{
    /// <summary>Executable name; ".exe" is optional, so one pattern fits Windows and macOS.</summary>
    ExecutableName,
    PathPart,
    CommandLinePart,
}
