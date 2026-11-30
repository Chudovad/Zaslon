namespace Zaslon.Domain.Programs;

public enum MatchKind
{
    /// <summary>Executable name; ".exe" is optional.</summary>
    ExecutableName,
    PathPart,
    CommandLinePart,
}
