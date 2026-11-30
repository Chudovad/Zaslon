using Kordon.App.ViewModels;
using Kordon.Domain.Programs;

namespace Kordon.App.Tests;

public sealed class CustomProgramsTests
{
    private readonly CustomProgramsViewModel _programs = new();

    [Fact]
    public void Rules_with_one_name_make_one_program()
    {
        Add("App", MatchKind.ExecutableName, "app.exe");
        Add("app", MatchKind.PathPart, @"\Programs\App\");

        Assert.Equal(2, Assert.Single(_programs.Programs).Matchers.Count);
    }

    [Theory]
    [InlineData("", MatchKind.ExecutableName, "app.exe")]
    [InlineData("App", MatchKind.ExecutableName, "")]
    [InlineData("App", MatchKind.ExecutableName, @"C:\app.exe")]
    [InlineData("App", MatchKind.PathPart, @"\")]
    [InlineData("App", MatchKind.CommandLinePart, "exe")]
    public void Dangerous_or_incomplete_rule_is_rejected(string name, MatchKind kind, string pattern)
    {
        Add(name, kind, pattern);

        Assert.NotNull(_programs.Error);
        Assert.Empty(_programs.Items);
    }

    private void Add(string name, MatchKind kind, string pattern)
    {
        _programs.NewName = name;
        _programs.NewKind = MatchKindOption.Get(kind);
        _programs.NewPattern = pattern;
        _programs.AddCommand.Execute(null);
    }
}
