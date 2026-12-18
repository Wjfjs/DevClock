using System;
using System.Globalization;
using Xunit;

namespace DevClock.Core.Tests
{
    public class TimeFormatterTests
    {
        private static string Format(string time, TimeFormat format, PeriodLabel label, bool seconds = false) =>
            ClockFace.Create(
                DateTime.Parse("2026-12-18T" + time, CultureInfo.InvariantCulture),
                new TimeSettings { Format = format, PeriodLabel = label, ShowSeconds = seconds }).ToString();

        [Theory]
        [InlineData("00:00", "오전 12:00")] // F1
        [InlineData("12:00", "오후 12:00")] // F2
        [InlineData("11:59", "오전 11:59")] // F3
        [InlineData("23:59", "오후 11:59")]
        public void 한국어_12시간_형식으로_표시한다(string time, string expected) =>
            Assert.Equal(expected, Format(time, TimeFormat.Hour12, PeriodLabel.Korean));

        [Theory]
        [InlineData("00:00", "12:00 AM")] // F4
        [InlineData("12:00", "12:00 PM")]
        public void 영어_표기는_시각_뒤에_둔다(string time, string expected) =>
            Assert.Equal(expected, Format(time, TimeFormat.Hour12, PeriodLabel.English));

        [Fact] // F5
        public void 표기를_끄면_12시간_시각만_표시한다() =>
            Assert.Equal("3:05", Format("15:05", TimeFormat.Hour12, PeriodLabel.None));

        [Theory]
        [InlineData("00:00", "00:00")] // F6
        [InlineData("09:05", "09:05")]
        [InlineData("15:05", "15:05")] // F7: 오전/오후 설정은 무시
        public void 형식이_24시간이면_표기_없이_두_자리로_표시한다(string time, string expected) =>
            Assert.Equal(expected, Format(time, TimeFormat.Hour24, PeriodLabel.Korean));

        [Theory]
        [InlineData(TimeFormat.Hour12, "오후 3:05:09")] // F8
        [InlineData(TimeFormat.Hour24, "15:05:09")]
        public void 초를_켜면_초까지_표시한다(TimeFormat format, string expected) =>
            Assert.Equal(expected, Format("15:05:09", format, PeriodLabel.Korean, seconds: true));

        [Theory]
        [InlineData(true, true, "12월 18일 (금)")] // F10
        [InlineData(true, false, "12월 18일")]     // F11
        [InlineData(false, true, "금요일")]
        [InlineData(false, false, null)]
        public void 날짜와_요일을_설정대로_표시한다(bool date, bool weekday, string? expected) =>
            Assert.Equal(expected, TimeFormatter.FormatDate(
                new DateTime(2026, 12, 18), new TimeSettings { ShowDate = date, ShowWeekday = weekday }));

        [Theory]
        [InlineData(20, "일요일")]
        [InlineData(21, "월요일")]
        [InlineData(26, "토요일")]
        public void 요일을_올바르게_표시한다(int day, string expected) =>
            Assert.Equal(expected, TimeFormatter.FormatDate(
                new DateTime(2026, 12, day), new TimeSettings { ShowWeekday = true }));

        [Theory] // F9
        [InlineData("en-US")]
        [InlineData("fi-FI")] // 시각 구분 기호가 점(.)인 언어
        public void PC_언어와_관계없이_같은_결과를_낸다(string culture)
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                Assert.Equal("오후 3:05", Format("15:05", TimeFormat.Hour12, PeriodLabel.Korean));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }
    }
}
