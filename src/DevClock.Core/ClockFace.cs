using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DevClock.Core
{
    /// <summary>화면에 그릴 시각. 자리마다 따로 그릴 수 있도록 시, 분, 초를 나눠 둔다.</summary>
    public sealed class ClockFace
    {
        private ClockFace(string? before, IReadOnlyList<string> parts, string? after)
        {
            Before = before;
            Parts = parts;
            After = after;
        }

        /// <summary>시각 앞의 표기(오전, 오후)</summary>
        public string? Before { get; }

        /// <summary>시각 뒤의 표기(AM, PM)</summary>
        public string? After { get; }

        /// <summary>시, 분, 초 순서. 초를 끄면 두 개다.</summary>
        public IReadOnlyList<string> Parts { get; }

        public static ClockFace Create(DateTime time, TimeSettings settings)
        {
            var is24 = settings.Format == TimeFormat.Hour24;
            var hour = is24 ? time.Hour : (time.Hour + 11) % 12 + 1;

            var parts = new List<string>
            {
                // 10진법의 12시간 형식만 앞의 0 없이 3:05처럼 표시한다.
                settings.Radix == 10 && !is24
                    ? hour.ToString(CultureInfo.InvariantCulture)
                    : Radix.Convert(hour, settings.Radix, is24 ? 23 : 12),
                Radix.Convert(time.Minute, settings.Radix, 59)
            };
            if (settings.ShowSeconds) parts.Add(Radix.Convert(time.Second, settings.Radix, 59));

            var isMorning = time.Hour < 12;
            return new ClockFace(
                !is24 && settings.PeriodLabel == PeriodLabel.Korean ? (isMorning ? "오전" : "오후") : null,
                parts,
                !is24 && settings.PeriodLabel == PeriodLabel.English ? (isMorning ? "AM" : "PM") : null);
        }

        /// <summary>숫자만 바꿔 그릴 수 있는지 여부. 아니면 자리를 다시 배치해야 한다.</summary>
        public bool HasSameShape(ClockFace? other) =>
            other != null && Before == other.Before && After == other.After &&
            Parts.Select(p => p.Length).SequenceEqual(other.Parts.Select(p => p.Length));

        public override string ToString() =>
            (Before == null ? "" : Before + " ") + string.Join(":", Parts) + (After == null ? "" : " " + After);
    }
}
