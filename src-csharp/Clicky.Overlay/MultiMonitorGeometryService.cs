namespace Clicky.Overlay;

/// <summary>
/// Implementierung des Multi-Monitor-Geometrie-Services mit Win32-APIs.
/// Berücksichtigt DPI-Skalierung pro Monitor.
/// </summary>
public sealed class MultiMonitorGeometryService : IMultiMonitorGeometryService
{
    public RectDto GetVirtualScreenBounds()
    {
        // TODO: Win32 API: GetSystemMetrics(SM_XVIRTUALSCREEN), SM_YVIRTUALSCREEN, SM_CXVIRTUALSCREEN, SM_CYVIRTUALSCREEN
        throw new NotImplementedException("Erfordert Win32-Implementierung auf Windows.");
    }

    public RectDto GetMonitorBoundsForWindow(IntPtr hwnd)
    {
        // TODO: Win32 API: MonitorFromWindow + GetMonitorInfo
        throw new NotImplementedException("Erfordert Win32-Implementierung auf Windows.");
    }

    public IReadOnlyList<MonitorInfo> GetAllMonitors()
    {
        // TODO: Win32 API: EnumDisplayMonitors + GetMonitorInfoW
        throw new NotImplementedException("Erfordert Win32-Implementierung auf Windows.");
    }

    /// <summary>
    /// Ermittelt die DPI-Skalierung für einen Monitor.
    /// </summary>
    public (double scaleX, double scaleY) GetDpiForMonitor(IntPtr hmonitor)
    {
        // TODO: Win32 API: GetDpiForMonitor aus shlwapi.dll
        throw new NotImplementedException("Erfordert Win32-Implementierung auf Windows.");
    }
};
