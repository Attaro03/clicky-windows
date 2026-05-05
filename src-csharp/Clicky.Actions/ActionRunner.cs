namespace Clicky.Actions;

using System.Windows.Automation;
using Clicky.Core.Models;

/// <summary>
/// Action runner implementation with UIA preference and input injection fallback.
/// </summary>
public class ActionRunner : IActionRunner
{
    private readonly IInputSimulator _inputSimulator;
    private readonly INativeWindowService _nativeWindowService;
    private readonly ActionRunnerOptions _options;

    public ActionRunner(
        IInputSimulator inputSimulator,
        INativeWindowService nativeWindowService,
        ActionRunnerOptions options)
    {
        _inputSimulator = inputSimulator;
        _nativeWindowService = nativeWindowService;
        _options = options;
    }

    public async Task<ActionResult> ExecuteAsync(
        LlmDecision decision,
        UiContext context,
        CancellationToken cancellationToken = default)
    {
        var originalMousePosition = _inputSimulator.GetCursorPosition();
        var userMovedMouse = false;

        try
        {
            foreach (var action in decision.Actions)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await ExecuteSingleActionAsync(action, context, cancellationToken);

                if (!result.Success)
                    return result;

                // Check if user moved mouse during action
                if (_options.RestoreMousePosition)
                {
                    var currentPosition = _inputSimulator.GetCursorPosition();
                    var distance = Math.Sqrt(
                        Math.Pow(currentPosition.X - originalMousePosition.X, 2) +
                        Math.Pow(currentPosition.Y - originalMousePosition.Y, 2));

                    if (distance > 20)
                        userMovedMouse = true;
                }

                // Stop if recapture is needed
                if (action.After == "recapture" || action.After == "stop")
                    break;
            }

            return ActionResult.SuccessResult(decision.Actions.Last().Action);
        }
        finally
        {
            // Restore mouse position if configured and user didn't intervene
            if (_options.RestoreMousePosition && !userMovedMouse && ShouldRestoreMouse(decision))
            {
                await Task.Delay(_options.RestoreMouseDelayMs, cancellationToken);
                await _inputSimulator.MoveMouseToAsync(
                    originalMousePosition.X,
                    originalMousePosition.Y,
                    cancellationToken);
            }
        }
    }

    private async Task<ActionResult> ExecuteSingleActionAsync(
        LlmAction action,
        UiContext context,
        CancellationToken ct)
    {
        return action.Action.ToLowerInvariant() switch
        {
            "click" => await ExecuteClickAsync(action, context, ct),
            "double_click" => await ExecuteDoubleClickAsync(action, context, ct),
            "type" => await ExecuteTypeAsync(action, context, ct),
            "hotkey" => await ExecuteHotkeyAsync(action, ct),
            "none" => ActionResult.SuccessResult("none"),
            _ => ActionResult.Failure($"Unknown action type: {action.Action}")
        };
    }

    private async Task<ActionResult> ExecuteClickAsync(
        LlmAction action,
        UiContext context,
        CancellationToken ct)
    {
        AutomationElement? element = null;
        IntPtr hwnd = context.Window.Hwnd;

        // Try to find element by ID
        if (!string.IsNullOrWhiteSpace(action.Id))
        {
            element = FindElementById(context.Elements, action.Id);
            if (element is not null)
            {
                hwnd = GetElementWindowHandle(element);
            }
        }

        // Focus window and element before action
        await FocusBeforeActionAsync(element, hwnd, ct);

        // Try InvokePattern first (preferred method)
        if (element is not null)
        {
            var invokePattern = element.GetCurrentPattern(InvokePattern.Pattern) as InvokePattern;
            if (invokePattern is not null)
            {
                try
                {
                    invokePattern.Invoke();
                    return ActionResult.SuccessResult("click_invoke");
                }
                catch
                {
                    // Fallback to coordinate click
                }
            }
        }

        // Fallback: coordinate-based click
        var targetPoint = element is not null
            ? new PointDto(element.Current.BoundingRectangle.X + element.Current.BoundingRectangle.Width / 2,
                          element.Current.BoundingRectangle.Y + element.Current.BoundingRectangle.Height / 2)
            : GetOverlayTargetPoint(action, context);

        if (targetPoint is null)
            return ActionResult.Failure("No valid target for click");

        await _inputSimulator.MoveMouseToAsync(targetPoint.X, targetPoint.Y, ct);
        await _inputSimulator.LeftClickAsync(ct);

        return ActionResult.SuccessResult("click_coordinate");
    }

    private async Task<ActionResult> ExecuteDoubleClickAsync(
        LlmAction action,
        UiContext context,
        CancellationToken ct)
    {
        AutomationElement? element = null;
        IntPtr hwnd = context.Window.Hwnd;

        if (!string.IsNullOrWhiteSpace(action.Id))
        {
            element = FindElementById(context.Elements, action.Id);
            if (element is not null)
            {
                hwnd = GetElementWindowHandle(element);
            }
        }

        await FocusBeforeActionAsync(element, hwnd, ct);

        var targetPoint = element is not null
            ? new PointDto(element.Current.BoundingRectangle.X + element.Current.BoundingRectangle.Width / 2,
                          element.Current.BoundingRectangle.Y + element.Current.BoundingRectangle.Height / 2)
            : GetOverlayTargetPoint(action, context);

        if (targetPoint is null)
            return ActionResult.Failure("No valid target for double_click");

        await _inputSimulator.MoveMouseToAsync(targetPoint.X, targetPoint.Y, ct);
        await _inputSimulator.DoubleClickAsync(ct);

        return ActionResult.SuccessResult("double_click");
    }

    private async Task<ActionResult> ExecuteTypeAsync(
        LlmAction action,
        UiContext context,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(action.Text))
            return ActionResult.Failure("Type action requires text");

        AutomationElement? element = null;
        IntPtr hwnd = context.Window.Hwnd;

        if (!string.IsNullOrWhiteSpace(action.Id))
        {
            element = FindElementById(context.Elements, action.Id);
            if (element is not null)
            {
                hwnd = GetElementWindowHandle(element);
            }
        }

        await FocusBeforeActionAsync(element, hwnd, ct);

        // Try ValuePattern first for edit fields
        if (element is not null)
        {
            var valuePattern = element.GetCurrentPattern(ValuePattern.Pattern) as ValuePattern;
            if (valuePattern is not null)
            {
                try
                {
                    valuePattern.SetValue(action.Text);
                    return ActionResult.SuccessResult("type_value_pattern");
                }
                catch
                {
                    // Fallback to input simulation
                }
            }
        }

        // Fallback: type via input simulator
        await _inputSimulator.TypeTextAsync(action.Text, ct);
        return ActionResult.SuccessResult("type_input");
    }

    private async Task<ActionResult> ExecuteHotkeyAsync(
        LlmAction action,
        CancellationToken ct)
    {
        if (action.Keys.Count == 0)
            return ActionResult.Failure("Hotkey action requires keys");

        await _inputSimulator.HotkeyAsync(action.Keys, ct);
        return ActionResult.SuccessResult("hotkey");
    }

    private async Task FocusBeforeActionAsync(
        AutomationElement? element,
        IntPtr hwnd,
        CancellationToken ct)
    {
        // Bring window to foreground
        _nativeWindowService.SetForegroundWindow(hwnd);
        await Task.Delay(50, ct);

        // Try to set focus on element
        if (element is not null)
        {
            try
            {
                element.SetFocus();
                await Task.Delay(30, ct);
            }
            catch
            {
                // Not fatal - many custom/browser elements refuse SetFocus
                // Runner will fall back to coordinate clicks
            }
        }
    }

    private AutomationElement? FindElementById(IReadOnlyList<UiElementRef> elements, string id)
    {
        // This is a simplified lookup - in production you'd cache AutomationElements
        // or re-query based on stored metadata
        var targetRef = elements.FirstOrDefault(e => e.Id == id);
        if (targetRef is null)
            return null;

        // Re-find the element using UI Automation tree traversal
        // For now, return null to force coordinate-based fallback
        // In production, implement proper element caching/retrieval
        return null;
    }

    private IntPtr GetElementWindowHandle(AutomationElement element)
    {
        try
        {
            return (IntPtr)element.GetCurrentPropertyValue(AutomationElement.NativeWindowHandleProperty);
        }
        catch
        {
            return IntPtr.Zero;
        }
    }

    private PointDto? GetOverlayTargetPoint(LlmAction action, UiContext context)
    {
        if (string.IsNullOrWhiteSpace(action.OverlayId))
            return null;

        var targetElement = context.NamelessElements
            .FirstOrDefault(e => e.OverlayId == action.OverlayId);

        if (targetElement is null)
            return null;

        return new PointDto(targetElement.Bounds.CenterX, targetElement.Bounds.CenterY);
    }

    private bool ShouldRestoreMouse(LlmDecision decision)
    {
        // Don't restore for drag, select, resize, scroll operations
        var restoreActions = new[] { "click", "double_click" };
        return decision.Actions.All(a => restoreActions.Contains(a.Action.ToLowerInvariant()));
    }
}

/// <summary>
/// Configuration options for the action runner.
/// </summary>
public sealed record ActionRunnerOptions
{
    public bool RestoreMousePosition { get; init; } = true;
    public int RestoreMouseDelayMs { get; init; } = 80;
    public bool PreferUiaInvoke { get; init; } = true;
}
