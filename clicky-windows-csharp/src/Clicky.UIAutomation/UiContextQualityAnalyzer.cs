using Clicky.Core.Models;

namespace Clicky.UIAutomation;

/// <summary>
/// Implementierung des UiContextQualityAnalyzer mit Heuristiken für Chromium-Erkennung.
/// </summary>
public class UiContextQualityAnalyzer : IUiContextQualityAnalyzer
{
    private static readonly HashSet<string> KnownChromiumProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "brave", "vivaldi",
        "code", // VS Code
        "discord", "slack", "teams", "notion"
    };

    public UiContextQuality Analyze(UiContext context)
    {
        var elements = context.Elements;

        // Semantische Dichte berechnen
        var semanticElements = elements.Count(e =>
            !string.IsNullOrWhiteSpace(e.Name) ||
            !string.IsNullOrWhiteSpace(e.HelpText) ||
            !string.IsNullOrWhiteSpace(e.AutomationId));

        var semanticDensity = elements.Count == 0
            ? 0
            : (double)semanticElements / elements.Count;

        // Prüfen auf riesiges Pane, das fast das ganze Fenster bedeckt
        var hasOnlyGiantPane = CheckForGiantPane(elements, context.Window.Bounds);

        // Bekannter Chromium/Electron-Prozess?
        var knownChromiumProcess = IsKnownChromiumOrElectronProcess(context.Window.ProcessName);

        // Entscheidung basierend auf Heuristiken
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

        // Allgemeine semantische Dichte-Prüfung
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

        // Zu wenig Elemente insgesamt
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

        return new UiContextQuality
        {
            IsUsableForTextOnlyLlm = true,
            RequiresVisionFallback = false,
            Reason = "usable",
            SemanticDensity = semanticDensity
        };
    }

    private static bool CheckForGiantPane(IReadOnlyList<UiElementRef> elements, RectDto windowBounds)
    {
        if (elements.Count > 3)
            return false;

        var windowArea = windowBounds.Area;
        if (windowArea <= 0)
            return false;

        foreach (var element in elements)
        {
            var elementArea = element.Bounds.Area;
            if (elementArea > windowArea * 0.85)
                return true;
        }

        return false;
    }

    private static bool IsKnownChromiumOrElectronProcess(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        return KnownChromiumProcesses.Contains(processName);
    }
}
