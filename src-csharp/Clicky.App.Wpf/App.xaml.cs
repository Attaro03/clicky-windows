using System.Windows;
using System.Windows.Interop;
using Clicky.App.Wpf.Services;
using Microsoft.Extensions.Logging;

namespace Clicky.App.Wpf
{
    public partial class App : Application
    {
        private readonly ILoggerFactory _loggerFactory;
        private readonly ILogger<App> _logger;
        private ITrayService? _trayService;
        private IHotkeyService? _hotkeyService;
        private MainWindow? _mainWindow;

        public App()
        {
            _loggerFactory = LoggerFactory.Create(builder => 
                builder.AddConsole().SetMinimumLevel(LogLevel.Information));
            _logger = _loggerFactory.CreateLogger<App>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                _logger.LogInformation("Clicky startet...");

                // Hauptfenster erstellen (unsichtbar)
                _mainWindow = new MainWindow();

                // Services initialisieren
                _hotkeyService = new HotkeyService(_loggerFactory.CreateLogger<HotkeyService>());
                _trayService = new TrayService(
                    _loggerFactory.CreateLogger<TrayService>(),
                    OnActivate,
                    OnExit);

                _trayService.Initialize();

                // Globalen Hotkey registrieren (Standard: Ctrl+Alt+C)
                _hotkeyService.RegisterHotkey(
                    id: 1,
                    modifiers: KeyModifiers.Control | KeyModifiers.Alt,
                    key: Key.C,
                    onPressed: OnActivate);

                _logger.LogInformation("Clicky läuft im Hintergrund. Drücken Sie Ctrl+Alt+C oder klicken Sie auf das Tray-Icon.");
                _trayService?.ShowNotification("Clicky gestartet", "Drücken Sie Ctrl+Alt+C zum Aktivieren");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Kritischer Fehler beim Starten von Clicky");
                MessageBox.Show($"Fehler beim Starten: {ex.Message}", "Clicky Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        private void OnActivate()
        {
            try
            {
                _logger.LogDebug("Clicky aktiviert");
                
                // TODO: SmartActionWorkflow starten
                // 1. Voice Capture oder Text-Input
                // 2. UIExplorer ausführen
                // 3. LLM Decision
                // 4. Action Runner
                
                _trayService?.ShowNotification("Clicky aktiv", "Verarbeitung wird gestartet...");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler bei Aktivierung");
                _trayService?.ShowNotification("Fehler", ex.Message);
            }
        }

        private void OnExit()
        {
            _logger.LogInformation("Clicky wird beendet...");
            
            _hotkeyService?.Dispose();
            _trayService?.Dispose();
            
            Shutdown(0);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _hotkeyService?.Dispose();
            _trayService?.Dispose();
            _loggerFactory.Dispose();
            
            base.OnExit(e);
        }
    }
}
