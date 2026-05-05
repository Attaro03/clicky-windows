namespace Clicky.Overlay;

using Clicky.Core.Models;

/// <summary>
/// Service for showing visual overlays on UI elements.
/// </summary>
public interface IOverlayService
{
    Task<OverlaySession> ShowElementIdsAsync(
        UiContext context,
        OverlayOptions options,
        CancellationToken cancellationToken = default);

    Task HideAsync();
}

/// <summary>
/// Options for overlay display.
/// </summary>
public sealed record OverlayOptions
{
    public int LabelSize { get; init; } = 22;
    public string ScreenshotMode { get; init; } = "FocusedWindow";
    public bool HideAfterCapture { get; init; } = true;
}

/// <summary>
/// Session information for an overlay display.
/// </summary>
public sealed record OverlaySession
{
    public required string SessionId { get; init; }
    public required IReadOnlyDictionary<string, string> OverlayIdToElementId { get; init; }
    public required RectDto CaptureBounds { get; init; }
    public required string ScreenshotPath { get; init; }
}

/// <summary>
/// Service for capturing screenshots.
/// </summary>
public interface IScreenshotService
{
    Task<string> CaptureAsync(RectDto bounds, CancellationToken cancellationToken = default);
}

/// <summary>
/// Service for multi-monitor geometry calculations.
/// </summary>
public interface IMultiMonitorGeometryService
{
    RectDto GetVirtualScreenBounds();
    RectDto GetMonitorBoundsForWindow(RectDto windowBounds);
}
