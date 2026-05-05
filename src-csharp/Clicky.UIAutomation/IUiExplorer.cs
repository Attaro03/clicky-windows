namespace Clicky.UIAutomation;

using Clicky.Core.Models;

/// <summary>
/// Service for exploring and capturing UI context.
/// </summary>
public interface IUiExplorer
{
    Task<UiContext> CaptureFocusedWindowAsync(
        UiCaptureOptions options,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Service for native window operations.
/// </summary>
public interface INativeWindowService
{
    IntPtr GetForegroundWindowHandle();
    bool SetForegroundWindow(IntPtr hwnd);
    string? GetWindowTitle(IntPtr hwnd);
    string? GetProcessName(IntPtr hwnd);
    RectDto GetWindowBounds(IntPtr hwnd);
}

/// <summary>
/// Normalizes UI Automation elements to DTOs.
/// </summary>
public interface IUiElementNormalizer
{
    UiElementRef? TryNormalize(System.Windows.Automation.AutomationElement element);
}

/// <summary>
/// Analyzes the quality of a UI context.
/// </summary>
public interface IUiContextQualityAnalyzer
{
    UiContextQuality Analyze(UiContext context);
}
