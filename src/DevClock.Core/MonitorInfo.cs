namespace DevClock.Core
{
    /// <param name="Id">연결 순서가 바뀌어도 변하지 않는 장치 고유 경로</param>
    /// <param name="WorkArea">작업 표시줄을 뺀 영역</param>
    /// <param name="Scale">화면 배율. 100%는 1.0</param>
    public sealed record MonitorInfo(string Id, bool IsPrimary, PixelRect WorkArea, double Scale);
}
