using Zaslon.Application.Abstractions;
using Zaslon.Domain.Firewall;

namespace Zaslon.Infrastructure.MacOS.Firewall;

/// <summary>
/// macOS lets only a signed network extension filter traffic of programs, so protection rests on freezing alone.
/// Every policy is accepted, so the rest of protection works as if the rules were in place.
/// </summary>
internal sealed class NoFirewall : IFirewall
{
    public void Apply(FirewallPolicy policy)
    {
    }

    public void RemoveAll()
    {
    }

    public int CountRules() => 0;
}
