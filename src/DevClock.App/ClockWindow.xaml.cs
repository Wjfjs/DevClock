using System;
using System.Windows;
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
        private static readonly Brush ClearPanel = Freeze(Color.FromArgb(1, 0, 0, 0));
        private static readonly Brush DarkPanel = Freeze(Color.FromArgb(128, 0, 0, 0));

        private readonly AppSettings _settings;
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private const int WmSize = 0x0005;

        private IntPtr _handle;
        private MonitorSelection? _selection;
        private PixelPoint? _grabOffset;

        public ClockWindow(AppSettings settings)
        {
            _settings = settings;
            InitializeComponent();
            _timer.Tick += (_, _) => RefreshTime();
            Closed += (_, _) => _timer.Stop();
            ApplySettings();
        }

        public event Action? SettingsRequested;
        public event Action? SettingsChanged;

        public void ApplySettings()
        {
            TimeText.FontSize = _settings.Look.FontSize;
            Panel.Background = _settings.Look.Background ? DarkPanel : ClearPanel;
            LockItem.IsChecked = _settings.Position.Locked;
            RefreshTime();
        }

        public void RefreshTime()
        {
            var now = DateTime.Now;
            TimeText.Text = TimeFormatter.Format(now, _settings.Time);
            _timer.Interval = RefreshSchedule.UntilNext(now, _settings.Time.ShowSeconds);
            _timer.Start();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _handle = new WindowInteropHelper(this).Handle;
            NativeMethods.MakeOverlay(_handle);
            // WPF의 SizeChanged는 실제 창 크기가 바뀌기 전에 올 수 있어 Windows 메시지를 기준으로 한다.
            HwndSource.FromHwnd(_handle)!.AddHook(OnWindowMessage);
            PlaceWindow();
        }

        private IntPtr OnWindowMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == WmSize) PlaceWindow();
            return IntPtr.Zero;
        }

        private void PlaceWindow()
        {
            if (_handle == IntPtr.Zero || _grabOffset != null) return;

            _selection = MonitorSelector.Select(MonitorSource.GetMonitors(), _settings.Position.MonitorId);
            if (_selection == null) return;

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
            var monitor = MonitorSelector.FindAt(MonitorSource.GetMonitors(), bounds);
            if (monitor != null && _selection != null)
            {
                var placement = PositionCalculator.Capture(
                    monitor, new PixelPoint(bounds.X, bounds.Y), new PixelSize(bounds.Width, bounds.Height));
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

        private static Brush Freeze(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
