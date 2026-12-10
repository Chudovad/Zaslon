using Zaslon.Domain.Processes;
using Zaslon.Domain.Programs;

namespace Zaslon.Domain.Tests.Programs;

public sealed class ProgramPresetsTests
{
    [Theory]
    [InlineData("claude.exe", @"C:\Program Files\WindowsApps\Claude_6.1.0.0_x64__pzs8sxrjxfjjc\app\Claude.exe")]
    [InlineData("claude.exe", @"C:\Users\me\AppData\Local\Claude-Data\claude_x\claude-code\2.1.330\abc\claude.exe")]
    [InlineData("chrome-native-host.exe", @"C:\Program Files\WindowsApps\Claude_7.0.0.0_x64__pzs8sxrjxfjjc\app\resources\chrome-native-host.exe")]
    public void Claude_covers_every_version_and_bundled_program(string name, string path)
    {
        var process = Process(name, path);

        Assert.True(ProgramPresets.Claude.Matches(process));
        Assert.True(ProgramPresets.Claude.MatchesExecutable(path));
    }

    [Theory]
    [InlineData("Claude", "/Applications/Claude.app/Contents/MacOS/Claude")]
    [InlineData("Claude Helper (Renderer)", "/Applications/Claude.app/Contents/Frameworks/Claude Helper (Renderer).app/Contents/MacOS/Claude Helper (Renderer)")]
    [InlineData("claude", "/opt/homebrew/bin/claude")]
    [InlineData("2.1.330", "/Users/me/.local/share/claude/versions/2.1.330")]
    public void Claude_covers_macos_app_with_helpers_and_claude_code(string name, string path)
    {
        var process = Process(name, path);

        Assert.True(ProgramPresets.Claude.Matches(process));
        Assert.True(ProgramPresets.Claude.MatchesExecutable(path));
    }

    [Theory]
    [InlineData("Cursor Helper", "/Applications/Cursor.app/Contents/Frameworks/Cursor Helper.app/Contents/MacOS/Cursor Helper")]
    [InlineData("ChatGPT", "/Applications/ChatGPT.app/Contents/MacOS/ChatGPT")]
    public void Other_presets_cover_macos_bundles(string name, string path) =>
        Assert.Contains(ProgramPresets.All, preset => preset.Matches(Process(name, path)) && preset.MatchesExecutable(path));

    [Fact]
    public void Executable_name_is_taken_from_a_path_of_either_platform()
    {
        var matcher = new ProcessMatcher(MatchKind.ExecutableName, "claude.exe");

        Assert.True(matcher.MatchesExecutable(@"C:\Tools\claude.exe"));
        Assert.True(matcher.MatchesExecutable("/usr/local/bin/claude"));
    }

    [Fact]
    public void Claude_code_run_by_node_is_frozen_but_node_is_not_filtered()
    {
        var process = Process("node.exe", @"C:\nodejs\node.exe") with
        {
            CommandLine = @"node C:\npm\node_modules\@anthropic-ai\claude-code\cli.js",
        };

        Assert.True(ProgramPresets.Claude.Matches(process));
        Assert.False(ProgramPresets.Claude.MatchesExecutable(process.Path!));
    }

    [Theory]
    [InlineData("node.exe", @"C:\nodejs\node.exe")]
    [InlineData("claudette.exe", @"C:\claudette.exe")]
    public void Other_programs_are_not_matched(string name, string path) =>
        Assert.DoesNotContain(ProgramPresets.All, preset => preset.Matches(Process(name, path)));

    [Fact]
    public void Empty_pattern_matches_nothing() =>
        Assert.False(new ProcessMatcher(MatchKind.PathPart, " ").Matches(Process("a.exe", @"C:\a b\a.exe")));

    private static ProcessInfo Process(string name, string path) =>
        new(new ProcessIdentity(100, DateTimeOffset.UnixEpoch), 1, name, path);
}
