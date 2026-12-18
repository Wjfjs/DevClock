using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DevClock.Core;
using Microsoft.Win32;

namespace DevClock.App
{
    /// <summary>설정, 시계 창, 설정 창을 연결하고 앱의 시작과 종료를 맡는다.</summary>
    internal sealed class ClockApp : Application
    {
        private sealed class ElapsedClock : IElapsedClock
        {
            private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
            public TimeSpan Elapsed => _stopwatch.Elapsed;
        }

        private readonly EventWaitHandle _showSettings;
        private readonly AppSettings _settings;
        private readonly SettingsSaver _saver;
        private readonly DispatcherTimer _saveTimer;
        private RegisteredWaitHandle? _showSettingsWait;
        private ClockWindow? _clock;
        private SettingsWindow? _settingsWindow;

        public ClockApp(EventWaitHandle showSettings, Action<Exception> onError)
        {
            _showSettings = showSettings;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            // 작은 글자만 그리므로 그래픽 카드를 쓰지 않아 메모리를 아낀다.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var file = new SettingsFile(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DevClock", "settings.json"));
            _settings = SettingsLoader.Load(file, onError);
            _saver = new SettingsSaver(_settings, file, new ElapsedClock(), onError);
            _saveTimer = new DispatcherTimer { Interval = SettingsSaver.Delay };
            _saveTimer.Tick += (_, _) =>
            {
                _saver.SaveIfDue();
                if (!_saver.IsWaiting) _saveTimer.Stop();
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _clock = new ClockWindow(_settings);
            _clock.SettingsRequested += OpenSettings;
            _clock.SettingsChanged += OnSettingsChanged;
            _clock.Show();

            _showSettingsWait = ThreadPool.RegisterWaitForSingleObject(
                _showSettings, (_, _) => Dispatcher.BeginInvoke(new Action(OpenSettings)), null, Timeout.Infinite, false);
            SystemEvents.TimeChanged += OnTimeChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.TimeChanged -= OnTimeChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _showSettingsWait?.Unregister(null);
            _saver.Flush();
            base.OnExit(e);
        }

        private void OpenSettings()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(_settings);
                _settingsWindow.SettingsChanged += OnSettingsChanged;
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
                _settingsWindow.Show();
            }
            _settingsWindow.Activate();
        }

        private void OnSettingsChanged()
        {
            _clock?.ApplySettings();
            _settingsWindow?.ShowSettings();
            _saver.MarkChanged();
            _saveTimer.Start();
        }

        private void OnTimeChanged(object sender, EventArgs e) => RefreshClock();

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) RefreshClock();
        }

        private void RefreshClock()
        {
            TimeZoneInfo.ClearCachedData(); // 시간대가 바뀐 경우에도 새 시각을 읽는다.
            Dispatcher.BeginInvoke(new Action(() => _clock?.RefreshTime()));
        }
    }
}
