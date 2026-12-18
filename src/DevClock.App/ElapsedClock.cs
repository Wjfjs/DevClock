using System;
using System.Diagnostics;
using DevClock.Core;

namespace DevClock.App
{
    internal sealed class ElapsedClock : IElapsedClock
    {
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

        public TimeSpan Elapsed => _stopwatch.Elapsed;
    }
}
