using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Kordon.Domain.Network;

namespace Kordon.Infrastructure.Network;

/// <summary>Understands a bare address, JSON with "ip" and "country", and Cloudflare "key=value" traces.</summary>
internal static class ServiceAnswerParser
{
    private const int CountryCodeLength = 2;

    public static ServiceAnswer Parse(string service, string body, AddressFamily family)
    {
        var (address, country) = Read(body.Trim());
        return IPAddress.TryParse(address, out var parsed) && IsAccepted(parsed, family)
            ? new ServiceAnswer(service, parsed, NormalizeCountry(country))
            : Failed(service);
    }

    public static ServiceAnswer Failed(string service) => new(service, null, null);

    private static (string? Address, string? Country) Read(string body)
    {
        if (body.StartsWith('{'))
        {
            return ReadJson(body);
        }

        return body.Contains('=') ? ReadTrace(body) : (body, null);
    }

    private static (string?, string?) ReadJson(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return (GetText(document.RootElement, "ip"), GetText(document.RootElement, "country"));
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static string? GetText(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static (string?, string?) ReadTrace(string body)
    {
        var values = body.Split('\n')
            .Select(line => line.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .DistinctBy(parts => parts[0])
            .ToDictionary(parts => parts[0], parts => parts[1].Trim());
        return (values.GetValueOrDefault("ip"), values.GetValueOrDefault("loc"));
    }

    private static bool IsAccepted(IPAddress address, AddressFamily family) =>
        family == AddressFamily.Unspecified || address.AddressFamily == family;

    private static string? NormalizeCountry(string? country) =>
        country is { Length: CountryCodeLength } && country.All(char.IsAsciiLetter) ? country.ToUpperInvariant() : null;
}
