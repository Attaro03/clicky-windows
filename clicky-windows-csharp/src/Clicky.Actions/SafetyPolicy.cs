using Clicky.Core.Models;

namespace Clicky.Actions;

/// <summary>
/// Implementierung der SafetyPolicy mit Risikoerkennung für riskante Aktionen.
/// </summary>
public class SafetyPolicy : ISafetyPolicy
{
    private static readonly HashSet<string> RiskyKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "kauf", "buy", "purchase", "bestell", "order", "checkout",
        "zahlung", "payment", "pay", "überweisung", "transfer",
        "löschen", "delete", "remove", "vernichten",
        "senden", "send", "email", "nachricht", "message",
        "bestätigen", "confirm", "zustimmen", "agree",
        "admin", "administrator", "uac", "system", "registry"
    };

    private static readonly HashSet<string> DenyKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "passwort", "password", "token", "secret", "api-key", "apikey",
        "kreditkarte", "creditcard", "iban", "konto"
    };

    public SafetyDecision Evaluate(string userIntent, ActionPlan plan, UiContext context)
    {
        // Prüfe auf explizite Deny-Keywords
        if (ContainsKeyword(userIntent, DenyKeywords) || ContainsKeyword(context.Window.Title, DenyKeywords))
        {
            return new SafetyDecision
            {
                Decision = SafetyDecisionType.Deny,
                Reason = "Sensible Daten oder Credentials erkannt. Aktion wird verweigert."
            };
        }

        // Prüfe auf riskante Keywords
        var isRisky = ContainsKeyword(userIntent, RiskyKeywords) ||
                      ContainsKeyword(context.Window.Title, RiskyKeywords) ||
                      IsRiskyWindow(context.Window.ProcessName);

        if (isRisky)
        {
            return new SafetyDecision
            {
                Decision = SafetyDecisionType.RequireConfirmation,
                Reason = "Potentiell riskante Aktion erkannt.",
                ConfirmationMessage = BuildConfirmationMessage(userIntent, context)
            };
        }

        // Konfidenz-basierte Prüfung
        if (plan.Confidence < 0.5)
        {
            return new SafetyDecision
            {
                Decision = SafetyDecisionType.RequireConfirmation,
                Reason = "Niedrige Konfidenz der LLM-Entscheidung.",
                ConfirmationMessage = $"Das System ist sich nur zu {(int)(plan.Confidence * 100)}% sicher. Trotzdem ausführen?"
            };
        }

        return new SafetyDecision
        {
            Decision = SafetyDecisionType.Allow,
            Reason = "Aktion wurde als sicher eingestuft."
        };
    }

    private static bool ContainsKeyword(string? text, HashSet<string> keywords)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        foreach (var keyword in keywords)
        {
            if (text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsRiskyWindow(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        var riskyProcesses = new[] { "outlook", "thunderbird", "banking", "paypal", "amazon" };
        
        foreach (var risky in riskyProcesses)
        {
            if (processName.Contains(risky, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static string BuildConfirmationMessage(string userIntent, UiContext context)
    {
        return $"""
            Clicky will folgende Aktion ausführen:

            Benutzerabsicht: {userIntent}
            Zielfenster: {context.Window.Title ?? "Unbekannt"} ({context.Window.ProcessName})

            Möchten Sie fortfahren?
            """;
    }
}
