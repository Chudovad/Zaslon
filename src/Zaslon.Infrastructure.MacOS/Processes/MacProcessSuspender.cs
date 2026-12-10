using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Processes;

/// <summary>
/// Freezes with SIGSTOP and resumes with SIGCONT. Signals do not add up, unlike NtSuspendProcess.
/// Nothing holds a PID on macOS, so the process is checked before and after the signal.
/// </summary>
public sealed class MacProcessSuspender : IProcessSuspender
{
    public ProcessRunState GetState(ProcessIdentity identity) => ProcessStatus.ReadAlive(identity) switch
    {
        null => ProcessRunState.Gone,
        { IsStopped: true } => ProcessRunState.Suspended,
        _ => ProcessRunState.Running,
    };

    public bool TrySuspend(ProcessIdentity identity) => Signal(identity, LibSystem.SignalStop);

    public bool TryResume(ProcessIdentity identity) => Signal(identity, LibSystem.SignalContinue);

    /// <summary>If the PID went to another process right before the signal, that process is resumed at once.</summary>
    private static bool Signal(ProcessIdentity identity, int signal)
    {
        if (ProcessStatus.ReadAlive(identity) is null || LibSystem.Kill(identity.Pid, signal) != 0)
        {
            return false;
        }

        if (ProcessStatus.ReadAlive(identity) is not null)
        {
            return true;
        }

        if (signal == LibSystem.SignalStop)
        {
            LibSystem.Kill(identity.Pid, LibSystem.SignalContinue);
        }

        return false;
    }
}
