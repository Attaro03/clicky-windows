namespace Clicky.Core.Models;

/// <summary>
/// Ergebnis der Qualitätsanalyse eines UI-Kontexts.
/// Entscheidet, ob Text-only LLM ausreicht oder Vision-Fallback nötig ist.
/// </summary>
public sealed record UiContextQuality
{
    /// <summary>
    /// Ist der Kontext gut genug für Text-only LLM?
    /// </summary>
    public required bool IsUsableForTextOnlyLlm { get; init; }
    
    /// <summary>
    /// Muss auf Vision-Fallback umgeschaltet werden?
    /// </summary>
    public required bool RequiresVisionFallback { get; init; }
    
    /// <summary>
    /// Grund für die Entscheidung (für Debugging)
    /// </summary>
    public required string Reason { get; init; }
    
    /// <summary>
    /// Dichte der semantischen Elemente (0.0 - 1.0)
    /// </summary>
    public double SemanticDensity { get; init; }
}
