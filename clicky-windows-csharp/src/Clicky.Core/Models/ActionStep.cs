namespace Clicky.Core.Models;

/// <summary>
/// Eine einzelne Aktion in einem Aktionsplan.
/// </summary>
public sealed record ActionStep
{
    /// <summary>
    /// Typ der Aktion: click, double_click, type, hotkey, none
    /// </summary>
    public required string Action { get; init; }
    
    /// <summary>
    /// Interne Element-ID (z.B. e001)
    /// </summary>
    public string? Id { get; init; }
    
    /// <summary>
    /// Overlay-ID für Vision-Fallback (z.B. 1, 2, 3)
    /// </summary>
    public string? OverlayId { get; init; }
    
    /// <summary>
    /// Text für type-Aktionen
    /// </summary>
    public string? Text { get; init; }
    
    /// <summary>
    /// Tasten für hotkey-Aktionen (z.B. ["CTRL", "S"])
    /// </summary>
    public IReadOnlyList<string> Keys { get; init; } = Array.Empty<string>();
    
    /// <summary>
    /// Was nach dieser Aktion geschehen soll:
    /// - continue: nächste Aktion im selben UI-Zustand ausführen
    /// - recapture: UI neu erfassen vor weiterer Planung
    /// - stop: Plan beenden
    /// </summary>
    public string After { get; init; } = "continue";
}
