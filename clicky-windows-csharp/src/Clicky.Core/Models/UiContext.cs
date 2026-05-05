namespace Clicky.Core.Models;

/// <summary>
/// Erfasster UI-Kontext eines Fensters mit allen interaktiven Elementen.
/// </summary>
public sealed record UiContext
{
    /// <summary>
    /// Eindeutige ID für diesen Capture-Vorgang
    /// </summary>
    public required string CaptureId { get; init; }
    
    /// <summary>
    /// Zeitpunkt der Erfassung
    /// </summary>
    public required DateTimeOffset CapturedAt { get; init; }
    
    /// <summary>
    /// Referenz auf das erfasste Fenster
    /// </summary>
    public required WindowRef Window { get; init; }
    
    /// <summary>
    /// Liste aller erfassten interaktiven Elemente
    /// </summary>
    public required IReadOnlyList<UiElementRef> Elements { get; init; }
    
    /// <summary>
    /// Elemente ohne semantischen Namen (für Overlay-Fallback relevant)
    /// </summary>
    public required IReadOnlyList<UiElementRef> NamelessElements { get; init; }
    
    /// <summary>
    /// Maximale X-Koordinate (für Multi-Monitor-Support)
    /// </summary>
    public double MaxX => Elements.Count > 0 ? Elements.Max(e => e.Bounds.X + e.Bounds.Width) : 0;
    
    /// <summary>
    /// Maximale Y-Koordinate
    /// </summary>
    public double MaxY => Elements.Count > 0 ? Elements.Max(e => e.Bounds.Y + e.Bounds.Height) : 0;
}
