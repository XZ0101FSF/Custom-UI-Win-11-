using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CustomShell.Services;

/// <summary>Applies a persistent text-size multiplier without compounding repeated settings changes.</summary>
public static class VisualScaleService
{
    private sealed class OriginalSize(double value)
    {
        public double Value { get; } = value;
    }

    private static readonly ConditionalWeakTable<TextBlock, OriginalSize> OriginalSizes = new();

    public static void ApplyTextScale(DependencyObject root, double scale)
    {
        ArgumentNullException.ThrowIfNull(root);
        scale = Math.Clamp(scale, 0.8, 1.4);

        if (root is TextBlock text)
        {
            var original = OriginalSizes.GetValue(text, item => new OriginalSize(item.FontSize));
            text.FontSize = original.Value * scale;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            ApplyTextScale(VisualTreeHelper.GetChild(root, i), scale);
    }
}