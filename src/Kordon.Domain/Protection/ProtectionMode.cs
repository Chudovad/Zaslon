namespace Kordon.Domain.Protection;

public enum ProtectionMode
{
    /// <summary>The first-run setup has not been confirmed yet.</summary>
    NotConfigured,
    Active,
    Paused,

    /// <summary>The user chose "Exit": off until the app starts again or Windows restarts.</summary>
    Off,
}
