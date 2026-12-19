using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using DevClock.Core;
using Microsoft.Win32;

namespace DevClock.App
{
    /// <summary>바꾸는 즉시 설정에 반영한다. 확인/취소 버튼은 없다.</summary>
    public partial class SettingsWindow : Window
    {
        /// <param name="IsTheme">테마 색을 따르는 항목인지 여부</param>
        public sealed record ColorChoice(string Name, string Hex, bool IsTheme = false);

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

        private static readonly ColorChoice[] ColorChoices =
        {
            new("흰색", "#FFFFFF"), new("검은색", "#000000"), new("노란색", "#FFD60A"),
            new("주황색", "#FF9F0A"), new("분홍색", "#FF6B9A"), new("초록색", "#32D74B"), new("하늘색", "#64D2FF")
        };

        // 자주 쓰는 도시를 먼저, 나머지 시간대는 그 아래에 보여 준다.
        private static readonly IReadOnlyList<Choice> ZoneChoices =
            new[] { new Choice("", Strings.AddWorldClock) }
                .Concat(WorldClock.Cities.Select(c => new Choice(c, c.Name)))
                .Concat(TimeZoneInfo.GetSystemTimeZones().Select(z => new Choice(WorldClock.FromZone(z), z.DisplayName)))
                .ToList();

        private readonly AppSettings _settings;
        private readonly ThemeStore _themes;
        private readonly string _logFolder;
        private readonly Action<Exception> _onError;
        private IReadOnlyList<WorldClock> _shownWorldClocks = Array.Empty<WorldClock>();
        private bool _loading;

        public SettingsWindow(AppSettings settings, ThemeStore themes, string logFolder, Action<Exception> onError)
        {
            _settings = settings;
            _themes = themes;
            _logFolder = logFolder;
            _onError = onError;
            _loading = true; // 초기화 중 컨트롤이 내는 변경 신호를 무시한다.
            InitializeComponent();
            MaxHeight = SystemParameters.WorkArea.Height;
            FontSizeSlider.Minimum = LookSettings.MinFontSize;
            FontSizeSlider.Maximum = LookSettings.MaxFontSize;
            OpacitySlider.Minimum = LookSettings.MinOpacity;
            OpacitySlider.Maximum = LookSettings.MaxOpacity;
            RadixList.ItemsSource = Radix.Supported.Select(r => new Choice(r, Strings.RadixLabel(r))).ToList();
            LayoutList.ItemsSource = LayoutChoices;
            AnimationList.ItemsSource = AnimationChoices;
            ZoneList.ItemsSource = ZoneChoices;
            VersionText.Text = Strings.Version(Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion);

            ReloadMonitors();
            ShowSettings();
            // 작업 관리자에서 바꾼 자동 실행 상태와 폴더에 넣은 테마도 창으로 돌아오면 맞춘다.
            Activated += (_, _) =>
            {
                ShowAutoStart();
                _themes.Reload();
                ShowSettings();
            };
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
            ShowThemes();
            LayoutList.SelectedValue = look.Layout;
            AnimationList.SelectedValue = look.Animation;
            ShowSeconds.IsChecked = time.ShowSeconds;
            ShowDate.IsChecked = time.ShowDate;
            ShowWeekday.IsChecked = time.ShowWeekday;
            ShowUptime.IsChecked = time.ShowUptime;

            ShowWorldClocks();

            FontSizeSlider.Value = look.FontSize;
            OpacitySlider.Value = look.Opacity;
            ShowColor();
            BackgroundBox.IsChecked = look.Background;

            SelectMonitor();
            if (MonitorList.SelectedItem == null) ReloadMonitors(); // 창을 연 뒤 새로 연결된 모니터
            SnapBox.IsChecked = position.Snap;
            LockedBox.IsChecked = position.Locked;
            OverTaskbarBox.IsChecked = position.OverTaskbar;
            ClickThroughBox.IsChecked = _settings.Behavior.ClickThrough;
            HideOnFullscreenBox.IsChecked = _settings.Behavior.HideOnFullscreen;
            _loading = false;
        }

        private void ShowThemes()
        {
            var choices = _themes.Themes.Select(t => new Choice(t.Id, t.Name)).ToList();
            var current = _settings.Look.ThemeId;
            if (choices.All(c => !Equals(c.Value, current))) choices.Add(new Choice(current, Strings.ThemeMissing(current)));
            // 목록을 고르는 중에 바꾸면 선택이 흔들리므로 달라졌을 때만 바꾼다.
            if (ThemeList.ItemsSource is not List<Choice> old || !old.SequenceEqual(choices)) ThemeList.ItemsSource = choices;
            ThemeList.SelectedValue = current;

            ThemeWarning.Text = Strings.ThemesFailed(string.Join(", ", _themes.FailedFiles));
            ThemeWarning.Visibility = _themes.FailedFiles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowWorldClocks()
        {
            var clocks = _settings.Time.WorldClocks;
            ZoneList.SelectedIndex = 0;
            ZoneList.IsEnabled = clocks.Count < WorldClock.MaxCount;
            // 이름을 입력하는 중에 줄을 새로 만들면 커서를 잃으므로 달라졌을 때만 만든다.
            if (clocks.SequenceEqual(_shownWorldClocks)) return;
            _shownWorldClocks = clocks;
            WorldClockRows.Children.Clear();
            for (var i = 0; i < clocks.Count; i++) WorldClockRows.Children.Add(CreateWorldClockRow(i));
        }

        private UIElement CreateWorldClockRow(int index)
        {
            var clock = _shownWorldClocks[index];
            var remove = new Button { Content = Strings.RemoveWorldClock, Padding = new Thickness(10, 0, 10, 0), Margin = new Thickness(8, 0, 0, 0) };
            remove.Click += (_, _) => SetWorldClocks(_settings.Time.WorldClocks.Where((_, i) => i != index));
            DockPanel.SetDock(remove, Dock.Right);

            var name = new TextBox
            {
                Text = clock.Name, MaxLength = WorldClock.MaxNameLength, Padding = new Thickness(2), ToolTip = clock.ZoneId
            };
            AutomationProperties.SetName(name, Strings.WorldClockName);
            name.TextChanged += (_, _) =>
            {
                if (!WorldClock.IsValidName(name.Text))
                {
                    name.BorderBrush = Brushes.Red; // 입력 중이므로 아직 적용하지 않는다.
                    return;
                }
                name.ClearValue(BorderBrushProperty);
                var renamed = _settings.Time.WorldClocks.ToArray();
                renamed[index] = renamed[index] with { Name = name.Text };
                _shownWorldClocks = renamed;
                SetWorldClocks(renamed);
            };
            return new DockPanel { Margin = new Thickness(0, 6, 0, 0), Children = { remove, name } };
        }

        private void SetWorldClocks(IEnumerable<WorldClock> clocks)
        {
            _settings.Time.WorldClocks = clocks.Take(WorldClock.MaxCount).ToArray();
            SettingsChanged?.Invoke();
        }

        private void OnZonePicked(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || (ZoneList.SelectedItem as Choice)?.Value is not WorldClock clock) return;
            SetWorldClocks(_settings.Time.WorldClocks.Append(clock));
        }

        private void ShowColor()
        {
            var look = _settings.Look;
            var theme = _themes.Find(look.ThemeId);
            var first = new ColorChoice(Strings.ThemeColor, theme.TextColor, IsTheme: true);
            if (ColorList.Items.Count == 0 || !Equals(ColorList.Items[0], first))
                ColorList.ItemsSource = new[] { first }.Concat(ColorChoices).ToList();

            ColorList.SelectedItem = look.TextColor == null
                ? first
                : ColorChoices.FirstOrDefault(c => string.Equals(c.Hex, look.TextColor, StringComparison.OrdinalIgnoreCase));
            ColorBox.Text = theme.TextColorFor(look);
            ColorBox.ClearValue(BorderBrushProperty);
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
            _settings.Behavior.ClickThrough = ClickThroughBox.IsChecked == true;
            _settings.Behavior.HideOnFullscreen = HideOnFullscreenBox.IsChecked == true;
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
            if (!_loading && ColorList.SelectedItem is ColorChoice choice) SetColor(choice.IsTheme ? null : choice.Hex);
        }

        private void OnColorTyped(object sender, TextChangedEventArgs e)
        {
            if (_loading) return;
            if (TextColor.IsValid(ColorBox.Text)) SetColor(ColorBox.Text);
            else ColorBox.BorderBrush = Brushes.Red; // 입력 중이므로 아직 적용하지 않는다.
        }

        /// <param name="hex">null이면 테마 색을 따른다.</param>
        private void SetColor(string? hex)
        {
            _settings.Look.TextColor = hex;
            SettingsChanged?.Invoke();
        }

        private void OnThemePicked(object sender, SelectionChangedEventArgs e)
        {
            // 없는 테마 항목을 다시 골라도 바꿀 것이 없다.
            if (_loading || ThemeList.SelectedValue is not string id || id == _settings.Look.ThemeId) return;
            _settings.ChooseTheme(_themes.Find(id));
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

        private void OnExportClick(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter = Strings.FileFilter, FileName = Strings.ExportFileName };
            if (dialog.ShowDialog(this) == true) Export(dialog.FileName);
        }

        private void OnImportClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = Strings.FileFilter };
            if (dialog.ShowDialog(this) != true) return;
            var answer = MessageBox.Show(this, Strings.ImportQuestion, Strings.Import,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            if (answer == MessageBoxResult.Yes) Import(dialog.FileName);
        }

        private void Export(string path)
        {
            try
            {
                File.WriteAllText(path, SettingsJson.Write(_settings));
            }
            catch (Exception error)
            {
                ShowFailure(Strings.ExportFailed, error);
            }
        }

        private void Import(string path)
        {
            try
            {
                SettingsTransfer.Import(File.ReadAllText(path), _settings);
            }
            catch (Exception error)
            {
                ShowFailure(Strings.ImportFailed, error);
                return;
            }
            SettingsChanged?.Invoke();
        }

        private void ShowFailure(string message, Exception error)
        {
            _onError(error);
            MessageBox.Show(this, message + "\n" + error.Message, Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void OnOpenLogsClick(object sender, RoutedEventArgs e) => OpenFolder(_logFolder);

        private void OnOpenThemesClick(object sender, RoutedEventArgs e) => OpenFolder(_themes.Folder);

        private void OpenFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
            }
            catch (Exception error)
            {
                _onError(error);
            }
        }
    }
}
