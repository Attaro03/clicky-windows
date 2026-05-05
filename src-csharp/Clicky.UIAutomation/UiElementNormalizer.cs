namespace Clicky.UIAutomation;

using System.Windows.Automation;
using Clicky.Core.Models;

/// <summary>
/// Normalizes UI Automation elements to UiElementRef DTOs.
/// </summary>
public class UiElementNormalizer : IUiElementNormalizer
{
    private static readonly HashSet<string> GenericNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "button",
        "image",
        "pane",
        "custom",
        "item",
        "group",
        "text"
    };

    public UiElementRef? TryNormalize(AutomationElement element)
    {
        if (element is null)
            return null;

        try
        {
            var controlType = element.Current.ControlType.ProgrammaticName;
            var name = element.Current.Name;
            var automationId = element.Current.AutomationId;
            var helpText = element.Current.HelpText;
            var isEnabled = element.Current.IsEnabled;
            var isOffscreen = element.Current.IsOffscreen;

            // Get bounding rectangle
            var rect = element.Current.BoundingRectangle;
            if (rect.Width <= 1 || rect.Height <= 1)
                return null;

            // Skip non-interactive or offscreen elements
            if (!isEnabled || isOffscreen)
                return null;

            return new UiElementRef
            {
                Id = GenerateElementId(element),
                ControlType = SimplifyControlType(controlType),
                Name = string.IsNullOrWhiteSpace(name) ? null : name,
                AutomationId = string.IsNullOrWhiteSpace(automationId) ? null : automationId,
                HelpText = string.IsNullOrWhiteSpace(helpText) ? null : helpText,
                Bounds = new RectDto(rect.X, rect.Y, rect.Width, rect.Height),
                IsEnabled = isEnabled,
                IsOffscreen = isOffscreen,
                Score = CalculateScore(name, automationId, helpText, controlType)
            };
        }
        catch
        {
            // Element might have become unavailable
            return null;
        }
    }

    private static string GenerateElementId(AutomationElement element)
    {
        // Use hash code as stable ID generator
        // In production, you'd want a more sophisticated ID strategy
        return $"e{element.GetHashCode():X4}".ToLowerInvariant();
    }

    private static string SimplifyControlType(string controlType)
    {
        // Extract the meaningful part from "ControlType.Button" -> "Button"
        if (controlType.StartsWith("ControlType."))
            return controlType.Substring("ControlType.".Length);
        return controlType;
    }

    private static double CalculateScore(string? name, string? automationId, string? helpText, string controlType)
    {
        double score = 0;

        // Elements with names are more useful
        if (!string.IsNullOrWhiteSpace(name))
            score += 3;

        // Automation IDs indicate well-structured UI
        if (!string.IsNullOrWhiteSpace(automationId))
            score += 2;

        // Help text provides additional context
        if (!string.IsNullOrWhiteSpace(helpText))
            score += 2;

        // Interactive types are more relevant
        score += controlType switch
        {
            "Button" => 2,
            "MenuItem" => 2,
            "Edit" => 2,
            "Hyperlink" => 2,
            "CheckBox" => 1.5,
            "RadioButton" => 1.5,
            "ComboBox" => 1.5,
            "ListItem" => 1,
            "TabItem" => 1,
            _ => 0.5
        };

        return score;
    }

    public static bool IsGenericName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return true;

        return GenericNames.Contains(name.ToLowerInvariant());
    }
}
