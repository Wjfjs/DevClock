using System;

namespace DevClock.Core
{
    /// <summary>날짜와 설정으로 화면에 표시할 문자열을 만든다.</summary>
    public static class TimeFormatter
    {
        private const string Weekdays = "일월화수목금토";

        /// <summary>날짜와 요일을 모두 끄면 null을 돌려준다.</summary>
        public static string? FormatDate(DateTime time, TimeSettings settings)
        {
            var date = time.Month + "월 " + time.Day + "일";
            var weekday = Weekdays[(int)time.DayOfWeek];

            if (settings.ShowDate) return settings.ShowWeekday ? date + " (" + weekday + ")" : date;
            return settings.ShowWeekday ? weekday + "요일" : null;
        }
    }
}
