using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DevClock.Core;

namespace DevClock.App
{
    public partial class ClockWindow : Window
    {
        // 완전히 투명하면 글자 사이를 클릭할 수 없어, 눈에 보이지 않을 만큼만 칠한다.
        private const byte ClearPanelAlpha = 1;

        private readonly AppSettings _settings;
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private const int WmSize = 0x0005;
        private const int WmSettingChange = 0x001A;
        private const int WmDisplayChange = 0x007E;
        private const int SpiSetWorkArea = 0x002F;
        private const double DateSizeRatio = 0.4;

        // 테마의 글꼴에 없는 글자나 설치되지 않은 글꼴은 이 글꼴로 그린다.
        private const string FallbackFonts = ", Segoe UI, Malgun Gothic";

        private readonly ThemeStore _themes;
        private DateTime _nextRefresh;
        private IntPtr _handle;
        private MonitorSelection? _selection;
        private PixelPoint? _grabOffset;
        private TaskbarWatcher? _taskbarWatcher;
        private FullscreenWatcher? _fullscreenWatcher;

        // 전원을 켠 뒤의 시간에서 Windows의 경과 시간을 뺀 값. 한 번만 구하고, PC 시각이 바뀌어도 영향을 받지 않는다.
        private TimeSpan? _powerOnOffset;
        private bool _isReadingPowerOn;

        public ClockWindow(AppSettings settings, ThemeStore themes)
        {
            _settings = settings;
            _themes = themes;
            InitializeComponent();
            _timer.Tick += (_, _) => OnTimerTick();
            Closed += (_, _) =>
            {
                _timer.Stop();
                _taskbarWatcher?.Dispose();
                _fullscreenWatcher?.Dispose();
            };
            ApplySettings();
        }

        public event Action? SettingsRequested;
        public event Action? SettingsChanged;

        /// <summary>모니터 연결, 해상도, 작업 영역이 바뀌는 중. 연달아 올 수 있다.</summary>
        public event Action? MonitorsChanging;

        public void ApplySettings()
        {
            var look = _settings.Look;
            DateText.FontSize = WorldText.FontSize = UptimeText.FontSize = look.FontSize * DateSizeRatio;

            var theme = _themes.Find(look.ThemeId);
            TextElement.SetFontFamily(TextPanel, new FontFamily(theme.Font + FallbackFonts));
            TextElement.SetFontWeight(TextPanel, FontWeight.FromOpenTypeWeight(theme.FontWeight));
            Panel.CornerRadius = new CornerRadius(theme.CornerRadius);
            Panel.Padding = new Thickness(theme.PaddingX, theme.PaddingY, theme.PaddingX, theme.PaddingY);

            var textColor = theme.TextColorFor(look);
            var isDark = TextColor.IsDark(textColor);
            var color = ToColor(textColor);
            var ink = new SolidColorBrush(color);
            DateText.Foreground = WorldText.Foreground = UptimeText.Foreground = ink;
            OuterShadow.Color = InnerShadow.Color = isDark ? Colors.White : Colors.Black;
            FaceView.Configure(_settings, ink, new SolidColorBrush(GetCardColor(theme, color, isDark)));

            // 창 전체의 투명도를 낮추면 배경이 완전히 투명해져 클릭할 수 없으므로 글자와 배경을 따로 조절한다.
            var opacity = look.Opacity / 100.0;
            TextPanel.Opacity = opacity;
            var panel = ToColor(theme.BackgroundColor);
            panel.A = look.Background
                ? (byte)Math.Max(ClearPanelAlpha, Math.Round(255 * theme.BackgroundOpacity / 100.0 * opacity))
                : ClearPanelAlpha;
            Panel.Background = new SolidColorBrush(panel);
            LockItem.IsChecked = _settings.Position.Locked;
            RefreshTime();
            PlaceWindow();
            ApplyBehavior();
        }

        private static Color ToColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        // 숫자판은 테마의 배경색에 글자색을 조금 섞어, 같은 색 배경 위에서도 보이게 한다.
        private static Color GetCardColor(Theme theme, Color text, bool isDarkText)
        {
            const float textShare = 0.14f;
            // 직접 고른 글자색이 테마의 배경과 비슷한 밝기면 숫자가 보이지 않으므로 반대 밝기를 쓴다.
            var back = TextColor.IsDark(theme.BackgroundColor) != isDarkText ? ToColor(theme.BackgroundColor)
                : isDarkText ? Colors.White : Colors.Black;
            byte Mix(byte from, byte to) => (byte)Math.Round(from + (to - from) * textShare);
            return Color.FromRgb(Mix(back.R, text.R), Mix(back.G, text.G), Mix(back.B, text.B));
        }

        private void ApplyBehavior()
        {
            if (_handle == IntPtr.Zero) return; // 창이 만들어지면 다시 호출된다.
            NativeMethods.SetClickThrough(_handle, _settings.Behavior.ClickThrough);
            WatchTaskbar();
            WatchFullscreen();
        }

        private void WatchFullscreen()
        {
            if (_settings.Behavior.HideOnFullscreen == (_fullscreenWatcher != null)) return;
            _fullscreenWatcher?.Dispose();
            _fullscreenWatcher = _settings.Behavior.HideOnFullscreen
                ? new FullscreenWatcher(_handle, isFullscreen => SetHidden(isFullscreen))
                : null;
            if (_fullscreenWatcher == null) SetHidden(false);
        }

        private void SetHidden(bool hidden)
        {
            var visibility = hidden ? Visibility.Hidden : Visibility.Visible;
            // 처음 표시되는 중에 다시 표시하면 오류가 나므로 달라졌을 때만 바꾼다.
            if (IsLoaded && Visibility != visibility) Visibility = visibility;
        }

        private void WatchTaskbar()
        {
            if (_settings.Position.OverTaskbar == (_taskbarWatcher != null)) return;
            _taskbarWatcher?.Dispose();
            _taskbarWatcher = _settings.Position.OverTaskbar ? new TaskbarWatcher(_handle) : null;
        }

        /// <summary>움직임 없이 바로 현재 시각을 표시한다.</summary>
        public void RefreshTime() => ShowTime(DateTime.Now, animate: false);

        private void OnTimerTick()
        {
            var now = DateTime.Now;
            // 절전 등으로 건너뛴 뒤에는 움직이지 않는다.
            ShowTime(now, animate: (now - _nextRefresh).Duration() < TimeSpan.FromSeconds(1));
        }

        private void ShowTime(DateTime now, bool animate)
        {
            var date = TimeFormatter.FormatDate(now, _settings.Time);
            FaceView.Show(ClockFace.Create(now, _settings.Time), animate);
            DateText.Text = date;
            DateText.Visibility = date == null ? Visibility.Collapsed : Visibility.Visible;
            var world = WorldClock.Format(now.ToUniversalTime(), TimeZoneInfo.Local, _settings.Time);
            WorldText.Text = string.Join("\n", world);
            WorldText.Visibility = world.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            ShowUptime();
            _taskbarWatcher?.Check(); // 신호를 놓친 경우에도 다음 갱신 때는 다시 보이게 한다.
            _timer.Interval = RefreshSchedule.UntilNext(now, _settings.Time.ShowSeconds);
            _nextRefresh = now + _timer.Interval;
            _timer.Start();
        }

        private void ShowUptime()
        {
            if (_settings.Time.ShowUptime && _powerOnOffset == null) ReadPowerOn();
            var uptime = _settings.Time.ShowUptime && _powerOnOffset is TimeSpan offset
                ? Uptime.Format(NativeMethods.SinceKernelStart() + offset)
                : null;
            UptimeText.Text = uptime;
            UptimeText.Visibility = uptime == null ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void ReadPowerOn()
        {
            if (_isReadingPowerOn) return;
            _isReadingPowerOn = true;
            var offset = await Task.Run(() => PowerOnSource.ReadUptime() - NativeMethods.SinceKernelStart())
                .ConfigureAwait(false);
            _ = Dispatcher.BeginInvoke(new Action(() =>
            {
                _powerOnOffset = offset;
                ShowUptime();
            }));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _handle = new WindowInteropHelper(this).Handle;
            NativeMethods.MakeOverlay(_handle);
            // WPF의 SizeChanged는 실제 창 크기가 바뀌기 전에 올 수 있어 Windows 메시지를 기준으로 한다.
            HwndSource.FromHwnd(_handle)!.AddHook(OnWindowMessage);
            PlaceWindow();
            ApplyBehavior();
        }

        private IntPtr OnWindowMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == WmSize) PlaceWindow();
            else if (message == WmDisplayChange || message == WmSettingChange && wParam.ToInt64() == SpiSetWorkArea)
                MonitorsChanging?.Invoke();
            return IntPtr.Zero;
        }

        public void PlaceWindow()
        {
            if (_handle == IntPtr.Zero || _grabOffset != null) return;

            // 모니터를 바꾸는 도중에는 목록이 잠시 비어 있을 수 있다. 그때는 현재 상태를 유지한다.
            var selection = MonitorSelector.Select(
                MonitorSource.GetMonitors(_settings.Position.OverTaskbar), _settings.Position.MonitorId);
            if (selection == null) return;
            _selection = selection;

            var bounds = NativeMethods.GetWindowBounds(_handle);
            var target = PositionCalculator.Locate(
                _selection.Monitor,
                MonitorSelector.PlacementFor(_selection, _settings.Position),
                new PixelSize(bounds.Width, bounds.Height));
            if (target != new PixelPoint(bounds.X, bounds.Y)) NativeMethods.MoveWindow(_handle, target);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (_settings.Position.Locked || NativeMethods.GetCursor() is not PixelPoint cursor) return;

            var bounds = NativeMethods.GetWindowBounds(_handle);
            if (CaptureMouse()) _grabOffset = new PixelPoint(cursor.X - bounds.X, cursor.Y - bounds.Y);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_grabOffset is PixelPoint grab && NativeMethods.GetCursor() is PixelPoint cursor)
                NativeMethods.MoveWindow(_handle, new PixelPoint(cursor.X - grab.X, cursor.Y - grab.Y));
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (IsMouseCaptured) ReleaseMouseCapture();
        }

        // 버튼을 놓았을 때뿐 아니라 다른 이유로 드래그가 끊겨도 여기서 마무리한다.
        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_grabOffset == null) return;
            _grabOffset = null;

            var bounds = NativeMethods.GetWindowBounds(_handle);
            var monitor = MonitorSelector.FindAt(MonitorSource.GetMonitors(_settings.Position.OverTaskbar), bounds);
            if (monitor != null && _selection != null)
            {
                var placement = PositionCalculator.Capture(
                    monitor, new PixelPoint(bounds.X, bounds.Y), new PixelSize(bounds.Width, bounds.Height));
                if (_settings.Position.Snap) placement = PositionCalculator.Snap(placement);
                MonitorSelector.ApplyDrag(_settings.Position, _selection, monitor, placement);
                SettingsChanged?.Invoke();
            }
            PlaceWindow();
        }

        // 활성 창이 아니면 메뉴 바깥을 클릭해도 메뉴가 닫히지 않으므로, 우클릭할 때만 활성화한다.
        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            Activate();
            base.OnMouseRightButtonUp(e);
        }

        private void OnSettingsClick(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();

        private void OnLockClick(object sender, RoutedEventArgs e)
        {
            _settings.Position.Locked = LockItem.IsChecked;
            SettingsChanged?.Invoke();
        }

        private void OnExitClick(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
    }
}
