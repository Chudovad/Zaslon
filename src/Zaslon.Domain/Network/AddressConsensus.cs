using System.Net;

namespace Zaslon.Domain.Network;

/// <summary>The external address several services agree on.</summary>
public sealed record AddressConsensus(ConsensusStatus Status, IPAddress? Address, string? Country)
{
    public const int RequiredVotes = 2;

    public static AddressConsensus None { get; } = new(ConsensusStatus.NoAnswer, null, null);

    public static AddressConsensus From(IEnumerable<ServiceAnswer> answers)
    {
        var answered = answers.Where(answer => answer.Address is not null).ToList();
        var addresses = answered.Select(answer => answer.Address).Distinct().ToList();

        return addresses switch
        {
            [] => None,
            [var address] when answered.Count >= RequiredVotes =>
                new AddressConsensus(ConsensusStatus.Confirmed, address, AgreeOnCountry(answered)),
            [var address] => new AddressConsensus(ConsensusStatus.Unconfirmed, address, null),
            _ => new AddressConsensus(ConsensusStatus.Conflict, addresses[0], null),
        };
    }

    /// <summary>Geolocation databases often disagree, so a disputed country is simply unknown.</summary>
    private static string? AgreeOnCountry(IEnumerable<ServiceAnswer> answers)
    {
        var votes = answers.Select(answer => answer.Country).OfType<string>().ToList();
        return votes.Count >= RequiredVotes && votes.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1
            ? votes[0].ToUpperInvariant()
            : null;
    }
}
