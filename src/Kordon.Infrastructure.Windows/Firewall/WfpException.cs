namespace Kordon.Infrastructure.Windows.Firewall;

public sealed class WfpException(string operation, uint errorCode)
    : Exception($"{operation} failed with code 0x{errorCode:X8}.")
{
    public uint ErrorCode { get; } = errorCode;
}
