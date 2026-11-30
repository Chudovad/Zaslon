using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Notifications;

internal sealed partial class NotificationWindow : Window
{
    private const int ScreenMargin = 16;

    public NotificationWindow() => AvaloniaXamlLoader.Load(this);

    public event Action? Pressed;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Pressed?.Invoke();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        MoveToCorner();
    }

    private void MoveToCorner()
    {
        if (Screens.Primary is { } screen)
        {
            var size = PixelSize.FromSize(Bounds.Size, screen.Scaling);
            var margin = (int)(ScreenMargin * screen.Scaling);
            var area = screen.WorkingArea;
            Position = new PixelPoint(area.Right - size.Width - margin, area.Bottom - size.Height - margin);
        }
    }
}
