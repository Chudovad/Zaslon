using Zaslon.Application.Abstractions;

namespace Zaslon.Service;

internal static class ServicePlatform
{
    public static IServicePlatform Create(ServiceOptions options) =>
#if WINDOWS
        new Infrastructure.Windows.WindowsServicePlatform(options.User, options.Address.Name);
#else
        throw new PlatformNotSupportedException("Zaslon пока не работает на этой системе.");
#endif
}
