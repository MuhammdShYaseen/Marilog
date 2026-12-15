namespace Marilog.Personal
{
    // No XAML in this project: the XAML compiler fails here (it loads every reference, ASP.NET Core included).
    // Fully qualified: inside Marilog.*, "Application" resolves to the Marilog.Application namespace.
    public sealed class App : System.Windows.Application
    {
        [STAThread]
        private static void Main()
        {
            // Velopack goes here, first thing (step 4), as in Marilog.Ship.
            var app = new App();
            app.Run(new MainWindow());
        }
    }
}