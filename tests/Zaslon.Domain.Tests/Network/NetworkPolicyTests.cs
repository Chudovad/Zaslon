using System.Net;
using Zaslon.Domain.Network;

namespace Zaslon.Domain.Tests.Network;

public sealed class NetworkPolicyTests
{
    private static readonly AllowList AllowList = new([AddressRange.Parse("203.0.113.0/24"), AddressRange.Parse("2001:db8::/32")], []);
    private static readonly AddressConsensus Allowed = Confirmed("203.0.113.1");
    private static readonly AddressConsensus Forbidden = Confirmed("198.51.100.1");
    private static readonly NetworkObservation Good = new() { V4 = Allowed, Services = [Service("203.0.113.1")] };

    [Fact]
    public void Allowed_address_and_service_are_safe() => AssertProblem(NetworkProblem.None, Good);

    [Fact]
    public void No_answer_over_both_families_is_offline() =>
        AssertProblem(NetworkProblem.Offline, Good with { V4 = AddressConsensus.None });

    [Fact]
    public void Forbidden_address_is_a_problem() =>
        AssertProblem(NetworkProblem.AddressNotAllowed, Good with { V4 = Forbidden });

    [Theory]
    [InlineData(ConsensusStatus.Unconfirmed)]
    [InlineData(ConsensusStatus.Conflict)]
    public void Unconfirmed_address_is_a_problem_even_if_allowed(ConsensusStatus status)
    {
        AssertProblem(NetworkProblem.AddressUnconfirmed, Good with { V4 = Allowed with { Status = status } });
        AssertProblem(NetworkProblem.AddressUnconfirmed, Good with { V6 = Confirmed("2001:db8::1") with { Status = status } });
    }

    [Fact]
    public void Forbidden_ipv6_is_a_leak() =>
        AssertProblem(NetworkProblem.Ipv6NotAllowed, Good with { V6 = Confirmed("2a00::1") });

    [Fact]
    public void Allowed_ipv6_is_safe() => AssertProblem(NetworkProblem.None, Good with { V6 = Confirmed("2001:db8::1") });

    [Fact]
    public void One_service_seeing_a_forbidden_address_is_enough() =>
        AssertProblem(
            NetworkProblem.ServiceAddressNotAllowed,
            Good with { Services = [Service("203.0.113.1"), Service("198.51.100.1")] });

    [Fact]
    public void Silent_service_does_not_matter_while_others_answer() =>
        AssertProblem(NetworkProblem.None, Good with { Services = [Service("203.0.113.1"), Service(null)] });

    [Fact]
    public void All_services_silent_is_a_problem() =>
        AssertProblem(NetworkProblem.ServicesSilent, Good with { Services = [Service(null), Service(null)] });

    [Fact]
    public void Services_are_optional_in_full_mode() =>
        Assert.Equal(
            NetworkProblem.None,
            new NetworkPolicy(AllowList, CheckMode.Full, hasServices: false).Evaluate(Good with { Services = [] }));

    [Fact]
    public void Missing_adapter_and_unsupported_proxy_are_problems_in_any_mode()
    {
        foreach (var mode in Enum.GetValues<CheckMode>())
        {
            AssertProblem(NetworkProblem.AdapterMissing, Good with { IsAdapterMissing = true }, mode);
            AssertProblem(NetworkProblem.ProxyUnsupported, Good with { IsProxyUnsupported = true }, mode);
        }
    }

    [Fact]
    public void Services_only_mode_ignores_external_address()
    {
        AssertProblem(NetworkProblem.None, Good with { V4 = Forbidden }, CheckMode.ServicesOnly);
        AssertProblem(
            NetworkProblem.ServiceAddressNotAllowed,
            Good with { Services = [Service("198.51.100.1")] },
            CheckMode.ServicesOnly);
    }

    [Fact]
    public void Services_only_mode_without_services_is_never_safe() =>
        Assert.Equal(
            NetworkProblem.ServicesSilent,
            new NetworkPolicy(AllowList, CheckMode.ServicesOnly, hasServices: false).Evaluate(Good with { Services = [] }));

    private static void AssertProblem(
        NetworkProblem expected, NetworkObservation observation, CheckMode mode = CheckMode.Full) =>
        Assert.Equal(expected, new NetworkPolicy(AllowList, mode, hasServices: true).Evaluate(observation));

    private static AddressConsensus Confirmed(string address) =>
        new(ConsensusStatus.Confirmed, IPAddress.Parse(address), null);

    private static ServiceAnswer Service(string? address) =>
        new("service", address is null ? null : IPAddress.Parse(address), null);
}
