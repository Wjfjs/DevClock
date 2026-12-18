using System;
using Xunit;

namespace DevClock.Core.Tests
{
    public class DebouncerTests
    {
        [Fact] // M11
        public void 신호가_이어지면_마지막_신호_뒤_한_번만_처리한다()
        {
            var clock = new FakeClock();
            var debouncer = new Debouncer(clock, TimeSpan.FromSeconds(1));
            for (var i = 0; i < 5; i++)
            {
                debouncer.Signal();
                clock.Elapsed += TimeSpan.FromMilliseconds(900);
                Assert.False(debouncer.TryFire());
            }
            Assert.True(debouncer.IsWaiting);

            clock.Elapsed += TimeSpan.FromMilliseconds(100);

            Assert.True(debouncer.TryFire());
            Assert.False(debouncer.TryFire());
            Assert.False(debouncer.IsWaiting);
        }

        [Fact]
        public void 신호가_없으면_처리하지_않는다() =>
            Assert.False(new Debouncer(new FakeClock(), TimeSpan.Zero).TryFire());
    }
}
