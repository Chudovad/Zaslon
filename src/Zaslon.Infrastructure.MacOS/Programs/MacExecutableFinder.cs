using Zaslon.Application.Abstractions;
using Zaslon.Domain.Programs;

namespace Zaslon.Infrastructure.MacOS.Programs;

/// <summary>Executables are looked for only to filter them, and there is no filter on macOS.</summary>
internal sealed class MacExecutableFinder : IExecutableFinder
{
    public IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs) => [];

    public bool Exists(string path) => File.Exists(path);
}
