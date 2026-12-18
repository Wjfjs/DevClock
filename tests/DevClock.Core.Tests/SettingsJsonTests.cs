using System;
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
                Time = { Format = TimeFormat.Hour24, PeriodLabel = PeriodLabel.English, ShowSeconds = true },
                Look = { FontSize = 120, Background = true },
                Position =
                {
                    MonitorId = @"\\?\DISPLAY#""모니터""#1",
                    Home = new Placement(Corner.BottomLeft, 12.5, 0),
                    Temporary = new Placement(Corner.TopLeft, 1, 2),
                    Locked = true
                }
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
