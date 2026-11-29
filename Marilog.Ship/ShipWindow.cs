using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.JSInterop;

namespace Marilog.Ship
{
    /// <summary>
    /// The window has no Windows frame: the app bar in the page is the title bar.
    /// The page asks for move / resize here and Windows does the real work, so snap,
    /// Win+arrows and the taskbar keep working as in any Windows program.
    /// </summary>
    public static class ShipWindow
    {
        /// <summary>Maximized / restored / minimized — the page redraws its maximize button.</summary>
        public static event Action? StateChanged;

        public static bool IsMaximized =>
            System.Windows.Application.Current?.Dispatcher.Invoke(
                () => System.Windows.Application.Current.MainWindow?.WindowState == WindowState.Maximized) ?? false;

        public static void Minimize() => Post(w => w.WindowState = WindowState.Minimized);

        public static void ToggleMaximize() => Post(w =>
            w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);

        public static void Close() => Post(w => w.Close());

        /// <summary>Window background behind the page (seen while loading and resizing).</summary>
        public static void SetBackground(string hexColor) => Post(w =>
        {
            if (new BrushConverter().ConvertFromString(hexColor) is SolidColorBrush brush)
                w.Background = brush;
        });

        internal static void RaiseStateChanged() => StateChanged?.Invoke();

        // ── Called from index.html ───────────────────────────────────────────────

        [JSInvokable]
        public static void BeginDrag() => Post(w => SendNonClientDown(w, HTCAPTION));

        [JSInvokable]
        public static void ToggleMaximizeFromPage() => ToggleMaximize();

        [JSInvokable]
        public static void BeginResize(string edge) => Post(w =>
        {
            if (w.WindowState != WindowState.Normal) return;

            var hit = edge switch
            {
                "l" => HTLEFT,
                "r" => HTRIGHT,
                "t" => HTTOP,
                "b" => HTBOTTOM,
                "tl" => HTTOPLEFT,
                "tr" => HTTOPRIGHT,
                "bl" => HTBOTTOMLEFT,
                "br" => HTBOTTOMRIGHT,
                _ => 0
            };
            if (hit != 0) SendNonClientDown(w, hit);
        });

        // ── Maximized = the monitor's work area (not over the taskbar, not past the screen edges) ──

        internal static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_GETMINMAXINFO) return IntPtr.Zero;

            var monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero) return IntPtr.Zero;

            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (!GetMonitorInfo(monitor, ref info)) return IntPtr.Zero;

            var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            mmi.ptMaxPosition.X = info.rcWork.Left - info.rcMonitor.Left;
            mmi.ptMaxPosition.Y = info.rcWork.Top - info.rcMonitor.Top;
            mmi.ptMaxSize.X = info.rcWork.Right - info.rcWork.Left;
            mmi.ptMaxSize.Y = info.rcWork.Bottom - info.rcWork.Top;
            Marshal.StructureToPtr(mmi, lParam, true);

            return IntPtr.Zero;   // not handled: WPF still applies MinWidth / MinHeight
        }

        // ── Private ──────────────────────────────────────────────────────────────

        // InvokeAsync: the page's call returns at once; the move / resize loop runs after it.
        private static void Post(Action<Window> action)
        {
            var app = System.Windows.Application.Current;
            app?.Dispatcher.InvokeAsync(() =>
            {
                if (app.MainWindow is { } window) action(window);
            });
        }

        private static void SendNonClientDown(Window window, int hitTest)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            ReleaseCapture();
            SendMessage(hwnd, WM_NCLBUTTONDOWN, hitTest, IntPtr.Zero);
        }

        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_GETMINMAXINFO = 0x0024;
        private const int HTCAPTION = 2, HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13,
                          HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
        private const int MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved, ptMaxSize, ptMaxPosition, ptMinTrackSize, ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor, rcWork;
            public int dwFlags;
        }

        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);
    }
}