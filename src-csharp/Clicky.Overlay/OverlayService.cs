namespace Clicky.Overlay;

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

/// <summary>
/// Overlay service implementation with Win32 click-through support.
/// </summary>
public class OverlayService : IOverlayService
{
    private OverlayWindow? _overlayWindow;

    public async Task<OverlaySession> ShowElementIdsAsync(
        UiContext context,
        OverlayOptions options,
        CancellationToken cancellationToken = default)
    {
        var overlayIdToElementId = new Dictionary<string, string>();
        var overlayCounter = 1;

        // Assign overlay IDs to nameless elements
        foreach (var element in context.NamelessElements)
        {
            if (element.IsEnabled && !element.IsOffscreen)
            {
                var overlayId = overlayCounter.ToString();
                overlayIdToElementId[overlayId] = element.Id;
                
                // Update element with overlay ID (in production, use immutable update)
                overlayCounter++;
            }
        }

        // Create and show overlay window
        _overlayWindow = new OverlayWindow
        {
            Owner = Application.Current.MainWindow
        };

        // Add labels for each element
        foreach (var kvp in overlayIdToElementId)
        {
            var element = context.Elements.First(e => e.Id == kvp.Value);
            var label = new OverlayLabel
            {
                Text = kvp.Key,
                Bounds = element.Bounds
            };
            _overlayWindow.AddLabel(label);
        }

        _overlayWindow.Show();

        // Take screenshot
        var screenshotPath = await TakeScreenshotAsync(context.Window.Bounds, cancellationToken);

        // Hide overlay after capture if configured
        if (options.HideAfterCapture)
        {
            await HideAsync();
        }

        return new OverlaySession
        {
            SessionId = Guid.NewGuid().ToString("N"),
            OverlayIdToElementId = overlayIdToElementId,
            CaptureBounds = context.Window.Bounds,
            ScreenshotPath = screenshotPath
        };
    }

    public Task HideAsync()
    {
        if (_overlayWindow is not null)
        {
            _overlayWindow.Close();
            _overlayWindow = null;
        }

        return Task.CompletedTask;
    }

    private static Task<string> TakeScreenshotAsync(RectDto bounds, CancellationToken ct)
    {
        // In production: implement actual screenshot capture
        // using Graphics.CopyFromScreen or Windows.Graphics.Capture API
        var path = Path.Combine(Path.GetTempPath(), $"clicky_overlay_{Guid.NewGuid():N}.png");
        return Task.FromResult(path);
    }
}

/// <summary>
/// WPF overlay window with Win32 click-through flags.
/// </summary>
public class OverlayWindow : Window
{
    private readonly List<OverlayLabel> _labels = new();

    public OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        Focusable = false;
        
        // Set full screen
        WindowState = WindowState.Maximized;
    }

    public void AddLabel(OverlayLabel label)
    {
        _labels.Add(label);
        // In production: add label to visual tree
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;

        // Apply Win32 extended styles for click-through
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();

        exStyle |= WS_EX_LAYERED;
        exStyle |= WS_EX_TRANSPARENT;
        exStyle |= WS_EX_TOOLWINDOW;
        exStyle |= WS_EX_NOACTIVATE;

        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));

        SetWindowPos(
            hwnd,
            IntPtr.Zero,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_FRAMECHANGED);
    }

    #region Win32 P/Invoke

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_FRAMECHANGED = 0x0020;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    #endregion
}

/// <summary>
/// Label displayed on the overlay.
/// </summary>
public class OverlayLabel
{
    public required string Text { get; init; }
    public required RectDto Bounds { get; init; }
}

/// <summary>
/// Options for overlay display.
/// </summary>
public sealed record OverlayOptions
{
    public int LabelSize { get; init; } = 22;
    public string ScreenshotMode { get; init; } = "FocusedWindow";
    public bool HideAfterCapture { get; init; } = true;
}
