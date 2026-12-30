using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace EdifierMrVolume;

/// <summary>
/// The items of the sound mode bar, side by side over the whole width. All get the same width while
/// that is enough for each of them, as in the toolkit's own EqualPanel. When one name is too long
/// for that ("Personalizado"), each item gets the width it needs and an equal share of the rest,
/// where EqualPanel would let the last item run out of the window.
/// </summary>
public sealed partial class FairPanel : Panel
{
    /// <summary>Between two items, as in EqualPanel (SegmentedItemSpacing).</summary>
    private const double Gap = 1;

    protected override Size MeasureOverride(Size availableSize)
    {
        double needed = 0, height = 0;
        foreach (var child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            needed += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        needed += Gap * Math.Max(0, Children.Count - 1);
        return new Size(double.IsInfinity(availableSize.Width) ? needed : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count == 0) return finalSize;
        var room = Math.Max(0, finalSize.Width - Gap * (Children.Count - 1));
        var equal = room / Children.Count;
        var fits = Children.All(child => child.DesiredSize.Width <= equal);
        var share = (room - Children.Sum(child => child.DesiredSize.Width)) / Children.Count;

        double x = 0;
        foreach (var child in Children)
        {
            var width = fits ? equal : Math.Max(0, child.DesiredSize.Width + share);
            child.Arrange(new Rect(x, 0, width, finalSize.Height));
            x += width + Gap;
        }
        return finalSize;
    }
}
