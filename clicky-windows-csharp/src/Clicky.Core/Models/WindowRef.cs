namespace Clicky.Core.Models;

/// <summary>
/// Referenz auf ein Fenster mit grundlegenden Informationen.
/// </summary>
public sealed record WindowRef
{
    public required IntPtr Hwnd { get; init; }
    public string? Title { get; init; }
    public string? ProcessName { get; init; }
    public int ProcessId { get; init; }
    public RectDto Bounds { get; init; }
}
