#if DEBUG
using Kordon.Application.Abstractions;
using Kordon.Domain.Firewall;

namespace Kordon.Service.Development;

/// <inheritdoc cref="TestAppNames"/>
internal sealed class TestAppFirewall(IFirewall firewall) : IFirewall
{
    public void Apply(FirewallPolicy policy) => firewall.Apply(policy with
    {
        ExecutablePaths = [.. policy.ExecutablePaths.Where(path => TestAppNames.Contains(Path.GetFileName(path)))],
    });

    public void RemoveAll() => firewall.RemoveAll();

    public int CountRules() => firewall.CountRules();
}
#endif
