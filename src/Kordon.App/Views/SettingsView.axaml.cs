using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Views;

internal sealed partial class SettingsView : UserControl
{
    public SettingsView() => AvaloniaXamlLoader.Load(this);
}
