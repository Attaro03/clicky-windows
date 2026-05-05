namespace Clicky.Core.Models;

/// <summary>
/// Optionen für die UI-Erfassung.
/// </summary>
public sealed record UiCaptureOptions
{
    /// <summary>
    /// Maximale Anzahl an Elementen, die erfasst werden sollen.
    /// </summary>
    public int MaxElements { get; init; } = 60;
    
    /// <summary>
    /// Sollen Werte von Edit-Feldern erfasst werden? (Datenschutz!)
    /// </summary>
    public bool IncludeEditValues { get; init; } = false;
    
    /// <summary>
    /// Timeout für die Erfassung in Millisekunden.
    /// </summary>
    public int CaptureTimeoutMs { get; init; } = 1200;
}
