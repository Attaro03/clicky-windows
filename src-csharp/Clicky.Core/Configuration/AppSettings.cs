namespace Clicky.Core.Configuration;

/// <summary>
/// Application settings.
/// </summary>
public sealed record AppSettings
{
    public LlmSettings Llm { get; init; } = new();
    public UiExplorerSettings UiExplorer { get; init; } = new();
    public OverlaySettings Overlay { get; init; } = new();
    public ActionSettings Actions { get; init; } = new();
    public VoiceSettings Voice { get; init; } = new();
}

public sealed record LlmSettings
{
    public string DefaultTextProvider { get; init; } = "ollama";
    public string FallbackTextProvider { get; init; } = "deepseek";
    public string VisionProvider { get; init; } = "openrouter";
    public bool PreferLocal { get; init; } = true;
    public bool AllowCloudVision { get; init; } = false;
    public OllamaSettings Ollama { get; init; } = new();
    public OpenRouterSettings OpenRouter { get; init; } = new();
    public DeepSeekSettings DeepSeek { get; init; } = new();
}

public sealed record OllamaSettings
{
    public string BaseUrl { get; init; } = "http://localhost:11434";
    public string Model { get; init; } = "llama3.1";
}

public sealed record OpenRouterSettings
{
    public string Model { get; init; } = "openai/gpt-4o-mini";
    public string ApiKeyEnv { get; init; } = "OPENROUTER_API_KEY";
}

public sealed record DeepSeekSettings
{
    public string Model { get; init; } = "deepseek-chat";
    public string ApiKeyEnv { get; init; } = "DEEPSEEK_API_KEY";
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

public sealed record ActionSettings
{
    public bool PreferUiaInvoke { get; init; } = true;
    public double RequireConfirmationBelowConfidence { get; init; } = 0.7;
    public bool DenyElevatedTargetsWhenNotElevated { get; init; } = true;
    public bool RestoreMousePosition { get; init; } = true;
    public int RestoreMouseDelayMs { get; init; } = 80;
}

public sealed record VoiceSettings
{
    public string DefaultProvider { get; init; } = "whisper-local";
    public bool PushToTalk { get; init; } = true;
    public int SilenceThresholdMs { get; init; } = 1500;
    public int SampleRate { get; init; } = 16000;
}
