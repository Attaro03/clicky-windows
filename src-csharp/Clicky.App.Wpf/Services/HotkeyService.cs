using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Clicky.App.Wpf.Services
{
    public interface IHotkeyService : IDisposable
    {
        void RegisterHotkey(int id, KeyModifiers modifiers, Key key, Action onPressed);
        void UnregisterHotkey(int id);
    }

    [Flags]
    public enum KeyModifiers
    {
        None = 0x0000,
        Alt = 0x0001,
        Control = 0x0002,
        Shift = 0x0004,
        Win = 0x0008
    }

    public class HotkeyService : IHotkeyService
    {
        private readonly ILogger<HotkeyService> _logger;
        private readonly Dictionary<int, Action> _callbacks = new();
        private bool _disposed;

        public HotkeyService(ILogger<HotkeyService> logger)
        {
            _logger = logger;
        }

        public void RegisterHotkey(int id, KeyModifiers modifiers, Key key, Action onPressed)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(HotkeyService));

            var virtualKeyCode = KeyInterop.VirtualKeyFromKey(key);
            var success = RegisterHotKey(IntPtr.Zero, id, (uint)modifiers, (uint)virtualKeyCode);

            if (!success)
            {
                var error = Marshal.GetLastWin32Error();
                _logger.LogError("Konnte Hotkey {Id} nicht registrieren. Win32 Fehler: {Error}", id, error);
                throw new InvalidOperationException($"Konnte Hotkey nicht registrieren. Fehler: {error}");
            }

            _callbacks[id] = onPressed;
            _logger.LogInformation("Hotkey {Id} registriert: {Modifiers}+{Key}", id, modifiers, key);
        }

        public void UnregisterHotkey(int id)
        {
            if (_disposed) return;

            UnregisterHotKey(IntPtr.Zero, id);
            _callbacks.Remove(id);
            _logger.LogInformation("Hotkey {Id} deregistriert", id);
        }

        public void ProcessHotkey(int id)
        {
            if (_callbacks.TryGetValue(id, out var callback))
            {
                try
                {
                    callback();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fehler bei Hotkey-Ausführung für ID {Id}", id);
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;

            foreach (var id in _callbacks.Keys.ToList())
            {
                UnregisterHotKey(IntPtr.Zero, id);
            }

            _callbacks.Clear();
            _logger.LogInformation("Hotkey-Service beendet");
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
