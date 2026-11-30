using Zaslon.Domain.Network;
using Zaslon.Domain.Programs;
using Zaslon.Domain.Protection;

namespace Zaslon.Domain.Settings;

public static class ZaslonSettingsExtensions
{
    private const int MinimumIntervalSeconds = 1;
    private const int MaximumIntervalSeconds = 60;

    public static IReadOnlyList<ProtectedProgram> GetPrograms(this ZaslonSettings settings) =>
        [.. ProgramPresets.All.Where(preset => settings.EnabledPresets.Contains(preset.Id)), .. settings.CustomPrograms];

    public static FreezeExemptions GetExemptions(this ZaslonSettings settings) => new(settings.NeverFreeze);

    public static NetworkPolicy GetNetworkPolicy(this ZaslonSettings settings) =>
        new(settings.GetAllowList(), settings.CheckMode, settings.ProtectedHosts.Count > 0);

    public static CheckIntervals GetIntervals(this ZaslonSettings settings) =>
        new(TimeSpan.FromSeconds(settings.SafeIntervalSeconds), TimeSpan.FromSeconds(settings.UnsafeIntervalSeconds));

    /// <summary>Drops invalid entries, so that stored settings are always usable.</summary>
    public static ZaslonSettings Normalize(this ZaslonSettings settings) => settings with
    {
        AllowedAddresses = [.. ParseRanges(settings.AllowedAddresses).Select(range => range.ToString()).Distinct()],
        AllowedCountries = [.. Clean(settings.AllowedCountries).Select(country => country.ToUpperInvariant()).Where(country => country.Length == 2).Distinct()],
        NeverFreeze = Clean(settings.NeverFreeze),
        V4Services = CleanUrls(settings.V4Services),
        V6Services = CleanUrls(settings.V6Services),
        ProtectedHosts = [.. Clean(settings.ProtectedHosts).Where(host => Uri.CheckHostName(host) == UriHostNameType.Dns)],
        SafeIntervalSeconds = ClampInterval(settings.SafeIntervalSeconds),
        UnsafeIntervalSeconds = ClampInterval(settings.UnsafeIntervalSeconds),
    };

    private static AllowList GetAllowList(this ZaslonSettings settings) =>
        new([.. ParseRanges(settings.AllowedAddresses)], settings.AllowedCountries);

    private static IEnumerable<AddressRange> ParseRanges(IEnumerable<string> texts)
    {
        foreach (var text in texts)
        {
            if (AddressRange.TryParse(text, out var range))
            {
                yield return range;
            }
        }
    }

    private static string[] CleanUrls(IEnumerable<string> urls) =>
        [.. Clean(urls).Where(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)];

    private static string[] Clean(IEnumerable<string> texts) =>
        [.. texts.Select(text => text.Trim()).Where(text => text.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static int ClampInterval(int seconds) => Math.Clamp(seconds, MinimumIntervalSeconds, MaximumIntervalSeconds);
}
