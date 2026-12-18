using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>Windows 이벤트 기록에서 마지막으로 전원을 켠 시각을 찾는다. 관리자 권한은 필요 없다.</summary>
    internal static class PowerOnSource
    {
        private const string Query =
            "*[System[Provider[@Name='Microsoft-Windows-Kernel-Boot'] and (EventID=27)]]";

        // 최대 절전을 여러 번 쓴 경우까지 찾되, 기록 전체를 읽지는 않는다.
        private const int MaxRecords = 50;

        /// <summary>지금까지의 시간을 구한다. 기록을 읽느라 0.1초쯤 걸리므로 화면을 그리는 흐름에서 부르지 않는다.</summary>
        public static TimeSpan ReadUptime()
        {
            var records = ReadBoots();
            return Uptime.SincePowerOn(records, DateTime.UtcNow, NativeMethods.SinceKernelStart());
        }

        private static List<BootRecord> ReadBoots()
        {
            var boots = new List<BootRecord>();
            try
            {
                var query = new EventLogQuery("System", PathType.LogName, Query) { ReverseDirection = true };
                using var reader = new EventLogReader(query);
                while (boots.Count < MaxRecords)
                {
                    using var record = reader.ReadEvent();
                    if (record == null) break;
                    if (record.TimeCreated is not DateTime time || record.Properties.Count == 0) continue;

                    var type = (BootType)Convert.ToInt32(record.Properties[0].Value);
                    boots.Add(new BootRecord(time.ToUniversalTime(), type));
                    if (type != BootType.Hibernation) break;
                }
            }
            catch (Exception error) when (error is EventLogException or UnauthorizedAccessException
                or FormatException or InvalidCastException or OverflowException)
            {
                // 기록을 읽을 수 없는 PC에서는 Windows의 경과 시간으로 대신한다.
            }
            return boots;
        }
    }
}
