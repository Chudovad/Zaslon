namespace Zaslon.Domain.Protection;

public enum ProtectionState
{
    /// <summary>The first check has not finished; programs are held frozen.</summary>
    Starting,
    Safe,
    Frozen,
}
