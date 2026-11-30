using Kordon.Domain.Firewall;

namespace Kordon.Application.Abstractions;

/// <summary>Rules survive the end of the process and a reboot until they are removed.</summary>
public interface IFirewall
{
    /// <summary>Atomically replaces all rules of Kordon.</summary>
    void Apply(FirewallPolicy policy);

    /// <summary>Removes everything Kordon has ever added. Safe to call when there is nothing to remove.</summary>
    void RemoveAll();

    int CountRules();
}
