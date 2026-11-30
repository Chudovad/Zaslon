using Zaslon.Domain.Programs;

namespace Zaslon.Application.Abstractions;

public interface IExecutableFinder
{
    /// <summary>Lists executables in the install folders of programs.</summary>
    IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs);

    bool Exists(string path);
}
