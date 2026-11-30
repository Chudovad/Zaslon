using Kordon.Domain.Programs;

namespace Kordon.Application.Abstractions;

public interface IExecutableFinder
{
    /// <summary>Lists executables in the install folders of programs.</summary>
    IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs);

    bool Exists(string path);
}
