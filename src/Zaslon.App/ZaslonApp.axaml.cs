using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Zaslon.App.Services;

namespace Zaslon.App;

internal sealed class ZaslonApp(SingleInstance instance) : Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var session = new AppSession(desktop, new ServiceClient(AppProfile.PipeName), instance);
            session.Start(showWindow: !(desktop.Args ?? []).Contains(AppProfile.HiddenOption));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
