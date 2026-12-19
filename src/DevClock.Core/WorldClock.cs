using System;
using System.Collections.Generic;
using System.Linq;

namespace DevClock.Core
{
    /// <param name="ZoneId">Windows 시간대 ID</param>
    public sealed record WorldClock(string ZoneId, string Name)
    {
        public const int MaxCount = 5;
        public const int MaxNameLength = 20;

        /// <summary>목록 앞에 보여 줄 주요 도시</summary>
        public static IReadOnlyList<WorldClock> Cities { get; } = new WorldClock[]
        {
            new("Korea Standard Time", "서울"), new("Tokyo Standard Time", "도쿄"),
            new("China Standard Time", "베이징"), new("Singapore Standard Time", "싱가포르"),
            new("India Standard Time", "뉴델리"), new("Arabian Standard Time", "두바이"),
            new("W. Europe Standard Time", "베를린"), new("Romance Standard Time", "파리"),
            new("GMT Standard Time", "런던"), new("Eastern Standard Time", "뉴욕"),
            new("Central Standard Time", "시카고"), new("Pacific Standard Time", "로스앤젤레스"),
            new("AUS Eastern Standard Time", "시드니"), new("UTC", "UTC")
        };

        /// <summary>"(UTC-08:00) Pacific Time (US & Canada)"에서 "Pacific Time"만 이름으로 쓴다.</summary>
        public static WorldClock FromZone(TimeZoneInfo zone)
        {
            var full = zone.DisplayName;
            var name = (full.StartsWith("(") ? full.Substring(full.IndexOf(')') + 1) : full)
                .Split(',', '(')[0].Trim();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength).Trim();
            return new WorldClock(zone.Id, IsValidName(name) ? name : zone.Id);
        }

        public static bool IsValidName(string? name) =>
            name != null && name.Trim().Length > 0 && name.Length <= MaxNameLength && !name.Any(char.IsControl);

        /// <summary>한 줄에 하나씩. 읽기 쉽도록 진법과 초 설정은 따르지 않는다.</summary>
        public static IReadOnlyList<string> Format(DateTime utcNow, TimeZoneInfo local, TimeSettings settings)
        {
            var today = TimeZoneInfo.ConvertTimeFromUtc(utcNow, local).Date;
            var style = new TimeSettings { Format = settings.Format, PeriodLabel = settings.PeriodLabel };
            var lines = new List<string>();
            foreach (var clock in settings.WorldClocks)
            {
                if (FindZone(clock.ZoneId) is not TimeZoneInfo zone) continue;
                var time = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
                var day = time.Date < today ? "전날 " : time.Date > today ? "다음 날 " : "";
                lines.Add(clock.Name + " " + day + ClockFace.Create(time, style));
            }
            return lines;
        }

        private static TimeZoneInfo? FindZone(string id)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception error) when (error is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                return null;
            }
        }
    }
}
