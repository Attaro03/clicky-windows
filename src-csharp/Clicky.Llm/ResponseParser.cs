namespace Clicky.Llm;

using Clicky.Core.Models;
using System.Text.Json;

/// <summary>
/// Parses and validates LLM responses.
/// </summary>
public class ResponseParser
{
    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    public LlmDecision? Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        // Try to extract JSON from markdown code blocks if present
        var jsonContent = ExtractJsonFromMarkdown(content);

        try
        {
            using var doc = JsonDocument.Parse(jsonContent, JsonOptions);
            var root = doc.RootElement;

            // Parse actions array
            var actions = new List<LlmAction>();
            
            if (root.TryGetProperty("actions", out var actionsProp) && 
                actionsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var actionElem in actionsProp.EnumerateArray())
                {
                    var action = ParseAction(actionElem);
                    if (action is not null)
                        actions.Add(action);
                }
            }

            // If no actions but has single action fields, wrap in array
            if (actions.Count == 0 && root.TryGetProperty("action", out var singleActionProp))
            {
                var singleAction = ParseSingleAction(root);
                if (singleAction is not null)
                    actions.Add(singleAction);
            }

            // Parse confidence
            var confidence = 0.0;
            if (root.TryGetProperty("confidence", out var confProp))
                confProp.TryGetDouble(out confidence);

            // Parse reason
            string? reason = null;
            if (root.TryGetProperty("reason", out var reasonProp))
                reason = reasonProp.GetString();

            return new LlmDecision
            {
                Actions = actions.AsReadOnly(),
                Confidence = confidence,
                Reason = reason
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ExtractJsonFromMarkdown(string content)
    {
        // Look for ```json ... ``` or ``` ... ``` blocks
        var startIdx = content.IndexOf("```");
        if (startIdx >= 0)
        {
            // Skip the opening backticks and optional "json" marker
            var jsonStart = content.IndexOf('\n', startIdx) + 1;
            var endIdx = content.IndexOf("```", jsonStart);
            
            if (endIdx > jsonStart)
                return content.Substring(jsonStart, endIdx - jsonStart).Trim();
        }

        return content.Trim();
    }

    private static LlmAction? ParseAction(JsonElement elem)
    {
        string? actionType = null;
        if (elem.TryGetProperty("action", out var actionProp))
            actionType = actionProp.GetString();

        if (string.IsNullOrWhiteSpace(actionType))
            return null;

        // Validate action type
        var validActions = new[] { "click", "double_click", "type", "hotkey", "none" };
        if (!validActions.Contains(actionType!.ToLowerInvariant()))
            return null;

        string? id = null;
        if (elem.TryGetProperty("id", out var idProp))
            id = idProp.GetString();

        string? overlayId = null;
        if (elem.TryGetProperty("overlayId", out var overlayIdProp))
            overlayId = overlayIdProp.GetString();

        string? text = null;
        if (elem.TryGetProperty("text", out var textProp))
            text = textProp.GetString();

        var keys = new List<string>();
        if (elem.TryGetProperty("keys", out var keysProp) && 
            keysProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var keyElem in keysProp.EnumerateArray())
            {
                var key = keyElem.GetString();
                if (!string.IsNullOrWhiteSpace(key))
                    keys.Add(key!);
            }
        }

        string after = "continue";
        if (elem.TryGetProperty("after", out var afterProp))
        {
            var afterVal = afterProp.GetString();
            if (!string.IsNullOrWhiteSpace(afterVal) && 
                new[] { "continue", "recapture", "stop" }.Contains(afterVal!.ToLowerInvariant()))
                after = afterVal!.ToLowerInvariant();
        }

        return new LlmAction
        {
            Action = actionType!.ToLowerInvariant(),
            Id = id,
            OverlayId = overlayId,
            Text = text,
            Keys = keys.AsReadOnly(),
            After = after
        };
    }

    private static LlmAction? ParseSingleAction(JsonElement root)
    {
        string? actionType = null;
        if (root.TryGetProperty("action", out var actionProp))
            actionType = actionProp.GetString();

        if (string.IsNullOrWhiteSpace(actionType))
            return null;

        string? id = null;
        if (root.TryGetProperty("id", out var idProp))
            id = idProp.GetString();

        string? text = null;
        if (root.TryGetProperty("text", out var textProp))
            text = textProp.GetString();

        var keys = new List<string>();
        if (root.TryGetProperty("keys", out var keysProp) && 
            keysProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var keyElem in keysProp.EnumerateArray())
            {
                var key = keyElem.GetString();
                if (!string.IsNullOrWhiteSpace(key))
                    keys.Add(key!);
            }
        }

        return new LlmAction
        {
            Action = actionType!.ToLowerInvariant(),
            Id = id,
            Text = text,
            Keys = keys.AsReadOnly(),
            After = "stop"
        };
    }

    public ValidationResult Validate(LlmDecision decision, UiContext context)
    {
        var errors = new List<string>();

        foreach (var action in decision.Actions)
        {
            // Check if referenced ID exists in context
            if (!string.IsNullOrWhiteSpace(action.Id))
            {
                var elementExists = context.Elements.Any(e => e.Id == action.Id);
                if (!elementExists)
                    errors.Add($"Element ID '{action.Id}' not found in UI context");
            }

            // Validate action-specific requirements
            if (action.Action == "type" && string.IsNullOrWhiteSpace(action.Text))
                errors.Add("Type action requires 'text' field");

            if (action.Action == "hotkey" && action.Keys.Count == 0)
                errors.Add("Hotkey action requires 'keys' field");
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors.AsReadOnly()
        };
    }
}

public sealed record ValidationResult
{
    public required bool IsValid { get; init; }
    public required IReadOnlyList<string> Errors { get; init; }
}
