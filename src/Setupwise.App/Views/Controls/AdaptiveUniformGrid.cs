using System.Windows;
using System.Windows.Controls.Primitives;

namespace Setupwise.App.Views.Controls;

/// <summary>
/// A <see cref="UniformGrid"/> that uses as many columns as fit at <see cref="MinColumnWidth"/> (but not more than it
/// has children), so cards fill the width of a wide or maximized window instead of leaving a gap on the right.
/// The rows are balanced, so the last row is never left with a single card when a more even split fits.
/// </summary>
public class AdaptiveUniformGrid : UniformGrid
{
    public static readonly DependencyProperty MinColumnWidthProperty = DependencyProperty.Register(
        nameof(MinColumnWidth), typeof(double), typeof(AdaptiveUniformGrid),
        new FrameworkPropertyMetadata(280.0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double MinColumnWidth
    {
        get => (double)GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var visible = 0;
        foreach (UIElement child in InternalChildren)
            if (child.Visibility != Visibility.Collapsed) visible++;

        var fit = double.IsInfinity(constraint.Width) || MinColumnWidth <= 0
            ? visible
            : (int)(constraint.Width / MinColumnWidth);
        fit = Math.Clamp(fit, 1, Math.Max(1, visible));
        // Balance the rows: 5 cards with room for 4 become 3 + 2 rather than 4 + 1.
        var rows = (visible + fit - 1) / fit;
        var columns = rows <= 1 ? fit : (visible + rows - 1) / rows;
        if (Columns != columns) Columns = columns;
        return base.MeasureOverride(constraint);
    }
}
