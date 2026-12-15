using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Marilog.Personal
{
    /// <summary>
    /// The window has no Windows frame (same as Marilog.Ship's ShipWindow): the page's app bar is
    /// the title bar. Windows does the real move / resize, so snap, Win+arrows and the taskbar keep working.
    /// </summary>
    internal static class WindowFrame
    {
        public static void BeginDrag(Window window) => SendNonClientDown(window, HTCAPTION);

        public static void BeginResize(Window window, string edge)
        {
            if (window.WindowState != WindowState.Normal) return;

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
            if (hit != 0) SendNonClientDown(window, hit);
        }


        /// <summary>Windows 11 rounds every window's corners, except frameless ones unless asked (no effect on Windows 10).</summary>
        public static void RoundCorners(Window window)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            var preference = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
        }

        // Maximized = the monitor's work area (not over the taskbar, not past the screen edges).
        public static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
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
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2;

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
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}