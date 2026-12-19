using System;
using System.Collections.Generic;

namespace DevClock.Core
{
    public enum TimeFormat { Hour12, Hour24 }

    public enum PeriodLabel { Korean, English, None }

    public sealed class TimeSettings
    {
        public TimeFormat Format { get; set; } = TimeFormat.Hour12;
        public PeriodLabel PeriodLabel { get; set; } = PeriodLabel.Korean;

        /// <summary>시각을 표시할 진법. 날짜에는 쓰지 않는다.</summary>
        public int Radix { get; set; } = Core.Radix.Default;

        public bool ShowSeconds { get; set; }
        public bool ShowDate { get; set; }
        public bool ShowWeekday { get; set; }

        /// <summary>마지막으로 전원을 켠 뒤의 시간</summary>
        public bool ShowUptime { get; set; }

        public IReadOnlyList<WorldClock> WorldClocks { get; set; } = Array.Empty<WorldClock>();
    }
}
