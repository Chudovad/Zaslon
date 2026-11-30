namespace Kordon.Domain.Processes;

public sealed record ProcessInfo(ProcessIdentity Identity, int ParentPid, string Name, string? Path)
{
    public int Pid => Identity.Pid;
}
