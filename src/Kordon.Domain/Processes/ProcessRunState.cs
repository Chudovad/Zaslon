namespace Kordon.Domain.Processes;

public enum ProcessRunState
{
    /// <summary>The process has exited, or its PID now belongs to another process.</summary>
    Gone,
    Running,
    Suspended,
}
