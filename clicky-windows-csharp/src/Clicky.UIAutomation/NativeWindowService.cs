using System.Runtime.InteropServices;
using System.Text;
using Clicky.Core.Models;

namespace Clicky.UIAutomation;

/// <summary>
/// Implementierung des NativeWindowService mit Win32-APIs.
/// </summary>
public class NativeWindowService : INativeWindowService
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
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
        if (hwnd == IntPtr.Zero)
            return false;

        return SetForegroundWindow(hwnd);
    }

    public string? GetWindowTitle(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return null;

        var length = GetWindowTextLength(hwnd);
        if (length == 0)
            return null;

        var sb = new StringBuilder(length + 1);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public string? GetWindowProcessName(IntPtr hwnd)
    {
        try
        {
            var pid = GetWindowProcessId(hwnd);
            if (pid <= 0)
                return null;

            using var process = System.Diagnostics.Process.GetProcessById(pid);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    public int GetWindowProcessId(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return 0;

        GetWindowThreadProcessId(hwnd, out uint pid);
        return (int)pid;
    }

    public RectDto GetWindowBounds(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rect))
            return new RectDto(0, 0, 0, 0);

        return new RectDto(
            rect.Left,
            rect.Top,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top);
    }
}
