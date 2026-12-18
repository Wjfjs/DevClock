using System;
using System.Globalization;
using Xunit;

namespace DevClock.Core.Tests
{
    public class RefreshScheduleTests
    {
        [Theory]
        [InlineData("15:05:30.000", false, 30000)] // R1
        [InlineData("15:05:00.000", false, 60000)] // R2
        [InlineData("15:05:59.990", false, 10)]    // R3
        [InlineData("15:05:09.250", true, 750)]    // R4
        [InlineData("15:05:09.000", true, 1000)]   // R5
        public void 다음_분이나_초가_바뀔_때까지_남은_시간을_계산한다(string now, bool showSeconds, int expectedMs) =>
            Assert.Equal(
                TimeSpan.FromMilliseconds(expectedMs),
                RefreshSchedule.UntilNext(
                    DateTime.Parse("2026-12-18T" + now, CultureInfo.InvariantCulture), showSeconds));
    }
}
