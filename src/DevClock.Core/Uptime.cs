using System;
using System.Collections.Generic;
using System.Linq;

namespace DevClock.Core
{
    /// <summary>값은 Windows 이벤트 기록의 숫자와 같다.</summary>
    public enum BootType { Full = 0, FastStartup = 1, Hibernation = 2 }

    public sealed record BootRecord(DateTime TimeUtc, BootType Type);

    /// <summary>마지막으로 전원을 켠 뒤의 시간을 구한다.</summary>
    public static class Uptime
    {
        // 켜진 시각은 Windows가 시작되고 조금 뒤에 기록되며, 그 사이 시계가 맞춰질 수 있다.
        private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

        /// <param name="sinceKernelStart">
        /// Windows가 알려 주는 경과 시간. 빠른 시작으로 켜면 0으로 돌아가지 않아, 쓸 만한 기록이 없을 때만 쓴다.
        /// </param>
        public static TimeSpan SincePowerOn(
            IEnumerable<BootRecord> newestFirst, DateTime nowUtc, TimeSpan sinceKernelStart)
        {
            var kernelStart = nowUtc - sinceKernelStart;
            var powerOn = newestFirst.FirstOrDefault(b => b.Type != BootType.Hibernation);
            return powerOn != null && powerOn.TimeUtc >= kernelStart - Tolerance && powerOn.TimeUtc <= nowUtc
                ? nowUtc - powerOn.TimeUtc
                : sinceKernelStart;
        }

        public static string Format(TimeSpan uptime)
        {
            var text = uptime.Minutes + "분";
            if (uptime.TotalHours >= 1) text = uptime.Hours + "시간 " + text;
            if (uptime.TotalDays >= 1) text = uptime.Days + "일 " + text;
            return "켜진 지 " + text;
        }
    }
}
