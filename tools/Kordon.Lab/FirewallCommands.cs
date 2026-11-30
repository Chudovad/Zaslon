using Kordon.Domain.Firewall;
using Kordon.Infrastructure.Windows.Firewall;

namespace Kordon.Lab;

internal sealed class FirewallCommands
{
    private readonly WindowsFirewall _firewall = new();

    public void Block(TestAppLocator locator, IEnumerable<string> adapterIds)
    {
        _firewall.Apply(new FirewallPolicy([locator.ExecutablePath], [.. adapterIds.Select(id => Guid.Parse(id))]));
        PrintStatus();
    }

    public void Unblock()
    {
        _firewall.RemoveAll();
        PrintStatus();
    }

    public void PrintStatus() => Console.WriteLine($"rules={_firewall.CountRules()}");
}
