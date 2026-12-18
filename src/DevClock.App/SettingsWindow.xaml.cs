using System;
using System.Windows;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>바꾸는 즉시 설정에 반영한다. 확인/취소 버튼은 없다.</summary>
    public partial class SettingsWindow : Window
    {
        private readonly AppSettings _settings;
        private bool _loading;

        public SettingsWindow(AppSettings settings)
        {
            _settings = settings;
            _loading = true; // 초기화 중 슬라이더가 내는 변경 신호를 무시한다.
            InitializeComponent();
            FontSizeSlider.Minimum = LookSettings.MinFontSize;
            FontSizeSlider.Maximum = LookSettings.MaxFontSize;
            ShowSettings();
        }

        public event Action? SettingsChanged;

        /// <summary>우클릭 메뉴 등 다른 곳에서 바뀐 값을 화면에 다시 표시한다.</summary>
        public void ShowSettings()
        {
            _loading = true;
            Hour12.IsChecked = _settings.Time.Format == TimeFormat.Hour12;
            Hour24.IsChecked = _settings.Time.Format == TimeFormat.Hour24;
            PeriodKorean.IsChecked = _settings.Time.PeriodLabel == PeriodLabel.Korean;
            PeriodEnglish.IsChecked = _settings.Time.PeriodLabel == PeriodLabel.English;
            PeriodNone.IsChecked = _settings.Time.PeriodLabel == PeriodLabel.None;
            ShowSeconds.IsChecked = _settings.Time.ShowSeconds;
            FontSizeSlider.Value = _settings.Look.FontSize;
            BackgroundBox.IsChecked = _settings.Look.Background;
            LockedBox.IsChecked = _settings.Position.Locked;
            _loading = false;
        }

        private void OnFontSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => OnChanged(sender, e);

        private void OnChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.Time.Format = Hour24.IsChecked == true ? TimeFormat.Hour24 : TimeFormat.Hour12;
            _settings.Time.PeriodLabel =
                PeriodEnglish.IsChecked == true ? PeriodLabel.English :
                PeriodNone.IsChecked == true ? PeriodLabel.None : PeriodLabel.Korean;
            _settings.Time.ShowSeconds = ShowSeconds.IsChecked == true;
            _settings.Look.FontSize = (int)FontSizeSlider.Value;
            _settings.Look.Background = BackgroundBox.IsChecked == true;
            _settings.Position.Locked = LockedBox.IsChecked == true;
            SettingsChanged?.Invoke();
        }
    }
}
