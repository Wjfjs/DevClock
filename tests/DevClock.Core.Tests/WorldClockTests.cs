using System;
using System.Linq;
using Xunit;

namespace DevClock.Core.Tests
{
    public class WorldClockTests
    {
        private static readonly TimeZoneInfo Korea = TimeZoneInfo.FindSystemTimeZoneById("Korea Standard Time");

        private static string[] Format(DateTime koreanTime, TimeSettings settings, params WorldClock[] clocks)
        {
            settings.WorldClocks = clocks;
            return WorldClock.Format(TimeZoneInfo.ConvertTimeToUtc(koreanTime, Korea), Korea, settings).ToArray();
        }

        private static TimeSettings Hour24 => new() { Format = TimeFormat.Hour24 };
        private static WorldClock City(string name) => WorldClock.Cities.Single(c => c.Name == name);

        [Fact] // W5
        public void 다른_도시의_시각을_표시한다() =>
            Assert.Equal(new[] { "런던 06:05", "뉴욕 01:05" },
                Format(new DateTime(2026, 12, 18, 15, 5, 0), Hour24, City("런던"), City("뉴욕")));

        [Fact] // W6
        public void 날짜가_다르면_함께_표시한다()
        {
            Assert.Equal(new[] { "로스앤젤레스 전날 22:05" },
                Format(new DateTime(2026, 12, 18, 15, 5, 0), Hour24, City("로스앤젤레스")));
            Assert.Equal(new[] { "시드니 다음 날 01:30" },
                Format(new DateTime(2026, 12, 18, 23, 30, 0), Hour24, City("시드니")));
        }

        [Fact] // W7
        public void 서머타임을_반영한다() =>
            Assert.Equal(new[] { "뉴욕 02:05" }, Format(new DateTime(2026, 7, 18, 15, 5, 0), Hour24, City("뉴욕")));

        [Fact] // W8
        public void 없는_시간대는_그_줄만_제외한다() =>
            Assert.Equal(new[] { "도쿄 15:05" },
                Format(new DateTime(2026, 12, 18, 15, 5, 0), Hour24, new WorldClock("없음", "없음"), City("도쿄")));

        [Fact] // W10
        public void 시각_형식은_따르고_진법과_초는_따르지_않는다() =>
            Assert.Equal(new[] { "런던 오전 6:05" },
                Format(new DateTime(2026, 12, 18, 15, 5, 9),
                    new TimeSettings { Radix = 2, ShowSeconds = true }, City("런던")));

        [Fact]
        public void 주요_도시의_시간대가_모두_Windows에_있다() =>
            Assert.All(WorldClock.Cities, c => Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(c.ZoneId)));

        [Theory] // W14
        [InlineData("(UTC-08:00) Pacific Time (US & Canada)", "Pacific Time")]
        [InlineData("(UTC+00:00) Dublin, Edinburgh, Lisbon, London", "Dublin")]
        [InlineData("(UTC+09:00) 서울", "서울")]
        [InlineData("(UTC) Coordinated Universal Time", "Coordinated Universa")]
        [InlineData("", "Zone ID")]
        public void 시간대_이름에서_짧은_이름을_만든다(string displayName, string expected)
        {
            var zone = TimeZoneInfo.CreateCustomTimeZone("Zone ID", TimeSpan.Zero, displayName, "");

            Assert.Equal(new WorldClock("Zone ID", expected), WorldClock.FromZone(zone));
        }

        [Theory]
        [InlineData("런던", true)]
        [InlineData("12345678901234567890", true)]
        [InlineData("123456789012345678901", false)]
        [InlineData("  ", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        [InlineData("두\n줄", false)]
        public void 이름이_쓸_수_있는지_확인한다(string? name, bool expected) =>
            Assert.Equal(expected, WorldClock.IsValidName(name));
    }
}
