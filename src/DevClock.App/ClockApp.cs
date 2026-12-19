using System;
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
    /// <summary>설정, 시계 창, 설정 창, 트레이 아이콘을 연결하고 앱의 시작과 종료를 맡는다.</summary>
    internal sealed class ClockApp : Application
    {
        private static readonly TimeSpan MonitorDelay = TimeSpan.FromSeconds(1);

        private readonly EventWaitHandle _showSettings;
        private readonly EventWaitHandle _exit;
        private readonly string _logFolder;
        private readonly Action<Exception> _onError;
        private readonly AppSettings _settings;
        private readonly ThemeStore _themes;
        private readonly SettingsSaver _saver;
        private readonly DispatcherTimer _saveTimer;
        private readonly Debouncer _monitorChange;
        private readonly DispatcherTimer _monitorTimer;
        private RegisteredWaitHandle? _showSettingsWait;
        private RegisteredWaitHandle? _exitWait;
        private ClockWindow? _clock;
        private SettingsWindow? _settingsWindow;
        private TrayIcon? _tray;
        private bool _saveWarningShown;

        public ClockApp(EventWaitHandle showSettings, EventWaitHandle exit, string logFolder, Action<Exception> onError)
        {
            _showSettings = showSettings;
            _exit = exit;
            _logFolder = logFolder;
            _onError = onError;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            // 작은 글자만 그리므로 그래픽 카드를 쓰지 않아 메모리를 아낀다.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var clock = new ElapsedClock();
            var dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DevClock");
            var file = new SettingsFile(Path.Combine(dataFolder, "settings.json"));
            _settings = SettingsLoader.Load(file, onError);
            _themes = new ThemeStore(Path.Combine(dataFolder, "themes"), onError);
            _saver = new SettingsSaver(_settings, file, clock, OnSaveFailed);
            _saveTimer = new DispatcherTimer { Interval = SettingsSaver.Delay };
            _saveTimer.Tick += (_, _) =>
            {
                _saver.SaveIfDue();
                if (!_saver.IsWaiting) _saveTimer.Stop();
            };

            _monitorChange = new Debouncer(clock, MonitorDelay);
            _monitorTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _monitorTimer.Tick += (_, _) =>
            {
                if (_monitorChange.TryFire()) OnMonitorsChanged();
                if (!_monitorChange.IsWaiting) _monitorTimer.Stop();
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _clock = new ClockWindow(_settings, _themes);
            _themes.Changed += _clock.ApplySettings;
            _clock.SettingsRequested += OpenSettings;
            _clock.SettingsChanged += OnSettingsChanged;
            _clock.MonitorsChanging += () =>
            {
                _monitorChange.Signal();
                _monitorTimer.Start();
            };
            _clock.Show();

            _tray = new TrayIcon(_settings, OpenSettings, ToggleLock, ToggleClickThrough, Shutdown);
            _showSettingsWait = ThreadPool.RegisterWaitForSingleObject(
                _showSettings, (_, _) => Dispatcher.BeginInvoke(new Action(OpenSettings)), null, Timeout.Infinite, false);
            _exitWait = ThreadPool.RegisterWaitForSingleObject(
                _exit, (_, _) => Dispatcher.BeginInvoke(new Action(Shutdown)), null, Timeout.Infinite, true);
            SystemEvents.TimeChanged += OnTimeChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.TimeChanged -= OnTimeChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            _showSettingsWait?.Unregister(null);
            _exitWait?.Unregister(null);
            _saver.Flush();
            _tray?.Dispose();
            base.OnExit(e);
        }

        private void OpenSettings()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(_settings, _themes, _logFolder, _onError);
                _settingsWindow.SettingsChanged += OnSettingsChanged;
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
                _settingsWindow.Show();
            }
            _settingsWindow.Activate();
        }

        private void ToggleLock()
        {
            _settings.Position.Locked = !_settings.Position.Locked;
            OnSettingsChanged();
        }

        private void ToggleClickThrough()
        {
            _settings.Behavior.ClickThrough = !_settings.Behavior.ClickThrough;
            OnSettingsChanged();
        }

        private void OnSettingsChanged()
        {
            _clock?.ApplySettings();
            _settingsWindow?.ShowSettings();
            _saver.MarkChanged();
            _saveTimer.Start();
        }

        private void OnMonitorsChanged()
        {
            _clock?.PlaceWindow();
            _settingsWindow?.ReloadMonitors();
        }

        private void OnSaveFailed(Exception error)
        {
            _onError(error);
            if (_saveWarningShown) return;
            _saveWarningShown = true;
            _tray?.ShowWarning(Strings.SaveFailed);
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
