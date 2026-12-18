namespace DevClock.Core
{
    public sealed class LookSettings
    {
        public const int MinFontSize = 16;
        public const int MaxFontSize = 300;
        public const int DefaultFontSize = 48;

        public int FontSize { get; set; } = DefaultFontSize;
        public bool Background { get; set; }
    }

    public sealed class AppSettings
    {
        public const int CurrentSchemaVersion = 1;

        public TimeSettings Time { get; set; } = new TimeSettings();
        public LookSettings Look { get; set; } = new LookSettings();
        public PositionSettings Position { get; set; } = new PositionSettings();
    }
}
