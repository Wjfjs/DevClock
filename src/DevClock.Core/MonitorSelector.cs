using System;
using System.Collections.Generic;
using System.Linq;

namespace DevClock.Core
{
    /// <param name="IsTemporary">원래 모니터가 없어 주 모니터에 임시로 표시하는지 여부</param>
    public sealed record MonitorSelection(MonitorInfo Monitor, bool IsTemporary);

    /// <summary>시계를 표시할 모니터를 고르고, 옮긴 결과를 설정에 반영한다.</summary>
    public static class MonitorSelector
    {
        /// <param name="monitorId">원래 모니터. null이면 주 모니터가 아닌 첫 번째 모니터를 쓴다.</param>
        public static MonitorSelection? Select(IReadOnlyList<MonitorInfo> monitors, string? monitorId)
        {
            var home = monitors.FirstOrDefault(m => monitorId == null ? !m.IsPrimary : m.Id == monitorId);
            if (home != null) return new MonitorSelection(home, false);

            var fallback = monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors.FirstOrDefault();
            return fallback == null ? null : new MonitorSelection(fallback, true);
        }

        /// <summary>시계 중심이 있거나 중심에서 가장 가까운 모니터를 찾는다.</summary>
        public static MonitorInfo? FindAt(IReadOnlyList<MonitorInfo> monitors, PixelRect clock)
        {
            var x = clock.X + clock.Width / 2;
            var y = clock.Y + clock.Height / 2;
            return monitors.OrderBy(m => DistanceSquared(m.WorkArea, x, y)).FirstOrDefault();
        }

        public static Placement PlacementFor(MonitorSelection selection, PositionSettings settings) =>
            selection.IsTemporary ? settings.Temporary ?? settings.Home : settings.Home;

        /// <param name="monitorId">null이면 자동</param>
        public static void Choose(PositionSettings settings, string? monitorId) =>
            settings.MonitorId = monitorId;

        public static void ApplyDrag(
            PositionSettings settings, MonitorSelection from, MonitorInfo to, Placement placement)
        {
            if (from.IsTemporary)
            {
                settings.Temporary = placement;
                return;
            }

            settings.Home = placement;
            if (to.Id != from.Monitor.Id) settings.MonitorId = to.Id;
        }

        private static long DistanceSquared(PixelRect area, int x, int y)
        {
            long dx = Math.Max(0, Math.Max(area.X - x, x - (area.Right - 1)));
            long dy = Math.Max(0, Math.Max(area.Y - y, y - (area.Bottom - 1)));
            return dx * dx + dy * dy;
        }
    }
}
