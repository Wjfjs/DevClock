using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>바꾸는 즉시 설정에 반영한다. 확인/취소 버튼은 없다.</summary>
    public partial class SettingsWindow : Window
    {
        public sealed record ColorChoice(string Name, string Hex);

        public sealed record MonitorChoice(string? Id, string Label);

        public sealed record Choice(object Value, string Label);

        private static readonly Choice[] LayoutChoices =
        {
            new(ClockLayout.Auto, Strings.LayoutAuto), new(ClockLayout.Line, Strings.LayoutLine),
            new(ClockLayout.Rows, Strings.LayoutRows), new(ClockLayout.Dots, Strings.LayoutDots)
        };

        private static readonly Choice[] AnimationChoices =
        {
            new(DigitAnimation.None, Strings.AnimationNone), new(DigitAnimation.Fade, Strings.AnimationFade),
            new(DigitAnimation.Slide, Strings.AnimationSlide), new(DigitAnimation.Flip, Strings.AnimationFlip)
        };

        private const string DefaultHex = "#FFFFFF";

        private static readonly ColorChoice[] ColorChoices =
        {
            new("흰색 (기본)", DefaultHex), new("검은색", "#000000"), new("노란색", "#FFD60A"),
            new("주황색", "#FF9F0A"), new("분홍색", "#FF6B9A"), new("초록색", "#32D74B"), new("하늘색", "#64D2FF")
        };

        private readonly AppSettings _settings;
        private readonly string _logFolder;
        private readonly Action<Exception> _onError;
        private bool _loading;

        public SettingsWindow(AppSettings settings, string logFolder, Action<Exception> onError)
        {
            _settings = settings;
            _logFolder = logFolder;
            _onError = onError;
            _loading = true; // 초기화 중 컨트롤이 내는 변경 신호를 무시한다.
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            FontSizeSlider.Minimum = LookSettings.MinFontSize;
            FontSizeSlider.Maximum = LookSettings.MaxFontSize;
            OpacitySlider.Minimum = LookSettings.MinOpacity;
            OpacitySlider.Maximum = LookSettings.MaxOpacity;
            ColorList.ItemsSource = ColorChoices;
            RadixList.ItemsSource = Radix.Supported.Select(r => new Choice(r, Strings.RadixLabel(r))).ToList();
            LayoutList.ItemsSource = LayoutChoices;
            AnimationList.ItemsSource = AnimationChoices;
            VersionText.Text = Strings.Version(Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion);

            ReloadMonitors();
            ShowSettings();
            // 작업 관리자에서 바꾼 자동 실행 상태도 창으로 돌아오면 맞춘다.
            Activated += (_, _) => ShowAutoStart();
        }

        public event Action? SettingsChanged;

        /// <summary>우클릭 메뉴 등 다른 곳에서 바뀐 값을 화면에 다시 표시한다.</summary>
        public void ShowSettings()
        {
            _loading = true;
            var time = _settings.Time;
            var look = _settings.Look;
            var position = _settings.Position;

            Hour12.IsChecked = time.Format == TimeFormat.Hour12;
            Hour24.IsChecked = time.Format == TimeFormat.Hour24;
            PeriodKorean.IsChecked = time.PeriodLabel == PeriodLabel.Korean;
            PeriodEnglish.IsChecked = time.PeriodLabel == PeriodLabel.English;
            PeriodNone.IsChecked = time.PeriodLabel == PeriodLabel.None;
            RadixList.SelectedValue = time.Radix;
            LayoutList.SelectedValue = look.Layout;
            AnimationList.SelectedValue = look.Animation;
            ShowSeconds.IsChecked = time.ShowSeconds;
            ShowDate.IsChecked = time.ShowDate;
            ShowWeekday.IsChecked = time.ShowWeekday;
            ShowUptime.IsChecked = time.ShowUptime;

            FontSizeSlider.Value = look.FontSize;
            OpacitySlider.Value = look.Opacity;
            var hex = look.TextColor ?? DefaultHex;
            ColorBox.Text = hex;
            ColorBox.ClearValue(BorderBrushProperty);
            ColorList.SelectedItem =
                ColorChoices.FirstOrDefault(c => string.Equals(c.Hex, hex, StringComparison.OrdinalIgnoreCase));
            BackgroundBox.IsChecked = look.Background;

            SelectMonitor();
            if (MonitorList.SelectedItem == null) ReloadMonitors(); // 창을 연 뒤 새로 연결된 모니터
            SnapBox.IsChecked = position.Snap;
            LockedBox.IsChecked = position.Locked;
            OverTaskbarBox.IsChecked = position.OverTaskbar;
            _loading = false;
        }

        public void ReloadMonitors()
        {
            var wasLoading = _loading;
            _loading = true;
            var choices = new List<MonitorChoice> { new(null, Strings.MonitorAuto) };
            choices.AddRange(MonitorSource.GetMonitors().Select(m => new MonitorChoice(m.Id, m.Label)));
            var current = _settings.Position.MonitorId;
            if (choices.All(m => m.Id != current)) choices.Add(new MonitorChoice(current, Strings.MonitorMissing));
            MonitorList.ItemsSource = choices;
            SelectMonitor();
            _loading = wasLoading;
        }

        private void SelectMonitor() =>
            MonitorList.SelectedItem = MonitorList.Items.Cast<MonitorChoice>()
                .FirstOrDefault(m => m.Id == _settings.Position.MonitorId);

        private void ShowAutoStart()
        {
            _loading = true;
            try
            {
                AutoStartBox.IsChecked = AutoStart.IsEnabled();
            }
            catch (Exception error)
            {
                _onError(error);
            }
            _loading = false;
        }

        private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => OnChanged(sender, e);

        private void OnChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.Time.Format = Hour24.IsChecked == true ? TimeFormat.Hour24 : TimeFormat.Hour12;
            _settings.Time.PeriodLabel =
                PeriodEnglish.IsChecked == true ? PeriodLabel.English :
                PeriodNone.IsChecked == true ? PeriodLabel.None : PeriodLabel.Korean;
            _settings.Time.ShowSeconds = ShowSeconds.IsChecked == true;
            _settings.Time.ShowDate = ShowDate.IsChecked == true;
            _settings.Time.ShowWeekday = ShowWeekday.IsChecked == true;
            _settings.Time.ShowUptime = ShowUptime.IsChecked == true;
            _settings.Look.FontSize = (int)FontSizeSlider.Value;
            _settings.Look.Opacity = (int)OpacitySlider.Value;
            _settings.Look.Background = BackgroundBox.IsChecked == true;
            _settings.Position.Snap = SnapBox.IsChecked == true;
            _settings.Position.Locked = LockedBox.IsChecked == true;
            _settings.Position.OverTaskbar = OverTaskbarBox.IsChecked == true;
            SettingsChanged?.Invoke();
        }

        private void OnRadixPicked(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || RadixList.SelectedValue is not int radix) return;
            _settings.ChooseRadix(radix);
            SettingsChanged?.Invoke();
        }

        private void OnLayoutPicked(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || LayoutList.SelectedValue is not ClockLayout layout) return;
            _settings.ChooseLayout(layout);
            SettingsChanged?.Invoke();
        }

        private void OnAnimationPicked(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || AnimationList.SelectedValue is not DigitAnimation animation) return;
            _settings.Look.Animation = animation;
            SettingsChanged?.Invoke();
        }

        private void OnColorPicked(object sender, SelectionChangedEventArgs e)
        {
            if (!_loading && ColorList.SelectedItem is ColorChoice choice) SetColor(choice.Hex);
        }

        private void OnColorTyped(object sender, TextChangedEventArgs e)
        {
            if (_loading) return;
            if (TextColor.IsValid(ColorBox.Text)) SetColor(ColorBox.Text);
            else ColorBox.BorderBrush = Brushes.Red; // 입력 중이므로 아직 적용하지 않는다.
        }

        private void SetColor(string hex)
        {
            // 기본 색은 저장하지 않아, 나중에 테마를 바꾸면 테마의 색을 따르게 한다.
            _settings.Look.TextColor =
                string.Equals(hex, DefaultHex, StringComparison.OrdinalIgnoreCase) ? null : hex;
            SettingsChanged?.Invoke();
        }

        private void OnMonitorPicked(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || MonitorList.SelectedItem is not MonitorChoice choice) return;
            MonitorSelector.Choose(_settings.Position, choice.Id);
            SettingsChanged?.Invoke();
        }

        private void OnAutoStartChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            try
            {
                AutoStart.SetEnabled(AutoStartBox.IsChecked == true);
            }
            catch (Exception error)
            {
                _onError(error);
                MessageBox.Show(this, Strings.AutoStartFailed, Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            ShowAutoStart();
        }

        private void OnResetClick(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(this, Strings.ResetQuestion, Strings.Reset,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;
            _settings.Reset();
            SettingsChanged?.Invoke();
        }

        private void OnOpenLogsClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_logFolder);
                Process.Start(new ProcessStartInfo(_logFolder) { UseShellExecute = true })?.Dispose();
            }
            catch (Exception error)
            {
                _onError(error);
            }
        }
    }
}
