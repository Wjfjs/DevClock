using System;
using Xunit;

namespace DevClock.Core.Tests
{
    public class UptimeTests
    {
        private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

        private static BootRecord Boot(double hoursAgo, BootType type) => new(Now.AddHours(-hoursAgo), type);

        private static double HoursSincePowerOn(double kernelHours, params BootRecord[] newestFirst) =>
            Uptime.SincePowerOn(newestFirst, Now, TimeSpan.FromHours(kernelHours)).TotalHours;

        [Fact] // U1: 빠른 시작으로 켜면 Windows의 경과 시간은 0으로 돌아가지 않는다.
        public void 빠른_시작으로_켠_때부터_센다() =>
            Assert.Equal(17, HoursSincePowerOn(58,
                Boot(17, BootType.FastStartup), Boot(41, BootType.FastStartup), Boot(58, BootType.Full)), 6);

        [Fact] // U2
        public void 완전히_새로_켠_때부터_센다() =>
            Assert.Equal(3, HoursSincePowerOn(3, Boot(3, BootType.Full), Boot(20, BootType.FastStartup)), 6);

        [Fact] // U3: 절전처럼 켜져 있던 시간에 포함한다.
        public void 최대_절전에서_돌아온_기록은_건너뛴다() =>
            Assert.Equal(10, HoursSincePowerOn(10, Boot(1, BootType.Hibernation), Boot(10, BootType.Full)), 6);

        [Fact] // U4
        public void 기록이_없으면_Windows의_경과_시간을_쓴다() =>
            Assert.Equal(5, HoursSincePowerOn(5), 6);

        [Fact] // U5: 기록이 일부 지워져 예전 것만 남은 경우
        public void Windows가_시작되기_전의_기록은_쓰지_않는다() =>
            Assert.Equal(5, HoursSincePowerOn(5, Boot(30, BootType.FastStartup)), 6);

        [Fact] // U6: 켠 뒤에 시계를 과거로 돌린 경우
        public void 미래의_기록은_쓰지_않는다() =>
            Assert.Equal(5, HoursSincePowerOn(5, Boot(-1, BootType.FastStartup)), 6);

        [Theory] // U7
        [InlineData(0, 0, 0, "켜진 지 0분")]
        [InlineData(0, 0, 59, "켜진 지 59분")]
        [InlineData(0, 1, 0, "켜진 지 1시간 0분")]
        [InlineData(0, 16, 48, "켜진 지 16시간 48분")]
        [InlineData(0, 23, 59, "켜진 지 23시간 59분")]
        [InlineData(1, 0, 0, "켜진 지 1일 0시간 0분")]
        [InlineData(12, 3, 5, "켜진 지 12일 3시간 5분")]
        public void 켜진_시간을_일_시간_분으로_표시한다(int days, int hours, int minutes, string expected) =>
            Assert.Equal(expected, Uptime.Format(new TimeSpan(days, hours, minutes, 59)));
    }
}
