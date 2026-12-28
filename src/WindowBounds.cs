using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace QuickQuake
{
    // Windows supplies monitor rectangles in device pixels. Keep both coordinates
    // and sizes in that unit, including on a secondary monitor with a different DPI.
    internal static class WindowBounds
    {
        const int GetMinMaxInfo = 0x24;
        const uint Nearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        internal struct RectPx
        {
            public int Left, Top, Right, Bottom;
            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MonitorInfo
        {
            public int Size;
            public RectPx Bounds, Work;
            public int Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Limits
        {
            public int ReservedX, ReservedY;
            public int MaxWidth, MaxHeight, MaxX, MaxY;
            public int MinTrackWidth, MinTrackHeight, MaxTrackWidth, MaxTrackHeight;
        }

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        internal static bool TryMonitor(IntPtr hwnd, out MonitorInfo info)
        {
            info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            return GetMonitorInfo(MonitorFromWindow(hwnd, Nearest), ref info);
        }

        public static void Install(Window window)
        {
            window.SourceInitialized += delegate
            {
                var source = (HwndSource)PresentationSource.FromVisual(window);
                source.AddHook(Constrain);
            };
        }

        static IntPtr Constrain(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            MonitorInfo info;
            if (msg == GetMinMaxInfo && TryMonitor(hwnd, out info))
            {
                var limits = (Limits)Marshal.PtrToStructure(lParam, typeof(Limits));
                limits.MaxX = info.Work.Left - info.Bounds.Left;
                limits.MaxY = info.Work.Top - info.Bounds.Top;
                limits.MaxWidth = info.Work.Width;
                limits.MaxHeight = info.Work.Height;
                Marshal.StructureToPtr(limits, lParam, false);
                handled = true;
            }
            return IntPtr.Zero;
        }
    }
}
