using System.Windows.Forms;
using Microsoft.Extensions.Logging;

namespace Clicky.App.Wpf.Services
{
    public interface ITrayService : IDisposable
    {
        void Initialize();
        void ShowNotification(string title, string message);
        void ShowContextMenu();
    }

    public class TrayService : ITrayService
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _contextMenu;
        private readonly ILogger<TrayService> _logger;
        private readonly Action _onActivate;
        private readonly Action _onExit;
        private bool _disposed;

        public TrayService(
            ILogger<TrayService> logger,
            Action onActivate,
            Action onExit)
        {
            _logger = logger;
            _onActivate = onActivate;
            _onExit = onExit;

            _notifyIcon = new NotifyIcon
            {
                Text = "Clicky - Windows Automation",
                Visible = false
            };

            _contextMenu = BuildContextMenu();
            _notifyIcon.ContextMenuStrip = _contextMenu;
        }

        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip();

            var activateItem = new ToolStripMenuItem("Clicky aktivieren");
            activateItem.Click += (s, e) => _onActivate();
            menu.Items.Add(activateItem);

            menu.Items.Add(new ToolStripSeparator());

            var settingsItem = new ToolStripMenuItem("Einstellungen");
            settingsItem.Enabled = false; // TODO: Settings UI implementieren
            menu.Items.Add(settingsItem);

            menu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Beenden");
            exitItem.Click += (s, e) => _onExit();
            menu.Items.Add(exitItem);

            return menu;
        }

        public void Initialize()
        {
            try
            {
                // Icon aus Ressourcen laden oder Standard verwenden
                _notifyIcon.Icon = SystemIcons.Application;
                _notifyIcon.Visible = true;

                _notifyIcon.MouseClick += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        _onActivate();
                    }
                };

                _logger.LogInformation("Tray-Service initialisiert");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Initialisieren des Tray-Services");
                throw;
            }
        }

        public void ShowNotification(string title, string message)
        {
            if (_disposed) return;

            try
            {
                _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
                _logger.LogDebug("Tray-Benachrichtigung angezeigt: {Title}", title);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Konnte Tray-Benachrichtigung nicht anzeigen");
            }
        }

        public void ShowContextMenu()
        {
            if (_disposed) return;

            try
            {
                _contextMenu.Show(Cursor.Position);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Konnte Kontextmenü nicht anzeigen");
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            _logger.LogInformation("Tray-Service beendet");
        }
    }
}
