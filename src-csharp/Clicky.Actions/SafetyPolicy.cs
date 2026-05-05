namespace Clicky.Actions;

using Clicky.Core.Models;

/// <summary>
/// Safety policy implementation.
/// </summary>
public class SafetyPolicy : ISafetyPolicy
{
    private static readonly HashSet<string> RiskyActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "send",
        "delete",
        "remove",
        "pay",
        "purchase",
        "buy",
        "confirm",
        "submit"
    };

    private static readonly HashSet<string> RiskyKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "passwort",
        "password",
        "credit card",
        "kreditkarte",
        "zahlung",
        "payment",
        "löschen",
        "delete",
        "senden",
        "send email"
    };

    public SafetyDecision Evaluate(
        UserIntent intent,
        LlmDecision decision,
        UiContext context)
    {
        // Check for low confidence
        if (decision.Confidence < 0.5)
        {
            return new SafetyDecision
            {
                DecisionType = SafetyDecisionType.RequireConfirmation,
                Reason = "low_confidence"
            };
        }

        // Check for risky actions in the user intent
        var intentLower = intent.Text.ToLowerInvariant();
        foreach (var keyword in RiskyKeywords)
        {
            if (intentLower.Contains(keyword))
            {
                return new SafetyDecision
                {
                    DecisionType = SafetyDecisionType.RequireConfirmation,
                    Reason = "risky_keyword_in_intent"
                };
            }
        }

        // Check for risky action types
        foreach (var action in decision.Actions)
        {
            if (RiskyActions.Contains(action.Action))
            {
                return new SafetyDecision
                {
                    DecisionType = SafetyDecisionType.RequireConfirmation,
                    Reason = "risky_action_type"
                };
            }

            // Check if action targets sensitive UI elements
            if (!string.IsNullOrWhiteSpace(action.Id))
            {
                var targetElement = context.Elements.FirstOrDefault(e => e.Id == action.Id);
                if (targetElement is not null)
                {
                    var nameLower = (targetElement.Name ?? "").ToLowerInvariant();
                    var helpLower = (targetElement.HelpText ?? "").ToLowerInvariant();

                    foreach (var keyword in RiskyKeywords)
                    {
                        if (nameLower.Contains(keyword) || helpLower.Contains(keyword))
                        {
                            return new SafetyDecision
                            {
                                DecisionType = SafetyDecisionType.RequireConfirmation,
                                Reason = "risky_target_element"
                            };
                        }
                    }
                }
            }
        }

        // Check for UAC/admin dialogs
        if (IsUacDialog(context))
        {
            return new SafetyDecision
            {
                DecisionType = SafetyDecisionType.Deny,
                Reason = "uac_dialog_detected"
            };
        }

        return new SafetyDecision
        {
            DecisionType = SafetyDecisionType.Allow,
            Reason = "safe"
        };
    }

    private static bool IsUacDialog(UiContext context)
    {
        // Check for common UAC dialog indicators
        var titleLower = (context.Window.Title ?? "").ToLowerInvariant();
        
        return titleLower.Contains("user account control") ||
               titleLower.Contains("benutzerkontensteuerung") ||
               (context.Window.ProcessName?.ToLowerInvariant() == "consent");
    }
}
