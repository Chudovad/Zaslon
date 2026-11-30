using Zaslon.Domain.Processes;

namespace Zaslon.Application.Abstractions;

public interface IProcessCatalog
{
    /// <summary>Lists running processes. Processes whose start time is unreadable are omitted.</summary>
    IReadOnlyList<ProcessInfo> List();
}
