namespace DevClock.Core
{
    public enum TimeFormat { Hour12, Hour24 }

    public enum PeriodLabel { Korean, English, None }

    public sealed class TimeSettings
    {
        public TimeFormat Format { get; set; } = TimeFormat.Hour12;
        public PeriodLabel PeriodLabel { get; set; } = PeriodLabel.Korean;
        public bool ShowSeconds { get; set; }
        public bool ShowDate { get; set; }
        public bool ShowWeekday { get; set; }
    }
}
