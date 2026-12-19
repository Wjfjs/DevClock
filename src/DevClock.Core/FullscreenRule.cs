using System.Collections.Generic;
using System.Linq;

namespace DevClock.Core
{
    /// <param name="ClassName">Windows 창 클래스 이름</param>
    /// <param name="HasFrame">제목 표시줄이나 크기 조절 테두리가 있는지 여부. 전체 화면이 되면 보통 사라진다.</param>
    public sealed record WindowInfo(PixelRect Bounds, string ClassName, bool IsMaximized = false, bool HasFrame = false);

    /// <summary>전체 화면 앱 때문에 시계를 숨겨야 하는지 판단한다.</summary>
    public static class FullscreenRule
    {
        // 화면 전체를 덮지만 앱이 아닌 Windows의 창: 바탕 화면, 시작 메뉴와 검색, Alt+Tab과 작업 보기
        private static readonly HashSet<string> ShellClasses = new()
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow",
            "MultitaskingViewFrame", "XamlExplorerHostIslandWindow", "ForegroundStaging"
        };

        /// <param name="frontToBack">보이는 창을 앞에 있는 것부터 나열한 목록</param>
        public static bool ShouldHide(IEnumerable<WindowInfo> frontToBack, PixelRect monitor, PixelRect workArea)
        {
            // 지금 쓰는 창이 다른 모니터에 있어도 이 모니터의 영상은 계속 전체 화면이므로, 순서대로 살펴본다.
            foreach (var window in frontToBack.Where(w => !ShellClasses.Contains(w.ClassName)))
            {
                // 작업 표시줄이 없는 모니터에서는 최대화한 일반 창도 화면 전체를 덮는다.
                if (Covers(window.Bounds, monitor) && !(window.IsMaximized && window.HasFrame)) return true;
                if (Covers(window.Bounds, workArea)) return false;
            }
            return false;
        }

        private static bool Covers(PixelRect window, PixelRect area) =>
            window.X <= area.X && window.Y <= area.Y && window.Right >= area.Right && window.Bottom >= area.Bottom;
    }
}
