using Kordon.Domain.Processes;

namespace Kordon.Application.Abstractions;

/// <summary>Every operation verifies that the PID still belongs to the given process.</summary>
public interface IProcessSuspender
{
    ProcessRunState GetState(ProcessIdentity identity);

    bool TrySuspend(ProcessIdentity identity);

    bool TryResume(ProcessIdentity identity);
}
