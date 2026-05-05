namespace Clicky.Core.Models;

/// <summary>
/// Quality assessment of a UI context.
/// </summary>
public sealed record UiContextQuality
{
    public required bool IsUsableForTextOnlyLlm { get; init; }
    public required bool RequiresVisionFallback { get; init; }
    public required string Reason { get; init; }
    public double SemanticDensity { get; init; }
}

/// <summary>
/// Options for UI capture.
/// </summary>
public sealed record UiCaptureOptions
{
    public int MaxElements { get; init; } = 60;
    public bool IncludeEditValues { get; init; } = false;
    public int CaptureTimeoutMs { get; init; } = 1200;
}

/// <summary>
/// User intent representation.
/// </summary>
public sealed record UserIntent
{
    public required string Text { get; init; }
    public string? Source { get; init; } // "voice", "text"
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// LLM decision model.
/// </summary>
public sealed record LlmDecision
{
    public required IReadOnlyList<LlmAction> Actions { get; init; }
    public double Confidence { get; init; }
    public string? Reason { get; init; }
}

/// <summary>
/// Single action within an action plan.
/// </summary>
public sealed record LlmAction
{
    public required string Action { get; init; } // click, double_click, type, hotkey, none
    public string? Id { get; init; }
    public string? OverlayId { get; init; }
    public string? Text { get; init; }
    public IReadOnlyList<string> Keys { get; init; } = [];
    public string After { get; init; } = "continue"; // continue, recapture, stop
}

/// <summary>
/// Result of an action execution.
/// </summary>
public sealed record ActionResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ExecutedAction { get; init; }

    public static ActionResult SuccessResult(string? executedAction = null) =>
        new() { Success = true, ExecutedAction = executedAction };

    public static ActionResult Failure(string errorMessage) =>
        new() { Success = false, ErrorMessage = errorMessage };
}
