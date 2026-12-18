using System;
using System.Globalization;
using Xunit;

namespace DevClock.Core.Tests
{
    public class ClockFaceTests
    {
        private static ClockFace Face(
            string time, int radix, TimeFormat format = TimeFormat.Hour24,
            PeriodLabel label = PeriodLabel.None, bool seconds = true) =>
            ClockFace.Create(
                DateTime.Parse("2026-12-18T" + time, CultureInfo.InvariantCulture),
                new TimeSettings { Radix = radix, Format = format, PeriodLabel = label, ShowSeconds = seconds });

        private static string Text(ClockFace face) => string.Join(":", face.Parts);

        [Theory] // N1
        [InlineData(2, "10101:101111:100100")]
        [InlineData(3, "210:1202:1100")]
        [InlineData(8, "25:57:44")]
        [InlineData(10, "21:47:36")]
        [InlineData(12, "19:3B:30")]
        [InlineData(16, "15:2F:24")]
        public void 시_분_초를_각각_선택한_진법으로_바꾼다(int radix, string expected) =>
            Assert.Equal(expected, Text(Face("21:47:36", radix)));

        [Theory] // N2: 가장 작은 값과 가장 큰 값의 폭이 같아야 한다.
        [InlineData(2, "00000:000000:000000", "10111:111011:111011")]
        [InlineData(3, "000:0000:0000", "212:2012:2012")]
        [InlineData(8, "00:00:00", "27:73:73")]
        [InlineData(12, "00:00:00", "1B:4B:4B")]
        [InlineData(16, "00:00:00", "17:3B:3B")]
        public void 앞자리를_0으로_채워_자릿수를_고정한다(int radix, string first, string last)
        {
            Assert.Equal(first, Text(Face("00:00:00", radix)));
            Assert.Equal(last, Text(Face("23:59:59", radix)));
        }

        [Theory] // N3
        [InlineData(2, "0011:000101:001001")]
        [InlineData(16, "3:05:09")]
        [InlineData(10, "3:05:09")]
        public void 형식이_12시간이면_12까지의_자릿수에_맞춘다(int radix, string expected) =>
            Assert.Equal(expected, Text(Face("15:05:09", radix, TimeFormat.Hour12)));

        [Theory]
        [InlineData("00:00", "1100:000000")]
        [InlineData("12:00", "1100:000000")]
        public void 자정과_정오는_12시로_표시한다(string time, string expected) =>
            Assert.Equal(expected, Text(Face(time, 2, TimeFormat.Hour12, seconds: false)));

        [Theory] // N4
        [InlineData(TimeFormat.Hour12, PeriodLabel.Korean, "오후", null)]
        [InlineData(TimeFormat.Hour12, PeriodLabel.English, null, "PM")]
        [InlineData(TimeFormat.Hour12, PeriodLabel.None, null, null)]
        [InlineData(TimeFormat.Hour24, PeriodLabel.Korean, null, null)]
        public void 오전_오후_표기를_시각과_나눠_둔다(
            TimeFormat format, PeriodLabel label, string? before, string? after)
        {
            var face = Face("15:05", 2, format, label);

            Assert.Equal(before, face.Before);
            Assert.Equal(after, face.After);
        }

        [Fact] // N5
        public void 숫자만_바뀌면_같은_모양이다()
        {
            Assert.True(Face("15:05:09", 2).HasSameShape(Face("16:06:10", 2)));
        }

        [Fact] // N6: 이때는 애니메이션 없이 다시 배치해야 한다.
        public void 자릿수나_구성이_바뀌면_다른_모양이다()
        {
            var face = Face("09:59:59", 10, TimeFormat.Hour12, PeriodLabel.Korean);

            Assert.False(face.HasSameShape(null));
            Assert.False(face.HasSameShape(Face("10:00:00", 10, TimeFormat.Hour12, PeriodLabel.Korean)));
            Assert.False(face.HasSameShape(Face("09:59", 10, TimeFormat.Hour12, PeriodLabel.Korean, seconds: false)));
            Assert.False(face.HasSameShape(Face("21:59:59", 10, TimeFormat.Hour12, PeriodLabel.Korean)));
            Assert.False(face.HasSameShape(Face("09:59:59", 10, TimeFormat.Hour12, PeriodLabel.English)));
        }

        [Fact]
        public void 쓰이는_숫자는_진법의_크기만큼_있다()
        {
            Assert.Equal("01", Radix.DigitsOf(2));
            Assert.Equal("0123456789ABCDEF", Radix.DigitsOf(16));
        }

        [Fact]
        public void 날짜는_진법과_관계없이_10진법이다() =>
            Assert.Equal("12월 18일", TimeFormatter.FormatDate(
                new DateTime(2026, 12, 18), new TimeSettings { ShowDate = true, Radix = 2 }));
    }

    public class ClockLayoutTests
    {
        private static AppSettings Settings(int radix, ClockLayout layout) =>
            new AppSettings { Time = { Radix = radix }, Look = { Layout = layout } };

        [Theory] // N7
        [InlineData(2, ClockLayout.Auto, ClockLayout.Rows)]
        [InlineData(3, ClockLayout.Auto, ClockLayout.Line)]
        [InlineData(10, ClockLayout.Auto, ClockLayout.Line)]
        [InlineData(2, ClockLayout.Line, ClockLayout.Line)]
        [InlineData(10, ClockLayout.Rows, ClockLayout.Rows)]
        [InlineData(2, ClockLayout.Dots, ClockLayout.Dots)]
        [InlineData(16, ClockLayout.Dots, ClockLayout.Line)] // 설정 파일을 직접 고친 경우
        public void 진법에_맞는_모양으로_표시한다(int radix, ClockLayout chosen, ClockLayout expected) =>
            Assert.Equal(expected, Settings(radix, chosen).EffectiveLayout);

        [Fact] // N8
        public void 점을_고르면_2진법으로_바뀐다()
        {
            var settings = Settings(10, ClockLayout.Auto);

            settings.ChooseLayout(ClockLayout.Dots);

            Assert.Equal(2, settings.Time.Radix);
            Assert.Equal(ClockLayout.Dots, settings.Look.Layout);
        }

        [Fact]
        public void 점이_아닌_모양을_고르면_진법은_그대로다()
        {
            var settings = Settings(16, ClockLayout.Auto);

            settings.ChooseLayout(ClockLayout.Rows);

            Assert.Equal(16, settings.Time.Radix);
            Assert.Equal(ClockLayout.Rows, settings.Look.Layout);
        }

        [Theory] // N9
        [InlineData(ClockLayout.Dots, 8, ClockLayout.Auto)]
        [InlineData(ClockLayout.Dots, 2, ClockLayout.Dots)]
        [InlineData(ClockLayout.Rows, 8, ClockLayout.Rows)]
        public void 진법을_바꿀_때_점만_자동으로_되돌린다(ClockLayout before, int radix, ClockLayout after)
        {
            var settings = Settings(2, before);

            settings.ChooseRadix(radix);

            Assert.Equal(radix, settings.Time.Radix);
            Assert.Equal(after, settings.Look.Layout);
        }
    }
}
