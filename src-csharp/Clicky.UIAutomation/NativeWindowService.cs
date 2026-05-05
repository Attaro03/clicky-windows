namespace Clicky.UIAutomation;

using System.Windows.Automation;
using Clicky.Core.Models;

/// <summary>
/// Native window service implementation using Win32 APIs.
/// </summary>
public class NativeWindowService : INativeWindowService
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public IntPtr GetForegroundWindowHandle()
    {
        return GetForegroundWindow();
    }

    public bool SetForegroundWindow(IntPtr hwnd)
    {
        return SetForegroundWindow(hwnd);
    }

    public string? GetWindowTitle(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return null;

        var length = GetWindowTextLength(hwnd);
        if (length == 0)
            return null;

        var sb = new System.Text.StringBuilder(length + 1);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public string? GetProcessName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return null;

        GetWindowThreadProcessId(hwnd, out uint processId);
        
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    public RectDto GetWindowBounds(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return new RectDto(0, 0, 0, 0);

        if (!GetWindowRect(hwnd, out RECT rect))
            return new RectDto(0, 0, 0, 0);

        return new RectDto(
            rect.Left,
            rect.Top,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top);
    }
}
