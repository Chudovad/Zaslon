using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Zaslon.App.Views;

/// <summary>Check boxes for a list of options.</summary>
internal sealed partial class OptionsView : UserControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsProperty =
        AvaloniaProperty.Register<OptionsView, IEnumerable?>(nameof(Items));

    public OptionsView()
    {
        AvaloniaXamlLoader.Load(this);
        this.GetControl<ItemsControl>("List").Bind(ItemsControl.ItemsSourceProperty, this.GetObservable(ItemsProperty));
    }

    public IEnumerable? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }
}
