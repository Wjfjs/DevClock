using System;

namespace DevClock.Core
{
    /// <summary>화면을 다시 그려야 하는 시점을 계산한다.</summary>
    public static class RefreshSchedule
    {
        public static TimeSpan UntilNext(DateTime now, bool showSeconds)
        {
            var unit = showSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
            return TimeSpan.FromTicks(unit - now.Ticks % unit);
        }
    }
}
