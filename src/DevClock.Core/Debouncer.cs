using System;

namespace DevClock.Core
{
    /// <summary>신호가 연달아 오는 동안 기다렸다가, 멈추고 정해진 시간이 지나면 한 번만 알린다.</summary>
    public sealed class Debouncer
    {
        private readonly IElapsedClock _clock;
        private readonly TimeSpan _delay;
        private TimeSpan? _due;

        public Debouncer(IElapsedClock clock, TimeSpan delay)
        {
            _clock = clock;
            _delay = delay;
        }

        public bool IsWaiting => _due != null;

        public void Signal() => _due = _clock.Elapsed + _delay;

        public void Cancel() => _due = null;

        public bool TryFire()
        {
            if (_due == null || _clock.Elapsed < _due) return false;
            _due = null;
            return true;
        }
    }
}
