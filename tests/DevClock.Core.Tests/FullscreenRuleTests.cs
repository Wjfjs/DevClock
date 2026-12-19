using Xunit;

namespace DevClock.Core.Tests
{
    public class FullscreenRuleTests
    {
        private static readonly PixelRect Sub = new(1920, -360, 2560, 1440);
        private static readonly PixelRect SubWork = new(1920, -360, 2560, 1400);
        private static readonly PixelRect Main = new(0, 0, 1920, 1080);

        private static readonly WindowInfo Video = new(Sub, "Chrome_WidgetWin_1");
        private static readonly WindowInfo Maximized =
            new(new PixelRect(1912, -368, 2576, 1416), "Notepad", IsMaximized: true, HasFrame: true);

        private static bool Hides(params WindowInfo[] frontToBack) =>
            FullscreenRule.ShouldHide(frontToBack, Sub, SubWork);

        [Fact] // W1
        public void 같은_모니터에_전체_화면이_있으면_숨긴다() => Assert.True(Hides(Video));

        [Fact] // W2
        public void 다른_모니터의_전체_화면은_상관없다() => Assert.False(Hides(new WindowInfo(Main, "Game")));

        [Fact] // W3
        public void 최대화한_일반_창은_전체_화면이_아니다() => Assert.False(Hides(Maximized));

        [Fact] // W3: 작업 표시줄이 없는 모니터에서는 최대화한 창도 화면 전체를 덮는다.
        public void 작업_표시줄이_없는_모니터에서도_최대화와_구분한다() =>
            Assert.False(FullscreenRule.ShouldHide(
                new[] { Maximized with { Bounds = new PixelRect(1912, -368, 2576, 1456) } }, Sub, Sub));

        [Theory] // W4
        [InlineData("Progman")]
        [InlineData("WorkerW")]
        [InlineData("Windows.UI.Core.CoreWindow")] // 시작 메뉴, 검색
        [InlineData("MultitaskingViewFrame")]      // Alt+Tab
        public void 바탕_화면과_Windows_화면은_전체_화면으로_보지_않는다(string className) =>
            Assert.False(Hides(new WindowInfo(Sub, className)));

        [Fact] // W11: 서브에서 영상을 보며 메인에서 작업하는 경우
        public void 다른_모니터의_창을_쓰고_있어도_숨긴다() =>
            Assert.True(Hides(new WindowInfo(new PixelRect(100, 100, 800, 600), "Editor"), Video));

        [Fact] // W12
        public void 작은_창이_위에_떠_있어도_숨긴다() =>
            Assert.True(Hides(new WindowInfo(new PixelRect(2000, 0, 400, 300), "Chat"), Video));

        [Fact] // W13
        public void 전체_화면이_최대화한_창에_가려졌으면_표시한다() => Assert.False(Hides(Maximized, Video));

        [Fact]
        public void 창이_없으면_표시한다() => Assert.False(Hides());
    }
}
