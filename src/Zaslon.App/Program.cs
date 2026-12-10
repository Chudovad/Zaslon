using System.Globalization;
using Avalonia;
using Zaslon.App.Services;

namespace Zaslon.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using var instance = SingleInstance.TryAcquire(AppProfile.Service.Name);
        if (instance is null)
        {
            SingleInstance.ShowRunning(AppProfile.Service.Name);
            return;
        }

        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("ru-RU");
        AppBuilder.Configure(() => new ZaslonApp(instance)).UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}
