namespace Zaslon.Domain.Processes;

/// <summary>Windows reuses PIDs, so a process is identified by its PID together with its start time.</summary>
public sealed record ProcessIdentity(int Pid, DateTimeOffset StartedAt);
