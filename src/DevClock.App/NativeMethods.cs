using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using DevClock.Core;

namespace DevClock.App
{
    internal static class NativeMethods
    {
        private const int GwlExStyle = -20;
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;

        internal const uint MonitorInfoPrimary = 1;
        internal const uint GetDeviceInterfaceName = 1;

        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            public int Left, Top, Right, Bottom;

            public PixelRect ToPixelRect() => new PixelRect(Left, Top, Right - Left, Bottom - Top);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct MonitorInfoEx
        {
            public int Size;
            public Rect Monitor;
            public Rect Work;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct DisplayDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public uint StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [return: MarshalAs(UnmanagedType.Bool)]
        internal delegate bool MonitorEnumProc(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfoEx info);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool EnumDisplayDevicesW(
            string device, uint index, ref DisplayDevice result, uint flags);

        [DllImport("shcore.dll")]
        internal static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

        // 확장 스타일은 64비트에서도 32비트 값이라 Ptr 버전이 필요 없다.
        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern int GetWindowLongW(IntPtr window, int index);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern int SetWindowLongW(IntPtr window, int index, int value);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out Point point);

        /// <summary>Alt+Tab에서 숨기고, 클릭해도 사용 중인 창의 포커스를 빼앗지 않게 한다.</summary>
        internal static void MakeOverlay(IntPtr window) =>
            SetWindowLongW(window, GwlExStyle,
                GetWindowLongW(window, GwlExStyle) | WsExToolWindow | WsExNoActivate);

        internal static void MoveWindow(IntPtr window, PixelPoint to)
        {
            if (!SetWindowPos(window, IntPtr.Zero, to.X, to.Y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate))
                throw new Win32Exception();
        }

        internal static PixelRect GetWindowBounds(IntPtr window)
        {
            if (!GetWindowRect(window, out var rect)) throw new Win32Exception();
            return rect.ToPixelRect();
        }

        /// <summary>잠금 화면처럼 커서를 읽을 수 없는 상태면 null을 돌려준다.</summary>
        internal static PixelPoint? GetCursor() =>
            GetCursorPos(out var point) ? new PixelPoint(point.X, point.Y) : null;
    }
}
