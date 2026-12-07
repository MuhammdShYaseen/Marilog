using Marilog.Ship.Data;
using Velopack;

namespace Marilog.Ship
{
    // Fully qualified: inside Marilog.*, "Application" resolves to the Marilog.Application namespace.
    public partial class App : System.Windows.Application
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // First thing, before any window: the installer and the updater start the program with
            // special arguments, handled here (then the process ends). A downloaded update is installed here too.
            VelopackApp.Build()
                .OnAfterInstallFastCallback(_ => ShipDatabase.ShareDataFolder())
                .Run();

            var app = new App();
            app.InitializeComponent();   // keeps StartupUri="MainWindow.xaml"
            app.Run();
        }
    }
}