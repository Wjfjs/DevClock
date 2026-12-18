using System;

namespace DevClock.Core
{
    /// <summary>저장된 위치와 실제 화면 좌표를 서로 변환한다.</summary>
    public static class PositionCalculator
    {
        public const double SnapDistance = 16;

        public static PixelPoint Locate(MonitorInfo monitor, Placement placement, PixelSize clock)
        {
            var area = monitor.WorkArea;
            var offsetX = (int)Math.Round(placement.OffsetX * monitor.Scale);
            var offsetY = (int)Math.Round(placement.OffsetY * monitor.Scale);
            var isLeft = placement.Corner is Corner.TopLeft or Corner.BottomLeft;
            var isTop = placement.Corner is Corner.TopLeft or Corner.TopRight;

            return KeepInside(area, clock, new PixelPoint(
                isLeft ? area.X + offsetX : area.Right - offsetX - clock.Width,
                isTop ? area.Y + offsetY : area.Bottom - offsetY - clock.Height));
        }

        public static Placement Capture(MonitorInfo monitor, PixelPoint position, PixelSize clock)
        {
            var area = monitor.WorkArea;
            var inside = KeepInside(area, clock, position);
            var left = inside.X - area.X;
            var right = area.Right - inside.X - clock.Width;
            var top = inside.Y - area.Y;
            var bottom = area.Bottom - inside.Y - clock.Height;

            var corner = top <= bottom
                ? (left <= right ? Corner.TopLeft : Corner.TopRight)
                : (left <= right ? Corner.BottomLeft : Corner.BottomRight);

            return new Placement(
                corner, Math.Min(left, right) / monitor.Scale, Math.Min(top, bottom) / monitor.Scale);
        }

        /// <summary>가장자리에 가까우면 붙인다.</summary>
        public static Placement Snap(Placement placement) =>
            placement with
            {
                OffsetX = placement.OffsetX <= SnapDistance ? 0 : placement.OffsetX,
                OffsetY = placement.OffsetY <= SnapDistance ? 0 : placement.OffsetY
            };

        // 시계가 작업 영역보다 크면 왼쪽 위를 맞춘다.
        private static PixelPoint KeepInside(PixelRect area, PixelSize clock, PixelPoint point) =>
            new PixelPoint(
                Math.Max(area.X, Math.Min(point.X, area.Right - clock.Width)),
                Math.Max(area.Y, Math.Min(point.Y, area.Bottom - clock.Height)));
    }
}
