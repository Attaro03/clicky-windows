using System.Runtime.InteropServices;

namespace Clicky.UIAutomation;

/// <summary>
/// Native Win32-Funktionen für Fenster-Operationen.
/// </summary>
public interface INativeWindowService
{
    /// <summary>
    /// Gibt das Handle des Vordergrundfensters zurück.
    /// </summary>
    IntPtr GetForegroundWindowHandle();
    
    /// <summary>
    /// Bringt ein Fenster in den Vordergrund.
    /// </summary>
    bool SetForegroundWindow(IntPtr hwnd);
    
    /// <summary>
    /// Gibt den Titel eines Fensters zurück.
    /// </summary>
    string? GetWindowTitle(IntPtr hwnd);
    
    /// <summary>
    /// Gibt den Prozessnamen eines Fensters zurück.
    /// </summary>
    string? GetWindowProcessName(IntPtr hwnd);
    
    /// <summary>
    /// Gibt die Prozess-ID eines Fensters zurück.
    /// </summary>
    int GetWindowProcessId(IntPtr hwnd);
    
    /// <summary>
    /// Gibt die Position und Größe eines Fensters zurück.
    /// </summary>
    RectDto GetWindowBounds(IntPtr hwnd);
}
