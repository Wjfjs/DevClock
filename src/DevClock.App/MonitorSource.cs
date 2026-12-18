using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>Windows에서 현재 연결된 모니터 목록을 읽는다.</summary>
    internal static class MonitorSource
    {
        /// <param name="overTaskbar">작업 표시줄 자리까지 시계를 놓을 영역에 포함할지 여부</param>
        public static IReadOnlyList<MonitorInfo> GetMonitors(bool overTaskbar = false)
        {
            var monitors = new List<MonitorInfo>();
            NativeMethods.MonitorEnumProc callback = (handle, _, _, _) =>
            {
                var info = new NativeMethods.MonitorInfoEx { Size = Marshal.SizeOf<NativeMethods.MonitorInfoEx>() };
                // 읽는 사이에 연결이 끊긴 모니터는 건너뛴다.
                if (NativeMethods.GetMonitorInfoW(handle, ref info))
                {
                    var hasDpi = NativeMethods.GetDpiForMonitor(handle, 0, out var dpi, out _) == 0;
                    monitors.Add(new MonitorInfo(
                        GetDevicePath(info.DeviceName),
                        (info.Flags & NativeMethods.MonitorInfoPrimary) != 0,
                        (overTaskbar ? info.Monitor : info.Work).ToPixelRect(),
                        hasDpi ? dpi / 96.0 : 1.0)
                    {
                        Label = GetLabel(info)
                    });
                }
                return true;
            };
            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
            GC.KeepAlive(callback);
            return monitors;
        }

        private static string GetLabel(NativeMethods.MonitorInfoEx info)
        {
            var bounds = info.Monitor.ToPixelRect();
            return Strings.MonitorLabel(
                info.DeviceName.Replace(@"\\.\DISPLAY", ""), bounds.Width, bounds.Height,
                (info.Flags & NativeMethods.MonitorInfoPrimary) != 0);
        }

        // "\\.\DISPLAY2" 같은 번호는 바뀔 수 있어 모니터 장치의 고유 경로를 쓴다.
        private static string GetDevicePath(string displayName)
        {
            var device = new NativeMethods.DisplayDevice { Size = Marshal.SizeOf<NativeMethods.DisplayDevice>() };
            return NativeMethods.EnumDisplayDevicesW(
                       displayName, 0, ref device, NativeMethods.GetDeviceInterfaceName)
                   && !string.IsNullOrEmpty(device.DeviceId)
                ? device.DeviceId
                : displayName;
        }
    }
}
