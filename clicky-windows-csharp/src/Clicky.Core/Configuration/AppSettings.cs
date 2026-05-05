namespace Clicky.Core.Configuration;

/// <summary>
/// Haupteinstellungen der Anwendung.
/// </summary>
public sealed record AppSettings
{
    /// <summary>
    /// LLM-Einstellungen.
    /// </summary>
    public LlmSettings Llm { get; init; } = new();
    
    /// <summary>
    /// UI-Explorer-Einstellungen.
    /// </summary>
    public UiExplorerSettings UiExplorer { get; init; } = new();
    
    /// <summary>
    /// Overlay-Einstellungen.
    /// </summary>
    public OverlaySettings Overlay { get; init; } = new();
    
    /// <summary>
    /// Action-Runner-Einstellungen.
    /// </summary>
    public ActionRunnerSettings Actions { get; init; } = new();
}

public sealed record UiExplorerSettings
{
    public int MaxElements { get; init; } = 60;
    public bool IncludeEditValues { get; init; } = false;
    public int CaptureTimeoutMs { get; init; } = 1200;
}

public sealed record OverlaySettings
{
    public int LabelSize { get; init; } = 22;
    public string ScreenshotMode { get; init; } = "FocusedWindow";
    public bool HideAfterCapture { get; init; } = true;
}

public sealed record ActionRunnerSettings
{
    public bool PreferUiaInvoke { get; init; } = true;
    public double RequireConfirmationBelowConfidence { get; init; } = 0.7;
    public bool DenyElevatedTargetsWhenNotElevated { get; init; } = true;
    public bool RestoreMousePosition { get; init; } = true;
    public int RestoreMouseDelayMs { get; init; } = 80;
}
