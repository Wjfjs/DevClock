using Xunit;
using static DevClock.Core.Tests.TestMonitors;

namespace DevClock.Core.Tests
{
    public class MonitorSelectorTests
    {
        private static readonly Placement HomePlace = new(Corner.TopRight, 24, 24);
        private static readonly Placement Dragged = new(Corner.BottomLeft, 5, 6);

        [Fact] // M3, M4, M5
        public void 원래_모니터가_사라졌다_돌아오면_원래_위치로_복귀한다()
        {
            var settings = new PositionSettings { MonitorId = "sub", Home = HomePlace };

            var unplugged = MonitorSelector.Select(new[] { Main }, settings.MonitorId)!;
            Assert.Equal(new MonitorSelection(Main, true), unplugged);
            MonitorSelector.ApplyDrag(settings, unplugged, Main, Dragged);

            var restored = MonitorSelector.Select(new[] { Main, Sub }, settings.MonitorId)!;
            Assert.Equal(new MonitorSelection(Sub, false), restored);
            Assert.Equal(HomePlace, MonitorSelector.PlacementFor(restored, settings));
        }

        [Fact] // M6
        public void 임시_표시_중_모니터를_고르면_그_모니터가_원래_모니터가_된다()
        {
            var settings = new PositionSettings { MonitorId = "unplugged", Home = HomePlace, Temporary = Dragged };

            MonitorSelector.Choose(settings, "main");

            var selection = MonitorSelector.Select(new[] { Main }, settings.MonitorId)!;
            Assert.False(selection.IsTemporary);
            Assert.Equal(HomePlace, MonitorSelector.PlacementFor(selection, settings));
        }

        [Fact] // M10
        public void 관계없는_모니터가_연결되거나_빠져도_그대로_있다()
        {
            var before = MonitorSelector.Select(new[] { Main, Sub }, "sub");

            Assert.Equal(before, MonitorSelector.Select(new[] { Third, Main, Sub }, "sub"));
        }

        [Fact] // M1
        public void 자동이면_주_모니터가_아닌_첫_번째_모니터를_고른다() =>
            Assert.Equal(new MonitorSelection(Sub, false),
                MonitorSelector.Select(new[] { Main, Sub, Third }, null));

        [Fact] // M2
        public void 자동인데_서브가_없으면_주_모니터에_임시로_표시한다() =>
            Assert.Equal(new MonitorSelection(Main, true),
                MonitorSelector.Select(new[] { Main }, null));

        [Fact]
        public void 저장된_모니터가_있으면_그_모니터를_고른다() =>
            Assert.Equal(new MonitorSelection(Third, false),
                MonitorSelector.Select(new[] { Main, Sub, Third }, "third"));

        [Fact]
        public void 저장된_모니터가_없으면_주_모니터에_임시로_표시한다() =>
            Assert.Equal(new MonitorSelection(Main, true),
                MonitorSelector.Select(new[] { Sub, Main }, "unplugged"));

        [Fact]
        public void 모니터_목록이_비어_있으면_고르지_않는다() =>
            Assert.Null(MonitorSelector.Select(new MonitorInfo[0], null));

        [Theory] // P8: 두 모니터의 경계는 x=1920
        [InlineData(1830, "sub")]  // 중심 1930
        [InlineData(1810, "main")] // 중심 1910
        public void 두_모니터에_걸치면_시계_중심이_있는_모니터를_고른다(int x, string expected) =>
            Assert.Equal(expected,
                MonitorSelector.FindAt(new[] { Main, Sub }, new PixelRect(x, 100, 200, 60))?.Id);

        [Theory] // P9
        [InlineData(-900, 500, "main")]
        [InlineData(5000, 0, "sub")]
        [InlineData(500, 1060, "main")] // 작업 표시줄 위
        public void 중심이_모든_모니터_밖이면_가장_가까운_모니터를_고른다(int x, int y, string expected) =>
            Assert.Equal(expected,
                MonitorSelector.FindAt(new[] { Main, Sub }, new PixelRect(x, y, 200, 60))?.Id);

        [Fact]
        public void 원래_모니터_안에서_드래그하면_위치만_바꾼다()
        {
            var settings = new PositionSettings { Home = HomePlace };

            MonitorSelector.ApplyDrag(settings, new MonitorSelection(Sub, false), Sub, Dragged);

            Assert.Null(settings.MonitorId); // 자동 선택 유지
            Assert.Equal(Dragged, settings.Home);
        }

        [Fact] // M7
        public void 다른_모니터로_드래그하면_그_모니터가_원래_모니터가_된다()
        {
            var settings = new PositionSettings { Home = HomePlace };

            MonitorSelector.ApplyDrag(settings, new MonitorSelection(Sub, false), Main, Dragged);

            Assert.Equal("main", settings.MonitorId);
            Assert.Equal(Dragged, settings.Home);
        }

        [Fact]
        public void 임시_표시_중_드래그하면_임시_위치만_바꾼다()
        {
            var settings = new PositionSettings { MonitorId = "sub", Home = HomePlace };

            MonitorSelector.ApplyDrag(settings, new MonitorSelection(Main, true), Main, Dragged);

            Assert.Equal("sub", settings.MonitorId);
            Assert.Equal(HomePlace, settings.Home);
            Assert.Equal(Dragged, settings.Temporary);
        }

        [Fact]
        public void 임시_표시_중에는_임시_위치를_쓰고_없으면_원래_위치를_쓴다()
        {
            var temporary = new MonitorSelection(Main, true);
            var settings = new PositionSettings { Home = HomePlace };
            Assert.Equal(HomePlace, MonitorSelector.PlacementFor(temporary, settings));

            settings.Temporary = Dragged;
            Assert.Equal(Dragged, MonitorSelector.PlacementFor(temporary, settings));
            Assert.Equal(HomePlace, MonitorSelector.PlacementFor(new MonitorSelection(Sub, false), settings));
        }
    }
}
