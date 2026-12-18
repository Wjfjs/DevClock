namespace DevClock.Core.Tests
{
    /// <summary>실제 사용 환경과 같은 모니터 구성</summary>
    internal static class TestMonitors
    {
        public static readonly MonitorInfo Main = new("main", true, new PixelRect(0, 0, 1920, 1040), 1.0);
        public static readonly MonitorInfo Sub = new("sub", false, new PixelRect(1920, -360, 2560, 1400), 1.0);
        public static readonly MonitorInfo Third = new("third", false, new PixelRect(-1280, 0, 1280, 984), 1.0);
        public static readonly PixelSize Clock = new(200, 60);
    }
}
