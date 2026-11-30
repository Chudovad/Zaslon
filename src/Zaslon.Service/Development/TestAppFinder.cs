#if DEBUG
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Programs;

namespace Zaslon.Service.Development;

/// <inheritdoc cref="TestAppNames"/>
internal sealed class TestAppFinder : IExecutableFinder
{
    public IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs) => [];

    public bool Exists(string path) => File.Exists(path);
}
#endif
