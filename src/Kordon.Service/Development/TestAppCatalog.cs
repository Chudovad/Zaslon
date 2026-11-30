#if DEBUG
using Kordon.Application.Abstractions;
using Kordon.Domain.Processes;

namespace Kordon.Service.Development;

/// <inheritdoc cref="TestAppNames"/>
internal sealed class TestAppCatalog(IProcessCatalog catalog) : IProcessCatalog
{
    public IReadOnlyList<ProcessInfo> List() => [.. catalog.List().Where(process => TestAppNames.Contains(process.Name))];
}
#endif
