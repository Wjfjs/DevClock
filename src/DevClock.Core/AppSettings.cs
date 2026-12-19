namespace DevClock.Core
{
    /// <summary>Auto는 2진법이면 Rows, 아니면 Line이다. Dots는 2진법에서만 쓴다.</summary>
    public enum ClockLayout { Auto, Line, Rows, Dots }

    public enum DigitAnimation { None, Fade, Slide, Flip }

    public sealed class LookSettings
    {
        public const int MinFontSize = 16;
        public const int MaxFontSize = 300;
        public const int DefaultFontSize = 48;

        public const int MinOpacity = 20;
        public const int MaxOpacity = 100;

        public string ThemeId { get; set; } = Theme.DefaultId;

        public int FontSize { get; set; } = DefaultFontSize;

        /// <summary>퍼센트</summary>
        public int Opacity { get; set; } = MaxOpacity;

        /// <summary>"#RRGGBB" 형식. null이면 테마 색을 쓴다.</summary>
        public string? TextColor { get; set; }

        public bool Background { get; set; }
        public ClockLayout Layout { get; set; } = ClockLayout.Auto;
        public DigitAnimation Animation { get; set; } = DigitAnimation.None;
    }

    public sealed class BehaviorSettings
    {
        /// <summary>시계를 클릭하면 뒤의 창이 클릭되게 할지 여부</summary>
        public bool ClickThrough { get; set; }

        public bool HideOnFullscreen { get; set; }
    }

    public sealed class AppSettings
    {
        public const int CurrentSchemaVersion = 1;

        public TimeSettings Time { get; set; } = new TimeSettings();
        public LookSettings Look { get; set; } = new LookSettings();
        public PositionSettings Position { get; set; } = new PositionSettings();
        public BehaviorSettings Behavior { get; set; } = new BehaviorSettings();

        /// <summary>진법에 맞춰 실제로 그릴 모양. Auto는 돌려주지 않는다.</summary>
        public ClockLayout EffectiveLayout
        {
            get
            {
                var isBinary = Time.Radix == 2;
                switch (Look.Layout)
                {
                    case ClockLayout.Auto: return isBinary ? ClockLayout.Rows : ClockLayout.Line;
                    case ClockLayout.Dots when !isBinary: return ClockLayout.Line;
                    default: return Look.Layout;
                }
            }
        }

        public void ChooseRadix(int radix)
        {
            Time.Radix = radix;
            if (radix != 2 && Look.Layout == ClockLayout.Dots) Look.Layout = ClockLayout.Auto;
        }

        public void ChooseLayout(ClockLayout layout)
        {
            Look.Layout = layout;
            if (layout == ClockLayout.Dots) Time.Radix = 2;
        }

        /// <summary>테마의 모습이 그대로 나오도록 직접 고른 색을 지우고 배경을 테마에 맞춘다.</summary>
        public void ChooseTheme(Theme theme)
        {
            Look.ThemeId = theme.Id;
            Look.TextColor = null;
            Look.Background = theme.ShowBackground;
        }

        public void Reset() => ReplaceWith(new AppSettings());

        /// <summary>이 객체를 함께 쓰는 화면들이 바로 새 값을 보도록 내용만 바꾼다.</summary>
        public void ReplaceWith(AppSettings other)
        {
            Time = other.Time;
            Look = other.Look;
            Position = other.Position;
            Behavior = other.Behavior;
        }
    }
}
