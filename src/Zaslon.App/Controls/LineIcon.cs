using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Zaslon.App.Controls;

/// <summary>An outline icon drawn with the foreground colour.</summary>
internal sealed class LineIcon : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<LineIcon, Geometry?>(nameof(Data));

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }
}
