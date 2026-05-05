namespace Clicky.Actions;

using Clicky.Core.Models;

/// <summary>
/// Service for executing actions.
/// </summary>
public interface IActionRunner
{
    Task<ActionResult> ExecuteAsync(
        LlmDecision decision,
        UiContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Safety policy for action evaluation.
/// </summary>
public interface ISafetyPolicy
{
    SafetyDecision Evaluate(
        UserIntent intent,
        LlmDecision decision,
        UiContext context);
}

/// <summary>
/// Safety decision result.
/// </summary>
public sealed record SafetyDecision
{
    public required SafetyDecisionType DecisionType { get; init; }
    public string? Reason { get; init; }
}

/// <summary>
/// Types of safety decisions.
/// </summary>
public enum SafetyDecisionType
{
    Allow,
    RequireConfirmation,
    Deny
}

/// <summary>
/// Input simulator interface for mouse and keyboard input.
/// </summary>
public interface IInputSimulator
{
    Task MoveMouseToAsync(double x, double y, CancellationToken ct);
    Task LeftClickAsync(CancellationToken ct);
    Task DoubleClickAsync(CancellationToken ct);
    Task TypeTextAsync(string text, CancellationToken ct);
    Task HotkeyAsync(IReadOnlyList<string> keys, CancellationToken ct);
    PointDto GetCursorPosition();
}

/// <summary>
/// Point representation.
/// </summary>
public readonly record struct PointDto(double X, double Y);
