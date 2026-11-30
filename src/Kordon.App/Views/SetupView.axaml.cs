using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Views;

internal sealed partial class SetupView : UserControl
{
    public SetupView() => AvaloniaXamlLoader.Load(this);
}
