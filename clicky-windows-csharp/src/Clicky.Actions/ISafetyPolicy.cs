using Clicky.Core.Models;

namespace Clicky.Actions;

/// <summary>
/// Sicherheitsrichtlinien für die Ausführung von Aktionen.
/// </summary>
public interface ISafetyPolicy
{
    /// <summary>
    /// Bewertet eine geplante Aktion auf Risiken.
    /// </summary>
    SafetyDecision Evaluate(
        string userIntent,
        ActionPlan plan,
        UiContext context);
}
