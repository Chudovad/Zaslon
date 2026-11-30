using Zaslon.Domain.Firewall;

namespace Zaslon.Application.Abstractions;

/// <summary>Rules survive the end of the process and a reboot until they are removed.</summary>
public interface IFirewall
{
    /// <summary>Atomically replaces all rules of Zaslon.</summary>
    void Apply(FirewallPolicy policy);

    /// <summary>Removes everything Zaslon has ever added. Safe to call when there is nothing to remove.</summary>
    void RemoveAll();

    int CountRules();
}
