using Zaslon.App.ViewModels;
using Zaslon.Domain.Programs;

namespace Zaslon.App.Tests;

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

    [Fact]
    public void Chosen_executable_is_matched_by_name()
    {
        _programs.SuggestFile("app.exe");

        Assert.Equal(("app", MatchKind.ExecutableName, "app.exe"), (_programs.NewName, _programs.NewKind.Kind, _programs.NewPattern));
    }

    [Fact]
    public void Chosen_macos_application_is_matched_by_its_folder()
    {
        _programs.SuggestFile("Claude.app");

        Assert.Equal(("Claude", MatchKind.PathPart, "/Claude.app/"), (_programs.NewName, _programs.NewKind.Kind, _programs.NewPattern));
    }

    private void Add(string name, MatchKind kind, string pattern)
    {
        _programs.NewName = name;
        _programs.NewKind = MatchKindOption.Get(kind);
        _programs.NewPattern = pattern;
        _programs.AddCommand.Execute(null);
    }
}
