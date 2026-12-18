namespace DevClock.Core
{
    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>모서리와 그 모서리에서 떨어진 거리. 거리는 배율 100% 기준이다.</summary>
    public sealed record Placement(Corner Corner, double OffsetX, double OffsetY)
    {
        public static readonly Placement Default = new Placement(Corner.TopRight, 24, 24);
    }
}
