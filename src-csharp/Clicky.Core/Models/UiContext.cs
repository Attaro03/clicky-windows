namespace Clicky.Core.Models;

/// <summary>
/// Represents the captured UI context of a window.
/// </summary>
public sealed record UiContext
{
    public required string CaptureId { get; init; }
    public required DateTimeOffset CapturedAt { get; init; }
    public required WindowRef Window { get; init; }
    public required IReadOnlyList<UiElementRef> Elements { get; init; }
    public required IReadOnlyList<UiElementRef> NamelessElements { get; init; }
}

/// <summary>
/// Reference to a window.
/// </summary>
public sealed record WindowRef
{
    public required IntPtr Hwnd { get; init; }
    public string? Title { get; init; }
    public string? ProcessName { get; init; }
    public RectDto Bounds { get; init; }
}

/// <summary>
/// Reference to a UI element.
/// </summary>
public sealed record UiElementRef
{
    public required string Id { get; init; }              // interne stabile ID: e001, e002
    public string? OverlayId { get; init; }               // sichtbare ID: 1, 2, 3
    public required string ControlType { get; init; }     // Button, Edit, MenuItem
    public string? Name { get; init; }
    public string? AutomationId { get; init; }
    public string? HelpText { get; init; }
    public RectDto Bounds { get; init; }
    public bool IsEnabled { get; init; }
    public bool IsOffscreen { get; init; }
    public double Score { get; init; }                    // Ranking für Prompt-Kürzung
}

/// <summary>
/// Rectangle representation.
/// </summary>
public readonly record struct RectDto(double X, double Y, double Width, double Height)
{
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;
}
