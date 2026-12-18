using System;

namespace DevClock.Core.Tests
{
    internal sealed class FakeClock : IElapsedClock
    {
        public TimeSpan Elapsed { get; set; }
    }
}
