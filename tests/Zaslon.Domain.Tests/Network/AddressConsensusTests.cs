using System.Net;
using Zaslon.Domain.Network;

namespace Zaslon.Domain.Tests.Network;

public sealed class AddressConsensusTests
{
    [Fact]
    public void Silence_means_no_answer() =>
        Assert.Equal(ConsensusStatus.NoAnswer, AddressConsensus.From([Answer(null), Answer(null)]).Status);

    [Fact]
    public void Single_answer_is_not_confirmed() =>
        Assert.Equal(ConsensusStatus.Unconfirmed, AddressConsensus.From([Answer("203.0.113.1"), Answer(null)]).Status);

    [Fact]
    public void Two_matching_answers_confirm_the_address()
    {
        var consensus = AddressConsensus.From([Answer("203.0.113.1", "de"), Answer("203.0.113.1", "DE"), Answer(null)]);

        Assert.Equal(ConsensusStatus.Confirmed, consensus.Status);
        Assert.Equal(IPAddress.Parse("203.0.113.1"), consensus.Address);
        Assert.Equal("DE", consensus.Country);
    }

    [Fact]
    public void Any_different_address_is_a_conflict() =>
        Assert.Equal(
            ConsensusStatus.Conflict,
            AddressConsensus.From([Answer("203.0.113.1"), Answer("203.0.113.1"), Answer("198.51.100.9")]).Status);

    [Theory]
    [InlineData("DE", "NL")]
    [InlineData("DE", null)]
    public void Disputed_or_single_country_is_unknown(string first, string? second)
    {
        var consensus = AddressConsensus.From([Answer("203.0.113.1", first), Answer("203.0.113.1", second)]);

        Assert.Equal(ConsensusStatus.Confirmed, consensus.Status);
        Assert.Null(consensus.Country);
    }

    private static ServiceAnswer Answer(string? address, string? country = null) =>
        new("service", address is null ? null : IPAddress.Parse(address), country);
}
