using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Views;

internal sealed partial class MainWindow : Window
{
    private bool _isClosingForGood;

    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
        Title = AppProfile.Name;
    }

    public void ShowInFront()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    public void CloseForGood()
    {
        _isClosingForGood = true;
        Close();
    }

    /// <summary>Closing hides the window: protection goes on and the tray icon stays.</summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (!_isClosingForGood && e.CloseReason is not (WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown))
        {
            e.Cancel = true;
            Hide();
        }
    }
}
