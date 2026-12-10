using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Zaslon.App.Notifications;

internal sealed partial class NotificationWindow : Window
{
    public NotificationWindow()
    {
        AvaloniaXamlLoader.Load(this);
        // The button handles its own press, so closing does not count as pressing the card.
        this.GetControl<Border>("Card").PointerPressed += (_, _) => Pressed?.Invoke();
        this.GetControl<Button>("CloseButton").Click += (_, _) => Dismissed?.Invoke();
    }

    public event Action? Pressed;

    public event Action? Dismissed;

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        MoveToCorner();
    }

    /// <summary>
    /// The card has its own margin, so the window touches the edges of the screen.
    /// macOS shows notifications at the top under the menu bar, Windows at the bottom above the taskbar.
    /// </summary>
    private void MoveToCorner()
    {
        if (Screens.Primary is { } screen)
        {
            var size = PixelSize.FromSize(Bounds.Size, screen.Scaling);
            var area = screen.WorkingArea;
            var top = OperatingSystem.IsMacOS() ? area.Y : area.Bottom - size.Height;
            Position = new PixelPoint(area.Right - size.Width, top);
        }
    }
}
