namespace Clicky.Core.Models;

/// <summary>
/// Ergebnis einer Sicherheitsprüfung.
/// </summary>
public enum SafetyDecisionType
{
    /// <summary>
    /// Aktion kann sicher ausgeführt werden.
    /// </summary>
    Allow,
    
    /// <summary>
    /// Aktion erfordert Benutzerbestätigung.
    /// </summary>
    RequireConfirmation,
    
    /// <summary>
    /// Aktion wird verweigert (zu riskant).
    /// </summary>
    Deny
}

/// <summary>
/// Ergebnis der Sicherheitsprüfung mit Begründung.
/// </summary>
public sealed record SafetyDecision
{
    public required SafetyDecisionType Decision { get; init; }
    public string? Reason { get; init; }
    public string? ConfirmationMessage { get; init; }
}
