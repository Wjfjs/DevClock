using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using DevClock.Core;

namespace DevClock.App
{
    internal static class NativeMethods
    {
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;
        private const int WsMaximize = 0x01000000;
        private const int WsCaption = 0x00C00000;
        private const int WsThickFrame = 0x00040000;
        private const int WsExTransparent = 0x00000020;
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;

        private const uint MonitorDefaultToNearest = 2;
        private const uint DwmwaCloaked = 14;
        private const uint GwHwndPrev = 3;
        private const uint EventSystemForeground = 0x0003;
        private const uint WinEventOutOfContext = 0x0000;
        private static readonly IntPtr HwndTopmost = new IntPtr(-1);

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

        internal delegate void WinEventProc(
            IntPtr hook, uint eventType, IntPtr window, int objectId, int childId, uint thread, uint time);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr SetWinEventHook(
            uint eventMin, uint eventMax, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetClassNameW(IntPtr window, [Out] char[] name, int size);

        [return: MarshalAs(UnmanagedType.Bool)]
        private delegate bool WindowEnumProc(IntPtr window, IntPtr data);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(WindowEnumProc callback, IntPtr data);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("dwmapi.dll", ExactSpelling = true)]
        private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out int value, int size);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern ulong GetTickCount64();

        /// <summary>Windows가 시작된 뒤의 시간. 절전 시간을 포함한다.</summary>
        internal static TimeSpan SinceKernelStart() => TimeSpan.FromMilliseconds(GetTickCount64());

        /// <summary>활성 창이 바뀔 때마다 이 스레드에서 호출한다. 실패하면 0을 돌려준다.</summary>
        internal static IntPtr WatchForeground(WinEventProc callback) =>
            SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero, callback, 0, 0, WinEventOutOfContext);

        internal static void StopWatching(IntPtr hook)
        {
            if (hook != IntPtr.Zero) UnhookWinEvent(hook);
        }

        /// <summary>겹쳐 있는 작업 표시줄이 더 앞에 있을 때만 창을 올린다. 메뉴 같은 다른 창은 가리지 않는다.</summary>
        internal static void RaiseAboveTaskbar(IntPtr window)
        {
            if (!GetWindowRect(window, out var own)) return;
            for (var above = GetWindow(window, GwHwndPrev); above != IntPtr.Zero; above = GetWindow(above, GwHwndPrev))
            {
                if (!IsTaskbar(above) || !GetWindowRect(above, out var bar) || !Overlaps(own, bar)) continue;
                SetWindowPos(window, HwndTopmost, 0, 0, 0, 0, SwpNoSize | SwpNoMove | SwpNoActivate);
                return;
            }
        }

        private static bool IsTaskbar(IntPtr window) =>
            GetClassName(window) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";

        private static string GetClassName(IntPtr window)
        {
            var buffer = new char[64];
            return new string(buffer, 0, GetClassNameW(window, buffer, buffer.Length));
        }

        /// <summary>화면에 보이는 창을 앞에 있는 것부터 하나씩 읽는다.</summary>
        internal static IEnumerable<WindowInfo> GetVisibleWindows(IntPtr except)
        {
            var handles = new List<IntPtr>();
            WindowEnumProc callback = (window, _) =>
            {
                handles.Add(window);
                return true;
            };
            EnumWindows(callback, IntPtr.Zero);
            GC.KeepAlive(callback);

            foreach (var window in handles)
            {
                if (window == except || !IsWindowVisible(window) || IsIconic(window)) continue;
                // 그래픽 카드 프로그램 등이 화면 전체에 띄워 두는 투명한 창은 앱으로 보지 않는다.
                if ((GetWindowLongW(window, GwlExStyle) & (WsExTransparent | WsExNoActivate)) != 0) continue;
                // 다른 가상 데스크톱의 창이나 멈춰 있는 스토어 앱은 보이는 것으로 나오지만 실제로는 가려져 있다.
                if (DwmGetWindowAttribute(window, DwmwaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0) continue;
                if (!GetWindowRect(window, out var rect)) continue;
                var style = GetWindowLongW(window, GwlStyle);
                yield return new WindowInfo(rect.ToPixelRect(), GetClassName(window),
                    IsMaximized: (style & WsMaximize) != 0,
                    HasFrame: (style & WsCaption) == WsCaption || (style & WsThickFrame) != 0);
            }
        }

        /// <summary>창이 있는 모니터의 전체 영역과 작업 영역. 읽을 수 없으면 null을 돌려준다.</summary>
        internal static (PixelRect Monitor, PixelRect Work)? GetMonitorOf(IntPtr window)
        {
            var info = new MonitorInfoEx { Size = Marshal.SizeOf<MonitorInfoEx>() };
            return GetMonitorInfoW(MonitorFromWindow(window, MonitorDefaultToNearest), ref info)
                ? (info.Monitor.ToPixelRect(), info.Work.ToPixelRect())
                : null;
        }

        private static bool Overlaps(Rect a, Rect b) =>
            a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

        /// <summary>Alt+Tab에서 숨기고, 클릭해도 사용 중인 창의 포커스를 빼앗지 않게 한다.</summary>
        internal static void MakeOverlay(IntPtr window) =>
            SetWindowLongW(window, GwlExStyle,
                GetWindowLongW(window, GwlExStyle) | WsExToolWindow | WsExNoActivate);

        /// <summary>마우스 클릭이 창을 지나 뒤의 창으로 가게 한다.</summary>
        internal static void SetClickThrough(IntPtr window, bool enabled)
        {
            var style = GetWindowLongW(window, GwlExStyle);
            var wanted = enabled ? style | WsExTransparent : style & ~WsExTransparent;
            if (wanted != style) SetWindowLongW(window, GwlExStyle, wanted);
        }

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
