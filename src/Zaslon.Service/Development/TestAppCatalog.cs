#if DEBUG
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;

namespace Zaslon.Service.Development;

/// <inheritdoc cref="TestAppNames"/>
internal sealed class TestAppCatalog(IProcessCatalog catalog) : IProcessCatalog
{
    public IReadOnlyList<ProcessInfo> List() => [.. catalog.List().Where(process => TestAppNames.Contains(process.Name))];
}
#endif
