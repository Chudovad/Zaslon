using Zaslon.Application.Abstractions;
using Zaslon.Domain.Firewall;
using Zaslon.Domain.Programs;

namespace Zaslon.Application.Tests.Fakes;

internal sealed class FakeFirewall : IFirewall, IExecutableFinder
{
    public FirewallPolicy? Policy { get; private set; }

    public bool IsBroken { get; set; }

    public int Changes { get; private set; }

    public List<string> Installed { get; } = [];

    public void Apply(FirewallPolicy policy) => Change(policy);

    public void RemoveAll() => Change(null);

    public int CountRules() => Policy?.ExecutablePaths.Count ?? 0;

    public IReadOnlyList<string> Find(IReadOnlyList<ProtectedProgram> programs) => Installed;

    public bool Exists(string path) => true;

    private void Change(FirewallPolicy? policy)
    {
        if (IsBroken)
        {
            throw new InvalidOperationException("broken");
        }

        Policy = policy;
        Changes++;
    }
}
