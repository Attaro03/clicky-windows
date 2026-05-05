namespace Clicky.Core.Models;

/// <summary>
/// Vom LLM generierter Aktionsplan mit mehreren Schritten.
/// </summary>
public sealed record ActionPlan
{
    /// <summary>
    /// Liste der auszuführenden Aktionen (maximal 5)
    /// </summary>
    public required IReadOnlyList<ActionStep> Actions { get; init; }
    
    /// <summary>
    /// Konfidenz des Plans (0.0 - 1.0)
    /// </summary>
    public required double Confidence { get; init; }
    
    /// <summary>
    /// Maschinenlesbarer Grund für die Entscheidung (für Debugging)
    /// </summary>
    public string? Reason { get; init; }
}
