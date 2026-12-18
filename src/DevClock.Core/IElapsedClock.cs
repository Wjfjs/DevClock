using System;

namespace DevClock.Core
{
    /// <summary>시스템 시각을 바꿔도 영향을 받지 않는 경과 시간</summary>
    public interface IElapsedClock
    {
        TimeSpan Elapsed { get; }
    }
}
