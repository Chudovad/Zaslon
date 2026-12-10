using Zaslon.Application.Abstractions;

namespace Zaslon.Service;

internal static class ServicePlatform
{
#if WINDOWS
    public static IServicePlatform Create(ServiceOptions options) =>
        new Infrastructure.Windows.WindowsServicePlatform(options.User, options.Address.Name);
#else
    public static IServicePlatform Create(ServiceOptions options) => OperatingSystem.IsMacOS()
        ? new Infrastructure.MacOS.MacServicePlatform(options.User, options.Address.Name, options.Address.SocketPath)
        : throw new PlatformNotSupportedException("Zaslon пока не работает на этой системе.");
#endif
}
