using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace CustomShell.Services;

/// <summary>One-shot entrance transitions. No render loop or idle animation timer is used.</summary>
public static class WindowAnimationService
{
    public static void PopIn(Window window, double startScale = 0.965, int durationMilliseconds = 190)
    {
        if (!ShellSettingsService.Current.AnimationsEnabled)
            return;

        var duration = TimeSpan.FromMilliseconds(Math.Clamp(durationMilliseconds, 100, 500));
        var transform = new ScaleTransform(startScale, startScale);
        window.RenderTransformOrigin = new Point(0.5, 0.5);
        window.RenderTransform = transform;
        window.Opacity = 0;

        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var opacity = new DoubleAnimation(0, 1, duration) { EasingFunction = easing };
        var scaleX = new DoubleAnimation(startScale, 1, duration) { EasingFunction = easing };
        var scaleY = new DoubleAnimation(startScale, 1, duration) { EasingFunction = easing };

        window.BeginAnimation(UIElement.OpacityProperty, opacity);
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
    }
}
