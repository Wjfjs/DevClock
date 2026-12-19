using System.Collections.Generic;

namespace DevClock.Core
{
    /// <summary>시계의 색, 글꼴, 여백. 테마 파일에 없는 항목은 이 기본값을 쓴다.</summary>
    public sealed record Theme(string Id, string Name)
    {
        public const string DefaultId = "default";

        public string Font { get; init; } = "Segoe UI";

        /// <summary>100(얇게)~900(굵게)</summary>
        public int FontWeight { get; init; } = 700;

        public string TextColor { get; init; } = "#FFFFFF";
        public string BackgroundColor { get; init; } = "#000000";

        /// <summary>퍼센트</summary>
        public int BackgroundOpacity { get; init; } = 50;

        public int CornerRadius { get; init; } = 8;
        public int PaddingX { get; init; } = 12;
        public int PaddingY { get; init; } = 4;

        /// <summary>테마를 고를 때 배경을 켤지 여부. 고른 뒤에는 사용자가 바꿀 수 있다.</summary>
        public bool ShowBackground { get; init; }

        public static Theme Default { get; } = new(DefaultId, "기본");

        public static IReadOnlyList<Theme> BuiltIn { get; } = new[]
        {
            Default,
            new Theme("terminal", "터미널")
            {
                Font = "Consolas", TextColor = "#7CFF9B",
                BackgroundColor = "#08100A", BackgroundOpacity = 85, CornerRadius = 2,
                PaddingX = 14, PaddingY = 6, ShowBackground = true
            },
            new Theme("midnight", "미드나이트")
            {
                Font = "Bahnschrift", FontWeight = 600, TextColor = "#8FD8FF",
                BackgroundColor = "#0E1630", BackgroundOpacity = 80, CornerRadius = 14,
                PaddingX = 16, PaddingY = 6, ShowBackground = true
            },
            new Theme("paper", "페이퍼")
            {
                Font = "Cambria", TextColor = "#3A2E22",
                BackgroundColor = "#FAF3E4", BackgroundOpacity = 90, CornerRadius = 4,
                PaddingX = 16, PaddingY = 6, ShowBackground = true
            }
        };

        /// <summary>사용자가 직접 고른 색을 테마 색보다 먼저 쓴다.</summary>
        public string TextColorFor(LookSettings look) => look.TextColor ?? TextColor;
    }
}
