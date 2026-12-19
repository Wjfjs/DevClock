using System;
using System.Linq;
using Xunit;

namespace DevClock.Core.Tests
{
    public class SettingsJsonTests
    {
        private static AppSettings Read(string json) => SettingsJson.Read(json, out _);

        [Fact] // S2
        public void 저장한_뒤_다시_읽으면_모든_값이_같다()
        {
            var saved = new AppSettings
            {
                Time = { Format = TimeFormat.Hour24, PeriodLabel = PeriodLabel.English, ShowSeconds = true,
                    ShowDate = true, ShowWeekday = true, ShowUptime = true, Radix = 16,
                    WorldClocks = new[] { new WorldClock("UTC", "기준"), new WorldClock("Tokyo Standard Time", "도쿄") } },
                Look = { ThemeId = "my theme", Layout = ClockLayout.Rows, Animation = DigitAnimation.Flip, FontSize = 120, Background = true, Opacity = 70, TextColor = "#FFCC00" },
                Position =
                {
                    MonitorId = @"\\?\DISPLAY#""모니터""#1",
                    Home = new Placement(Corner.BottomLeft, 12.5, 0),
                    Temporary = new Placement(Corner.TopLeft, 1, 2),
                    Locked = true,
                    Snap = false,
                    OverTaskbar = true
                },
                Behavior = { ClickThrough = true, HideOnFullscreen = true }
            };

            var read = Read(SettingsJson.Write(saved));

            Assert.Equal(TimeFormat.Hour24, read.Time.Format);
            Assert.Equal(PeriodLabel.English, read.Time.PeriodLabel);
            Assert.True(read.Time.ShowSeconds);
            Assert.Equal(120, read.Look.FontSize);
            Assert.True(read.Look.Background);
            Assert.Equal(saved.Position.MonitorId, read.Position.MonitorId);
            Assert.Equal(saved.Position.Home, read.Position.Home);
            Assert.Equal(saved.Position.Temporary, read.Position.Temporary);
            Assert.True(read.Position.Locked);
            Assert.False(read.Position.Snap);
            Assert.True(read.Time.ShowDate);
            Assert.True(read.Time.ShowWeekday);
            Assert.Equal(70, read.Look.Opacity);
            Assert.Equal("#FFCC00", read.Look.TextColor);
            Assert.Equal("my theme", read.Look.ThemeId);
            Assert.Equal(16, read.Time.Radix);
            Assert.True(read.Time.ShowUptime);
            Assert.True(read.Position.OverTaskbar);
            Assert.True(read.Behavior.ClickThrough);
            Assert.True(read.Behavior.HideOnFullscreen);
            Assert.Equal(saved.Time.WorldClocks, read.Time.WorldClocks);
            Assert.Equal(ClockLayout.Rows, read.Look.Layout);
            Assert.Equal(DigitAnimation.Flip, read.Look.Animation);
        }

        [Theory] // N10
        [InlineData("2", 2)]
        [InlineData("16", 16)]
        [InlineData("7", 10)]
        [InlineData("2.5", 10)]
        [InlineData("1e300", 10)]
        [InlineData("\"2\"", 10)]
        public void 지원하지_않는_진법이면_10진법을_쓴다(string radix, int expected) =>
            Assert.Equal(expected, Read("{\"time\":{\"radix\":" + radix + "}}").Time.Radix);

        [Theory]
        [InlineData("{}")]
        [InlineData("{\"look\":{\"theme\":3}}")]
        public void 테마가_없거나_잘못되면_기본_테마를_쓴다(string json) =>
            Assert.Equal("default", Read(json).Look.ThemeId);

        [Fact] // W9
        public void 세계_시간은_앞의_5개만_쓴다()
        {
            var items = string.Join(",", Enumerable.Range(1, 6)
                .Select(i => "{\"timeZone\":\"UTC\",\"name\":\"" + i + "\"}"));

            var read = Read("{\"time\":{\"worldClocks\":[" + items + "]}}").Time.WorldClocks;

            Assert.Equal(new[] { "1", "2", "3", "4", "5" }, read.Select(c => c.Name));
        }

        [Theory]
        [InlineData("[{\"timeZone\":\"UTC\"},{\"timeZone\":\"UTC\",\"name\":\"A\"}]", 1)]
        [InlineData("[{\"timeZone\":3,\"name\":\"A\"}]", 0)]
        [InlineData("[{\"timeZone\":\"\",\"name\":\"A\"}]", 0)]
        [InlineData("[{\"timeZone\":\"UTC\",\"name\":\" \"}]", 0)]
        [InlineData("[1,\"UTC\",null]", 0)]
        [InlineData("{\"item\":{\"timeZone\":\"UTC\",\"name\":\"A\"}}", 0)]
        public void 잘못된_세계_시간은_그_항목만_건너뛴다(string json, int expected) =>
            Assert.Equal(expected, Read("{\"time\":{\"worldClocks\":" + json + "}}").Time.WorldClocks.Count);

        [Fact] // N11
        public void 표시_모양과_애니메이션이_잘못되거나_없으면_기본값을_쓴다()
        {
            var wrong = Read("{\"look\":{\"layout\":\"circle\",\"animation\":3,\"fontSize\":60}}");
            var missing = Read("{}");

            Assert.Equal(60, wrong.Look.FontSize);
            Assert.Equal(ClockLayout.Auto, wrong.Look.Layout);
            Assert.Equal(DigitAnimation.None, wrong.Look.Animation);
            Assert.Equal(ClockLayout.Auto, missing.Look.Layout);
            Assert.Equal(DigitAnimation.None, missing.Look.Animation);
        }

        [Fact]
        public void 자동_모니터와_비어_있는_임시_위치도_그대로_읽는다()
        {
            var read = Read(SettingsJson.Write(new AppSettings()));

            Assert.Null(read.Position.MonitorId);
            Assert.Null(read.Position.Temporary);
        }

        [Theory] // 설정 파일의 이름과 값은 버전이 바뀌어도 유지해야 한다.
        [InlineData("\"schemaVersion\": 1")]
        [InlineData("\"format\": \"12h\"")]
        [InlineData("\"periodLabel\": \"korean\"")]
        [InlineData("\"fontSize\": 48")]
        [InlineData("\"radix\": 10")]
        [InlineData("\"theme\": \"default\"")]
        [InlineData("\"showUptime\": false")]
        [InlineData("\"overTaskbar\": false")]
        [InlineData("\"clickThrough\": false")]
        [InlineData("\"hideOnFullscreen\": false")]
        [InlineData("\"layout\": \"auto\"")]
        [InlineData("\"animation\": \"none\"")]
        [InlineData("\"corner\": \"topRight\"")]
        public void 설계에_정한_이름과_값으로_저장한다(string expected) =>
            Assert.Contains(expected, SettingsJson.Write(new AppSettings()));

        [Theory] // S3
        [InlineData("15", 48)]
        [InlineData("16", 16)]
        [InlineData("300", 300)]
        [InlineData("301", 48)]
        public void 글자_크기가_범위를_벗어나면_기본값을_쓴다(string size, int expected) =>
            Assert.Equal(expected, Read("{\"look\":{\"fontSize\":" + size + "}}").Look.FontSize);

        [Theory] // S4
        [InlineData("19", 100)]
        [InlineData("20", 20)]
        [InlineData("100", 100)]
        [InlineData("101", 100)]
        public void 투명도가_범위를_벗어나면_기본값을_쓴다(string opacity, int expected) =>
            Assert.Equal(expected, Read("{\"look\":{\"opacity\":" + opacity + "}}").Look.Opacity);

        [Theory]
        [InlineData("\"red\"")]
        [InlineData("\"#12345\"")]
        [InlineData("\"#GGGGGG\"")]
        [InlineData("123456")]
        public void 글자색이_잘못되면_기본_색을_쓴다(string color) =>
            Assert.Null(Read("{\"look\":{\"textColor\":" + color + "}}").Look.TextColor);

        [Fact]
        public void 이전_버전_파일에_모서리_맞춤이_없으면_켜진_것으로_읽는다() =>
            Assert.True(Read("{\"position\":{\"locked\":true}}").Position.Snap);

        [Fact] // S13
        public void 초기화하면_모든_값이_기본값이_된다()
        {
            var settings = new AppSettings
            {
                Time = { Format = TimeFormat.Hour24, ShowDate = true },
                Look = { FontSize = 100, Opacity = 50, TextColor = "#000000" },
                Position = { MonitorId = "sub", Locked = true, Snap = false }
            };

            settings.Reset();

            Assert.Equal(SettingsJson.Write(new AppSettings()), SettingsJson.Write(settings));
        }

        [Theory] // S5
        [InlineData("{\"time\":{\"format\":\"99h\",\"showSeconds\":true},\"look\":{\"fontSize\":60}}")]
        [InlineData("{\"time\":{\"format\":7,\"showSeconds\":true},\"look\":{\"fontSize\":60}}")]
        [InlineData("{\"time\":{\"format\":null,\"showSeconds\":true},\"look\":{\"fontSize\":60}}")]
        public void 값_하나가_잘못되면_그_항목만_기본값을_쓴다(string json)
        {
            var read = Read(json);

            Assert.Equal(TimeFormat.Hour12, read.Time.Format);
            Assert.True(read.Time.ShowSeconds);
            Assert.Equal(60, read.Look.FontSize);
        }

        [Theory]
        [InlineData("-5")]
        [InlineData("1e999")]
        [InlineData("\"abc\"")]
        public void 거리가_잘못되면_기본_위치를_쓴다(string offset) =>
            Assert.Equal(Placement.Default,
                Read("{\"position\":{\"home\":{\"corner\":\"topLeft\",\"offsetX\":" + offset + ",\"offsetY\":1}}}")
                    .Position.Home);

        [Fact] // S6
        public void 없는_항목은_기본값을_쓴다()
        {
            var read = Read("{\"time\":{\"periodLabel\":\"none\"}}");

            Assert.Equal(PeriodLabel.None, read.Time.PeriodLabel);
            Assert.Equal(48, read.Look.FontSize);
            Assert.Equal(Placement.Default, read.Position.Home);
        }

        [Theory] // S7
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("{\"look\":{\"fontSize\":")]
        [InlineData("[]")]
        [InlineData("아무 글자")]
        public void 설정으로_읽을_수_없으면_형식_오류를_낸다(string json) =>
            Assert.Throws<FormatException>(() => Read(json));

        [Theory] // S8
        [InlineData("1", false)]
        [InlineData("2", true)]
        public void 더_새로운_버전의_파일인지_알려준다(string version, bool expected)
        {
            var read = SettingsJson.Read(
                "{\"schemaVersion\":" + version + ",\"새 항목\":[1],\"look\":{\"fontSize\":60}}", out var isNewer);

            Assert.Equal(expected, isNewer);
            Assert.Equal(60, read.Look.FontSize);
        }
    }
}
