using System.Text.Json;
using Clicky.Core.Models;

namespace Clicky.Llm;

/// <summary>
/// Parst und validiert LLM-Antworten als ActionPlan.
/// </summary>
public class ResponseParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>
    /// Parst eine rohe LLM-Antwort in einen ActionPlan.
    /// </summary>
    public ActionPlan? Parse(string rawResponse)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            return null;

        // Markdown-Codeblocks entfernen (```json ... ```)
        var cleaned = CleanMarkdown(rawResponse);

        try
        {
            var plan = JsonSerializer.Deserialize<ActionPlan>(cleaned, JsonOptions);
            
            if (plan == null)
                return null;

            // Validierung
            if (!IsValid(plan))
                return null;

            return plan;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Versucht einen Repair-Prompt bei ungültigem JSON.
    /// </summary>
    public string BuildRepairPrompt(string originalResponse, string errorMessage)
    {
        return $@"Die folgende JSON-Antwort ist ungültig:

{originalResponse}

Fehler: {errorMessage}

Antworte NUR mit korrigiertem, validem JSON im erwarteten Schema. Keine Erklärungen.";
    }

    private static string CleanMarkdown(string response)
    {
        // Entferne ```json oder ``` am Anfang und Ende
        var trimmed = response.Trim();
        
        if (trimmed.StartsWith("```"))
        {
            var lines = trimmed.Split('\n');
            if (lines.Length > 2)
            {
                // Erste Zeile (```) und letzte Zeile (```) entfernen
                var innerLines = lines.Skip(1).Take(lines.Length - 2);
                trimmed = string.Join("\n", innerLines).Trim();
                
                // Eventuelles "json" nach ``` entfernen
                if (trimmed.StartsWith("json"))
                    trimmed = trimmed[4..].Trim();
            }
        }

        return trimmed;
    }

    private static bool IsValid(ActionPlan plan)
    {
        if (plan.Actions == null || plan.Actions.Count == 0)
            return false;

        if (plan.Actions.Count > 5)
            return false;

        if (plan.Confidence < 0.0 || plan.Confidence > 1.0)
            return false;

        foreach (var action in plan.Actions)
        {
            if (string.IsNullOrWhiteSpace(action.Action))
                return false;

            if (!IsValidActionType(action.Action))
                return false;

            if (action.Action == "type" && string.IsNullOrWhiteSpace(action.Text))
                return false;

            if (action.Action == "hotkey" && (action.Keys == null || action.Keys.Count == 0))
                return false;
        }

        return true;
    }

    private static bool IsValidActionType(string actionType)
    {
        return actionType.ToLowerInvariant() switch
        {
            "click" or "double_click" or "type" or "hotkey" or "none" => true,
            _ => false
        };
    }
}
