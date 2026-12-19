using System;
using Xunit;

namespace DevClock.Core.Tests
{
    public class SettingsTransferTests
    {
        private static AppSettings Changed() => new()
        {
            Time = { Radix = 16, WorldClocks = new[] { new WorldClock("UTC", "기준") } },
            Look = { ThemeId = "paper", FontSize = 90 },
            Position = { MonitorId = "sub", Locked = true },
            Behavior = { ClickThrough = true, HideOnFullscreen = true }
        };

        [Fact] // S15
        public void 내보낸_뒤_가져오면_모든_값이_같다()
        {
            var json = SettingsJson.Write(Changed());
            var target = new AppSettings();

            SettingsTransfer.Import(json, target);

            Assert.Equal(json, SettingsJson.Write(target));
        }

        [Theory] // S14
        [InlineData("")]
        [InlineData("{")]
        [InlineData("[]")]
        [InlineData("{}")]
        [InlineData("{\"name\":\"테마 파일\",\"textColor\":\"#FFCC00\"}")]
        [InlineData("{\"schemaVersion\":\"1\"}")]
        [InlineData("{\"schemaVersion\":2}")] // 더 새로운 버전은 일부만 읽혀 현재 설정을 잃을 수 있다.
        public void 설정_파일이_아니면_거부하고_현재_설정을_유지한다(string json)
        {
            var target = Changed();

            Assert.Throws<FormatException>(() => SettingsTransfer.Import(json, target));

            Assert.Equal(SettingsJson.Write(Changed()), SettingsJson.Write(target));
        }
    }
}
