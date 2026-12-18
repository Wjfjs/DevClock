using System;

namespace DevClock.Core
{
    /// <summary>설정이 연속으로 바뀌는 동안 기다렸다가, 멈추면 한 번 저장한다.</summary>
    public sealed class SettingsSaver
    {
        public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

        private readonly AppSettings _settings;
        private readonly ISettingsFile _file;
        private readonly Debouncer _debouncer;
        private readonly Action<Exception> _onError;
        private bool _unsaved;

        public SettingsSaver(
            AppSettings settings, ISettingsFile file, IElapsedClock clock, Action<Exception> onError)
        {
            _settings = settings;
            _file = file;
            _debouncer = new Debouncer(clock, Delay);
            _onError = onError;
        }

        public bool IsWaiting => _debouncer.IsWaiting;

        public void MarkChanged()
        {
            _unsaved = true;
            _debouncer.Signal();
        }

        public void SaveIfDue()
        {
            if (_debouncer.TryFire()) Flush();
        }

        /// <summary>저장하지 않은 변경이 있으면 바로 저장한다.</summary>
        public void Flush()
        {
            _debouncer.Cancel();
            if (!_unsaved) return;
            try
            {
                _file.Write(SettingsJson.Write(_settings));
                _unsaved = false;
            }
            catch (Exception error)
            {
                _onError(error);
            }
        }
    }
}
