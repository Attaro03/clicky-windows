namespace Clicky.Core.Models;

/// <summary>
/// Referenz auf ein UI-Element mit allen relevanten Metadaten für LLM-Entscheidungen.
/// </summary>
public sealed record UiElementRef
{
    /// <summary>
    /// Interne stabile ID (z.B. e001, e002)
    /// </summary>
    public required string Id { get; init; }
    
    /// <summary>
    /// Sichtbare Overlay-ID für Vision-Fallback (z.B. 1, 2, 3)
    /// </summary>
    public string? OverlayId { get; init; }
    
    /// <summary>
    /// ControlType (Button, Edit, MenuItem, etc.)
    /// </summary>
    public required string ControlType { get; init; }
    
    /// <summary>
    /// Name des Elements
    /// </summary>
    public string? Name { get; init; }
    
    /// <summary>
    /// AutomationId
    /// </summary>
    public string? AutomationId { get; init; }
    
    /// <summary>
    /// HelpText / ToolTip
    /// </summary>
    public string? HelpText { get; init; }
    
    /// <summary>
    /// BoundingRectangle
    /// </summary>
    public required RectDto Bounds { get; init; }
    
    /// <summary>
    /// Ist das Element aktiviert?
    /// </summary>
    public bool IsEnabled { get; init; } = true;
    
    /// <summary>
    /// Ist das Element außerhalb des sichtbaren Bereichs?
    /// </summary>
    public bool IsOffscreen { get; init; }
    
    /// <summary>
    /// Ranking-Score für Prompt-Kürzung
    /// </summary>
    public double Score { get; init; }
    
    /// <summary>
    /// localizedControlType falls verfügbar
    /// </summary>
    public string? LocalizedControlType { get; init; }
    
    /// <summary>
    /// ClassName für zusätzliche Kontextinformation
    /// </summary>
    public string? ClassName { get; init; }
}
