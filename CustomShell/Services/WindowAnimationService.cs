using Point = System.Windows.Point;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace CustomShell.Services;

/// <summary>
/// One-shot entrance transitions. WPF Window itself cannot have a RenderTransform,
/// so scale is applied to its content surface while opacity fades at window level.
/// No render loop or idle animation timer is used.
/// </summary>
public static class WindowAnimationService
{
    public static void PopIn(Window window, double startScale = 0.965, int durationMilliseconds = 190)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (!ShellSettingsService.Current.AnimationsEnabled)
            return;

        var duration = TimeSpan.FromMilliseconds(Math.Clamp(durationMilliseconds, 100, 500));
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

        // Opacity is supported on Window; transforms are not.
        window.Opacity = 0;
        var opacity = new DoubleAnimation(0, 1, duration) { EasingFunction = easing };
        opacity.Completed += (_, _) =>
        {
            window.BeginAnimation(UIElement.OpacityProperty, null);
            window.Opacity = 1;
        };
        window.BeginAnimation(UIElement.OpacityProperty, opacity);

        if (window.Content is not UIElement content)
            return;

        var originalTransform = content.RenderTransform;
        var originalOrigin = content.RenderTransformOrigin;
        var scale = new ScaleTransform(startScale, startScale);
        var group = new TransformGroup();

        if (!originalTransform.Value.IsIdentity)
            group.Children.Add(originalTransform);

        group.Children.Add(scale);
        content.RenderTransformOrigin = new Point(0.5, 0.5);
        content.RenderTransform = group;

        var scaleX = new DoubleAnimation(startScale, 1, duration) { EasingFunction = easing };
        var scaleY = new DoubleAnimation(startScale, 1, duration) { EasingFunction = easing };

        scaleX.Completed += (_, _) =>
        {
            // Restore the original transform after the one-shot animation.
            if (ReferenceEquals(content.RenderTransform, group))
            {
                content.RenderTransform = originalTransform;
                content.RenderTransformOrigin = originalOrigin;
            }
        };

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
    }
}
