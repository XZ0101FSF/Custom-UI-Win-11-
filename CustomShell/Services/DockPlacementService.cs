using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Calculates safe horizontal dock placement within a monitor work area.</summary>
public static class DockPlacementService
{
    public static double CalculateLeft(
        double workAreaLeft,
        double workAreaWidth,
        double dockWidth,
        DockAlignmentOption alignment,
        double margin = 16)
    {
        if (!double.IsFinite(workAreaLeft) ||
            !double.IsFinite(workAreaWidth) ||
            !double.IsFinite(dockWidth) ||
            !double.IsFinite(margin))
            throw new ArgumentOutOfRangeException(nameof(workAreaWidth), "Dock placement values must be finite.");

        workAreaWidth = Math.Max(0, workAreaWidth);
        dockWidth = Math.Clamp(dockWidth, 0, workAreaWidth);
        margin = Math.Clamp(margin, 0, workAreaWidth / 2);

        var minimumLeft = workAreaLeft + margin;
        var maximumLeft = Math.Max(minimumLeft, workAreaLeft + workAreaWidth - dockWidth - margin);

        return alignment switch
        {
            DockAlignmentOption.Left => minimumLeft,
            DockAlignmentOption.Right => maximumLeft,
            _ => Math.Clamp(workAreaLeft + (workAreaWidth - dockWidth) / 2, minimumLeft, maximumLeft)
        };
    }
}
