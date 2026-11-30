using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Zaslon.App.Views;

internal sealed partial class TextListView : UserControl
{
    public TextListView() => AvaloniaXamlLoader.Load(this);
}
