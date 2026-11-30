namespace Kordon.Infrastructure.Windows.Firewall;

/// <summary>Permanent identifiers of Kordon objects. Changing them would orphan filters of installed versions.</summary>
internal static class WfpKeys
{
#if DEBUG
    /// <summary>A debug build must not touch rules of the installed service.</summary>
    public static readonly Guid Provider = new("6f0b5a0e-5c1d-4c5e-9a57-2b7f3f6d1cd1");
    public static readonly Guid SubLayer = new("6f0b5a0e-5c1d-4c5e-9a57-2b7f3f6d1cd2");
#else
    public static readonly Guid Provider = new("6f0b5a0e-5c1d-4c5e-9a57-2b7f3f6d1c01");
    public static readonly Guid SubLayer = new("6f0b5a0e-5c1d-4c5e-9a57-2b7f3f6d1c02");
#endif
}
