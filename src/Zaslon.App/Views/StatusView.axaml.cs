using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Zaslon.App.Views;

internal sealed partial class StatusView : UserControl
{
    public StatusView() => AvaloniaXamlLoader.Load(this);
}
