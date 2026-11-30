using Kordon.Domain.Network;
using Kordon.Domain.Programs;

namespace Kordon.Domain.Settings;

public sealed record KordonSettings
{
    /// <summary>Protection does not start until the user has confirmed the first-run setup.</summary>
    public bool IsConfirmed { get; init; }

    public IReadOnlyList<string> EnabledPresets { get; init; } = [];

    public IReadOnlyList<ProtectedProgram> CustomPrograms { get; init; } = [];

    /// <summary>Executable names that are never frozen, such as a VPN client.</summary>
    public IReadOnlyList<string> NeverFreeze { get; init; } = [];

    public IReadOnlyList<string> AllowedAddresses { get; init; } = [];

    public IReadOnlyList<string> AllowedCountries { get; init; } = [];

    /// <summary>Empty when the VPN works as a system proxy.</summary>
    public IReadOnlyList<SelectedAdapter> Adapters { get; init; } = [];

    public CheckMode CheckMode { get; init; } = CheckMode.Full;

    public int SafeIntervalSeconds { get; init; } = 5;

    public int UnsafeIntervalSeconds { get; init; } = 2;

    public IReadOnlyList<string> V4Services { get; init; } =
    [
        "https://www.cloudflare.com/cdn-cgi/trace",
        "https://api.country.is/",
        "https://api.ipify.org",
        "https://icanhazip.com",
        "https://checkip.amazonaws.com",
    ];

    public IReadOnlyList<string> V6Services { get; init; } =
    [
        "https://www.cloudflare.com/cdn-cgi/trace",
        "https://api6.ipify.org",
        "https://icanhazip.com",
    ];

    /// <summary>Hosts asked through /cdn-cgi/trace which address they see.</summary>
    public IReadOnlyList<string> ProtectedHosts { get; init; } =
        ["api.anthropic.com", "claude.ai", "chatgpt.com", "api.openai.com"];
}
