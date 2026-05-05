using System.Windows;

namespace Clicky.App.Wpf
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            // Hauptfenster ist unsichtbar - App läuft im Tray
            this.Hide();
        }
    }
}
