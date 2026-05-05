using Clicky.Core.Models;

namespace Clicky.UIAutomation;

/// <summary>
/// Analysiert die Qualität eines UI-Kontexts und entscheidet über Vision-Fallback.
/// </summary>
public interface IUiContextQualityAnalyzer
{
    /// <summary>
    /// Bewertet die Qualität des erfassten UI-Kontexts.
    /// </summary>
    UiContextQuality Analyze(UiContext context);
}
