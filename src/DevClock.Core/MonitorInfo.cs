namespace DevClock.Core
{
    /// <param name="Id">연결 순서가 바뀌어도 변하지 않는 장치 고유 경로</param>
    /// <param name="WorkArea">시계를 놓을 수 있는 영역. 작업 표시줄 위에도 놓기를 켜지 않으면 작업 표시줄을 뺀다</param>
    /// <param name="Scale">화면 배율. 100%는 1.0</param>
    public sealed record MonitorInfo(string Id, bool IsPrimary, PixelRect WorkArea, double Scale)
    {
        /// <summary>설정 창에 보여 줄 이름</summary>
        public string Label { get; init; } = "";
    }
}
