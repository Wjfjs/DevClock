namespace DevClock.Core
{
    public sealed class PositionSettings
    {
        /// <summary>원래 모니터. null이면 자동으로 고른다.</summary>
        public string? MonitorId { get; set; }

        /// <summary>원래 모니터에서의 위치</summary>
        public Placement Home { get; set; } = Placement.Default;

        /// <summary>원래 모니터가 없어 주 모니터에 임시로 있을 때의 위치. null이면 Home을 쓴다.</summary>
        public Placement? Temporary { get; set; }

        public bool Locked { get; set; }
        public bool Snap { get; set; } = true;

        /// <summary>작업 표시줄 위에도 놓을 수 있는지 여부</summary>
        public bool OverTaskbar { get; set; }
    }
}
