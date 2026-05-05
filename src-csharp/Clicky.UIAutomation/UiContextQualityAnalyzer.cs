namespace Clicky.UIAutomation;

using Clicky.Core.Models;

/// <summary>
/// Analyzes the quality of a UI context to determine if text-only LLM is sufficient
/// or if vision fallback is required.
/// </summary>
public class UiContextQualityAnalyzer : IUiContextQualityAnalyzer
{
    private static readonly HashSet<string> KnownChromiumOrElectronProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome",
        "msedge",
        "brave",
        "vivaldi",
        "code",           // VS Code
        "discord",
        "slack",
        "teams",
        "notion"
    };

    public UiContextQuality Analyze(UiContext context)
    {
        var elements = context.Elements;

        // Count semantic elements (those with meaningful identifiers)
        var semanticElements = elements.Count(e =>
            !string.IsNullOrWhiteSpace(e.Name) ||
            !string.IsNullOrWhiteSpace(e.HelpText) ||
            (!string.IsNullOrWhiteSpace(e.AutomationId) && !IsGenericAutomationId(e.AutomationId)));

        var semanticDensity = elements.Count == 0
            ? 0
            : (double)semanticElements / elements.Count;

        // Check for giant pane covering most of the window
        var hasOnlyGiantPane = CheckForGiantPane(elements, context.Window.Bounds);

        // Check if this is a known Chromium/Electron process
        var knownChromiumProcess = IsKnownChromiumOrElectronProcess(context.Window.ProcessName);

        // Decision logic
        if (hasOnlyGiantPane)
        {
            return new UiContextQuality
            {
                IsUsableForTextOnlyLlm = false,
                RequiresVisionFallback = true,
                Reason = "giant_pane_only",
                SemanticDensity = semanticDensity
            };
        }

        if (knownChromiumProcess && semanticDensity < 0.25)
        {
            return new UiContextQuality
            {
                IsUsableForTextOnlyLlm = false,
                RequiresVisionFallback = true,
                Reason = "chromium_low_accessibility_tree",
                SemanticDensity = semanticDensity
            };
        }

        // Not enough interactive elements at all
        if (elements.Count <= 3)
        {
            return new UiContextQuality
            {
                IsUsableForTextOnlyLlm = false,
                RequiresVisionFallback = true,
                Reason = "too_few_elements",
                SemanticDensity = semanticDensity
            };
        }

        // Low semantic density
        if (semanticDensity < 0.25)
        {
            return new UiContextQuality
            {
                IsUsableForTextOnlyLlm = false,
                RequiresVisionFallback = true,
                Reason = "low_semantic_density",
                SemanticDensity = semanticDensity
            };
        }

        // Context is usable for text-only LLM
        return new UiContextQuality
        {
            IsUsableForTextOnlyLlm = true,
            RequiresVisionFallback = false,
            Reason = "usable",
            SemanticDensity = semanticDensity
        };
    }

    private static bool CheckForGiantPane(List<UiElementRef> elements, RectDto windowBounds)
    {
        if (elements.Count > 3)
            return false;

        var windowArea = windowBounds.Width * windowBounds.Height;
        if (windowArea == 0)
            return false;

        foreach (var element in elements)
        {
            var elementArea = element.Bounds.Width * element.Bounds.Height;
            if (elementArea > windowArea * 0.85)
                return true;
        }

        return false;
    }

    private static bool IsKnownChromiumOrElectronProcess(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        return KnownChromiumOrElectronProcesses.Contains(processName);
    }

    private static bool IsGenericAutomationId(string automationId)
    {
        // Generic automation IDs that don't provide semantic value
        var genericPrefixes = new[] { "rect", "pane", "container", "wrapper", "host" };
        var lowerId = automationId.ToLowerInvariant();

        return genericPrefixes.Any(prefix => lowerId.StartsWith(prefix));
    }
}
