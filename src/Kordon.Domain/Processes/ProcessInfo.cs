namespace Kordon.Domain.Processes;

public sealed record ProcessInfo(ProcessIdentity Identity, int ParentPid, string Name, string? Path)
{
    public int Pid => Identity.Pid;

    /// <summary>Null when it was not requested or could not be read.</summary>
    public string? CommandLine { get; init; }
}
