#if DEBUG
using Kordon.Application.Abstractions;
using Kordon.Domain.Programs;

namespace Kordon.Service.Development;

/// <inheritdoc cref="TestAppNames"/>
internal sealed class TestAppFinder : IExecutableFinder
{
    public IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs) => [];

    public bool Exists(string path) => File.Exists(path);
}
#endif
