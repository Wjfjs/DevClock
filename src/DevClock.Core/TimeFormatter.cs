using System;
using System.Globalization;

namespace DevClock.Core
{
    /// <summary>시각과 설정으로 화면에 표시할 문자열을 만든다.</summary>
    public static class TimeFormatter
    {
        public static string Format(DateTime time, TimeSettings settings)
        {
            var hour = settings.Format == TimeFormat.Hour24 ? "HH" : "%h";
            var pattern = hour + (settings.ShowSeconds ? ":mm:ss" : ":mm");
            // PC 언어에 따라 구분 기호가 바뀌지 않도록 고정된 문화권을 쓴다.
            var clock = time.ToString(pattern, CultureInfo.InvariantCulture);

            if (settings.Format == TimeFormat.Hour24) return clock;

            var isMorning = time.Hour < 12;
            switch (settings.PeriodLabel)
            {
                case PeriodLabel.Korean: return (isMorning ? "오전 " : "오후 ") + clock;
                case PeriodLabel.English: return clock + (isMorning ? " AM" : " PM");
                default: return clock;
            }
        }
    }
}
