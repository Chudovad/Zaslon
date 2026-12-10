using Zaslon.Domain.Network;
using Zaslon.Infrastructure.Network;
using Zaslon.Infrastructure.Windows.Platform;

namespace Zaslon.Infrastructure.Windows.Network;

/// <summary>Reads the system proxy of the protected user from the registry.</summary>
internal sealed class UserProxyReader(ProtectedUser user)
{
    private const string InternetSettings = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    private const int FlagsOffset = 8;
    private const int AutoDetectFlag = 0x08;

    public SystemProxy Read()
    {
        using var key = user.OpenRegistry(InternetSettings);
        if (key is null)
        {
            return SystemProxy.Direct;
        }

        using var connections = key.OpenSubKey("Connections");
        return IsAutoDetected(connections?.GetValue("DefaultConnectionSettings") as byte[])
            ? SystemProxy.Unsupported
            : ProxyParser.Parse(
                isEnabled: key.GetValue("ProxyEnable") is 1,
                server: key.GetValue("ProxyServer") as string,
                script: key.GetValue("AutoConfigURL") as string);
    }

    private static bool IsAutoDetected(byte[]? settings) =>
        settings?.Length > FlagsOffset && (settings[FlagsOffset] & AutoDetectFlag) != 0;
}
