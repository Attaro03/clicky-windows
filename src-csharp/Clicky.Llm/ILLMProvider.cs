namespace Clicky.Llm;

using Clicky.Core.Models;

/// <summary>
/// LLM provider capabilities.
/// </summary>
[Flags]
public enum LlmCapabilities
{
    Text = 1,
    Vision = 2,
    JsonMode = 4,
    Local = 8,
    Streaming = 16
}

/// <summary>
/// LLM request model.
/// </summary>
public sealed record LlmRequest
{
    public required string SystemPrompt { get; init; }
    public required string UserPrompt { get; init; }
    public string? Model { get; init; }
    public IReadOnlyList<ImagePayload> Images { get; init; } = [];
    public bool RequireJson { get; init; } = true;
    public int MaxOutputTokens { get; init; } = 256;
    public double Temperature { get; init; } = 0.0;
}

/// <summary>
/// Image payload for vision requests.
/// </summary>
public sealed record ImagePayload
{
    public required string Base64Data { get; init; }
    public string? MediaType { get; init; } = "image/png";
}

/// <summary>
/// LLM response model.
/// </summary>
public sealed record LlmResponse
{
    public required string Content { get; init; }
    public string? Model { get; init; }
    public int UsagePromptTokens { get; init; }
    public int UsageCompletionTokens { get; init; }
}

/// <summary>
/// LLM provider interface.
/// </summary>
public interface ILLMProvider
{
    string Name { get; }
    LlmCapabilities Capabilities { get; }

    Task<LlmResponse> GenerateAsync(
        LlmRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Speech-to-text provider interface.
/// </summary>
public interface ISpeechToTextProvider
{
    string Name { get; }

    Task<SpeechToTextResult> TranscribeAsync(
        AudioCapture audio,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Audio capture result.
/// </summary>
public sealed record AudioCapture
{
    public required byte[] PcmData { get; init; }
    public int SampleRate { get; init; }
    public int Channels { get; init; }
    public TimeSpan Duration { get; init; }
}

/// <summary>
/// Speech-to-text result.
/// </summary>
public sealed record SpeechToTextResult
{
    public required string Text { get; init; }
    public double Confidence { get; init; }
    public string? Language { get; init; }
}

/// <summary>
/// Voice capture service interface.
/// </summary>
public interface IVoiceCaptureService
{
    Task<AudioCapture> CaptureUntilSilenceAsync(
        VoiceCaptureOptions options,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Voice capture options.
/// </summary>
public sealed record VoiceCaptureOptions
{
    public int SampleRate { get; init; } = 16000;
    public int SilenceThresholdMs { get; init; } = 1500;
    public bool PushToTalk { get; init; } = true;
}
