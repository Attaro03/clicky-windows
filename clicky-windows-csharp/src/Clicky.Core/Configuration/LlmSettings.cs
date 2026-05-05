namespace Clicky.Core.Configuration;

/// <summary>
/// LLM-Konfiguration für verschiedene Provider.
/// </summary>
public sealed record LlmSettings
{
    /// <summary>
    /// Standard-Provider für Text-only Anfragen.
    /// </summary>
    public string DefaultTextProvider { get; init; } = "ollama";
    
    /// <summary>
    /// Fallback-Provider für Text-Anfragen.
    /// </summary>
    public string FallbackTextProvider { get; init; } = "deepseek";
    
    /// <summary>
    /// Provider für Vision-Anfragen.
    /// </summary>
    public string VisionProvider { get; init; } = "openrouter";
    
    /// <summary>
    /// Lokale Modelle bevorzugen (Privacy-Modus).
    /// </summary>
    public bool PreferLocal { get; init; } = true;
    
    /// <summary>
    /// Cloud-Vision erlauben?
    /// </summary>
    public bool AllowCloudVision { get; init; } = false;
    
    /// <summary>
    /// Ollama-spezifische Einstellungen.
    /// </summary>
    public OllamaSettings Ollama { get; init; } = new();
    
    /// <summary>
    /// OpenRouter-spezifische Einstellungen.
    /// </summary>
    public OpenRouterSettings OpenRouter { get; init; } = new();
    
    /// <summary>
    /// DeepSeek-spezifische Einstellungen.
    /// </summary>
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
