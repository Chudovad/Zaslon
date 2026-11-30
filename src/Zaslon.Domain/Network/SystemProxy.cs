namespace Zaslon.Domain.Network;

/// <summary>System proxy of the protected user. No address means direct connections.</summary>
/// <param name="IsUnsupported">A script or automatic detection is configured; checks cannot follow it.</param>
public sealed record SystemProxy(Uri? Address, bool IsUnsupported)
{
    public static SystemProxy Direct { get; } = new(null, false);

    public static SystemProxy Unsupported { get; } = new(null, true);
}
