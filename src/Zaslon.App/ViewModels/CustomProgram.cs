using Zaslon.Domain.Programs;

namespace Zaslon.App.ViewModels;

internal static class CustomProgram
{
    public static ProtectedProgram Create(string name, ProcessMatcher matcher) =>
        new(Guid.NewGuid().ToString("N"), name, [matcher]);

    public static ProtectedProgram FromExecutable(string fileName) =>
        Create(Path.GetFileNameWithoutExtension(fileName), new ProcessMatcher(MatchKind.ExecutableName, fileName));
}
