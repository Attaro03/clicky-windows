namespace Clicky.Overlay;

/// <summary>
/// Service für Screenshots von Fenstern oder Monitoren.
/// </summary>
public sealed class ScreenshotService : IDisposable
{
    private readonly IMultiMonitorGeometryService _geometryService;

    public ScreenshotService(IMultiMonitorGeometryService geometryService)
    {
        _geometryService = geometryService;
    }

    /// <summary>
    /// Erstellt einen Screenshot des angegebenen Fenster-Handles.
    /// </summary>
    public async Task<ScreenshotResult> CaptureWindowAsync(IntPtr hwnd, CancellationToken cancellationToken = default)
    {
        await Task.Yield(); // Platzhalter für Win32-Implementierung

        // TODO: Implementierung mit Win32 GDI+ oder Windows.Graphics.Capture API
        // 1. Fensterbounds ermitteln
        // 2. Device Context holen
        // 3. Bitmap erstellen
        // 4. In Speicher schreiben

        throw new NotImplementedException("Screenshot-Capture erfordert Windows-spezifische APIs (GDI+/Windows.Graphics.Capture).");
    }

    /// <summary>
    /// Erstellt einen Screenshot eines bestimmten Bildschirmbereichs.
    /// </summary>
    public async Task<ScreenshotResult> CaptureRegionAsync(RectDto region, CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        // TODO: Region-Capture implementieren
        throw new NotImplementedException("Region-Capture erfordert Windows-spezifische APIs.");
    }

    /// <summary>
    /// Erstellt einen Screenshot des gesamten virtuellen Desktops (alle Monitore).
    /// </summary>
    public async Task<ScreenshotResult> CaptureVirtualScreenAsync(CancellationToken cancellationToken = default)
    {
        await Task.Yield();

        // TODO: VirtualScreen-Capture implementieren
        throw new NotImplementedException("VirtualScreen-Capture erfordert Windows-spezifische APIs.");
    }

    public void Dispose() { }
}

/// <summary>
/// Ergebnis eines Screenshot-Captures
/// </summary>
public sealed record ScreenshotResult
{
    public required string FilePath { get; init; }
    public required byte[] ImageData { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required RectDto CapturedRegion { get; init; }
    public required DateTimeOffset CapturedAt { get; init; }
};

/// <summary>
/// Interface für Multi-Monitor-Geometrie
/// </summary>
public interface IMultiMonitorGeometryService
{
    RectDto GetVirtualScreenBounds();
    RectDto GetMonitorBoundsForWindow(IntPtr hwnd);
    IReadOnlyList<MonitorInfo> GetAllMonitors();
}

/// <summary>
/// Monitor-Informationen
/// </summary>
public sealed record MonitorInfo
{
    public required int Index { get; init; }
    public required RectDto Bounds { get; init; }
    public required RectDto WorkArea { get; init; }
    public required bool IsPrimary { get; init; }
    public required string DeviceName { get; init; }
    public required double DpiScaleX { get; init; }
    public required double DpiScaleY { get; init; }
};
