using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Zaslon.App.Texts;

namespace Zaslon.App.Controls;

/// <summary>The state of protection as an icon on a coloured square.</summary>
internal sealed class StatusBadge : TemplatedControl
{
    public static readonly StyledProperty<Indicator> IndicatorProperty =
        AvaloniaProperty.Register<StatusBadge, Indicator>(nameof(Indicator));

    public StatusBadge() => UpdatePseudoClasses();

    public Indicator Indicator
    {
        get => GetValue(IndicatorProperty);
        set => SetValue(IndicatorProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IndicatorProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":safe", Indicator == Indicator.Safe);
        PseudoClasses.Set(":attention", Indicator == Indicator.Attention);
        PseudoClasses.Set(":frozen", Indicator == Indicator.Frozen);
    }
}
