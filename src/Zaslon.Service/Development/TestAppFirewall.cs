#if DEBUG
using Zaslon.Application.Abstractions;
using Zaslon.Domain.Firewall;

namespace Zaslon.Service.Development;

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
