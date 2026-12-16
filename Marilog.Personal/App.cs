using System.Diagnostics;
using System.Runtime.InteropServices;
using Velopack;

namespace Marilog.Personal
{
    // No XAML in this project: the XAML compiler fails here (it loads every reference, ASP.NET Core included).
    // Fully qualified: inside Marilog.*, "Application" resolves to the Marilog.Application namespace.
    public sealed class App : System.Windows.Application
    {
        [STAThread]
        private static void Main()
        {
            // First thing, before any window (as in Marilog.Ship): the installer and the updater start the
            // program with special arguments, handled here (then the process ends). A downloaded update
            // is installed here too.
            VelopackApp.Build().Run();

            // One copy per Windows user: a second one would run a second API and the same background jobs
            // on the same database. Opening Marilog again shows the window that is already open.
            using var instance = new Mutex(initiallyOwned: true, @"Local\Marilog.Personal", out var isFirst);
            if (!isFirst)
            {
                ShowRunningCopy();
                return;
            }

            var app = new App();
            app.Run(new MainWindow());
        }

        private static void ShowRunningCopy()
        {
            var current = Process.GetCurrentProcess();
            var running = Process.GetProcessesByName(current.ProcessName)
                .FirstOrDefault(p => p.Id != current.Id && p.MainWindowHandle != IntPtr.Zero);
            if (running is null) return;   // still starting: its window appears by itself

            var window = running.MainWindowHandle;
            if (IsIconic(window)) ShowWindow(window, SW_RESTORE);   // only when minimized: keeps "maximized"
            SetForegroundWindow(window);
        }

        private const int SW_RESTORE = 9;

        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}