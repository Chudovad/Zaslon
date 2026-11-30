namespace Zaslon.Infrastructure.Windows.Firewall;

internal static class WfpError
{
    public const uint FilterNotFound = 0x80320003;
    public const uint ProviderNotFound = 0x80320005;
    public const uint SubLayerNotFound = 0x80320007;

    private const uint Success = 0;

    public static void ThrowIfFailed(uint result, string operation, params ReadOnlySpan<uint> ignored)
    {
        if (result != Success && !ignored.Contains(result))
        {
            throw new WfpException(operation, result);
        }
    }
}
