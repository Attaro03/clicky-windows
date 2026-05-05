using Clicky.Core.Models;

namespace Clicky.UIAutomation;

/// <summary>
/// Exception für UI-Capture-Fehler.
/// </summary>
public class UiCaptureException : Exception
{
    public UiCaptureException(string message) : base(message) { }
    public UiCaptureException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Service zum Erfassen des UI-Zustands des fokussierten Fensters.
/// </summary>
public interface IUiExplorer
{
    /// <summary>
    /// Erfasst den aktuellen UI-Zustand des fokussierten Fensters.
    /// </summary>
    Task<UiContext> CaptureFocusedWindowAsync(
        UiCaptureOptions options,
        CancellationToken cancellationToken = default);
}
