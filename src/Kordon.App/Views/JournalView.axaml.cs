using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Kordon.App.Views;

internal sealed partial class JournalView : UserControl
{
    public JournalView() => AvaloniaXamlLoader.Load(this);
}
