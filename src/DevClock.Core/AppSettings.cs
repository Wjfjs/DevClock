namespace DevClock.Core
{
    public sealed class LookSettings
    {
        public const int MinFontSize = 16;
        public const int MaxFontSize = 300;
        public const int DefaultFontSize = 48;

        public const int MinOpacity = 20;
        public const int MaxOpacity = 100;

        public int FontSize { get; set; } = DefaultFontSize;

        /// <summary>퍼센트</summary>
        public int Opacity { get; set; } = MaxOpacity;

        /// <summary>"#RRGGBB" 형식. null이면 기본 색을 쓴다.</summary>
        public string? TextColor { get; set; }

        public bool Background { get; set; }
    }

    public sealed class AppSettings
    {
        public const int CurrentSchemaVersion = 1;

        public TimeSettings Time { get; set; } = new TimeSettings();
        public LookSettings Look { get; set; } = new LookSettings();
        public PositionSettings Position { get; set; } = new PositionSettings();

        /// <summary>이 객체를 함께 쓰는 화면들이 바로 새 값을 보도록 내용만 기본값으로 바꾼다.</summary>
        public void Reset()
        {
            Time = new TimeSettings();
            Look = new LookSettings();
            Position = new PositionSettings();
        }
    }
}
