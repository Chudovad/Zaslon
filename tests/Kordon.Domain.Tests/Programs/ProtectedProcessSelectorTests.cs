using Kordon.Domain.Processes;
using Kordon.Domain.Programs;

namespace Kordon.Domain.Tests.Programs;

public sealed class ProtectedProcessSelectorTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly ProtectedProcessSelector _selector = CreateSelector();

    [Fact]
    public void Selects_the_whole_tree_under_any_name() =>
        AssertSelected([Process(10, 1, "app.exe"), Process(11, 10, "node.exe"), Process(12, 11, "git.exe"), Process(20, 1, "git.exe")], 10, 11, 12);

    [Fact]
    public void Process_older_than_its_parent_is_not_a_child() =>
        AssertSelected([Process(10, 1, "app.exe", seconds: 60), Process(11, 10, "old.exe", seconds: 0)], 10);

    [Fact]
    public void Descendant_stays_selected_after_its_parent_exits()
    {
        var child = Process(11, 10, "node.exe");
        AssertSelected([Process(10, 1, "app.exe"), child], 10, 11);
        AssertSelected([child, Process(12, 11, "git.exe")], 11, 12);
    }

    [Fact]
    public void Reused_pid_of_a_known_process_is_not_selected()
    {
        AssertSelected([Process(10, 1, "app.exe"), Process(11, 10, "node.exe")], 10, 11);
        AssertSelected([Process(11, 1, "other.exe", seconds: 60)]);
    }

    [Fact]
    public void Remembered_process_is_selected_without_its_parent()
    {
        var orphan = Process(11, 10, "node.exe");
        _selector.Remember([orphan.Identity]);

        AssertSelected([orphan], 11);
    }

    [Theory]
    [InlineData("explorer.exe")]
    [InlineData("Kordon.Service.exe")]
    [InlineData("cowork-svc.exe")]
    [InlineData("my-vpn.exe")]
    public void Exempt_process_is_skipped_with_its_descendants(string name) =>
        AssertSelected([Process(10, 1, "app.exe"), Process(11, 10, name), Process(12, 11, "child.exe")], 10);

    [Fact]
    public void Exemption_wins_over_a_rule()
    {
        var program = new ProtectedProgram("x", "X", [new ProcessMatcher(MatchKind.ExecutableName, "explorer")]);
        var selector = new ProtectedProcessSelector([program], new FreezeExemptions([]));

        Assert.Empty(selector.Select([Process(10, 1, "explorer.exe"), Process(4, 0, "System")]));
    }

    [Fact]
    public void Cycle_of_parents_is_harmless() =>
        AssertSelected([Process(10, 11, "app.exe"), Process(11, 10, "app.exe")], 10, 11);

    private static ProtectedProcessSelector CreateSelector() =>
        new(
            [new ProtectedProgram("app", "App", [new ProcessMatcher(MatchKind.ExecutableName, "app")])],
            new FreezeExemptions(["My-VPN.exe"]));

    private void AssertSelected(ProcessInfo[] processes, params int[] expectedPids) =>
        Assert.Equal(expectedPids, _selector.Select(processes).Select(process => process.Pid).Order());

    private static ProcessInfo Process(int pid, int parentPid, string name, int seconds = 10) =>
        new(new ProcessIdentity(pid, Start.AddSeconds(seconds)), parentPid, name, null);
}
