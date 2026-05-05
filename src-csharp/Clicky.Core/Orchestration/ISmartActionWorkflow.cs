namespace Clicky.Core.Orchestration;

using Clicky.Core.Models;

/// <summary>
/// Orchestrates the smart action workflow.
/// </summary>
public interface ISmartActionWorkflow
{
    Task<WorkflowResult> ExecuteAsync(
        UserIntent intent,
        CancellationToken cancellationToken = default);
}

public sealed record WorkflowResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<ActionResult> ActionResults { get; init; } = [];
    public int RecaptureCount { get; init; }
}
