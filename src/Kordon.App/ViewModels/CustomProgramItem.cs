using System.Windows.Input;
using Kordon.Domain.Programs;

namespace Kordon.App.ViewModels;

internal sealed record CustomProgramItem(ProtectedProgram Program, ICommand RemoveCommand)
{
    public string Rules { get; } = string.Join('\n', Program.Matchers.Select(Describe));

    private static string Describe(ProcessMatcher matcher) => $"{MatchKindOption.Get(matcher.Kind).Name}: {matcher.Pattern}";
}
