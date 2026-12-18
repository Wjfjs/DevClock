using Xunit;
using static DevClock.Core.Tests.TestMonitors;

namespace DevClock.Core.Tests
{
    public class PositionCalculatorTests
    {
        [Fact] // P1
        public void 서브_모니터_오른쪽_위에_배치한다() =>
            Assert.Equal(new PixelPoint(4256, -336),
                PositionCalculator.Locate(Sub, new Placement(Corner.TopRight, 24, 24), Clock));

        [Theory]
        [InlineData(Corner.TopRight, 1696, 24)]     // P2
        [InlineData(Corner.BottomRight, 1696, 956)] // P3
        [InlineData(Corner.TopLeft, 24, 24)]
        [InlineData(Corner.BottomLeft, 24, 956)]
        public void 주_모니터의_각_모서리에_배치한다(Corner corner, int x, int y) =>
            Assert.Equal(new PixelPoint(x, y),
                PositionCalculator.Locate(Main, new Placement(corner, 24, 24), Clock));

        [Fact] // P4
        public void 드래그한_위치를_가까운_모서리_기준으로_저장한다() =>
            Assert.Equal(new Placement(Corner.TopLeft, 30, 60),
                PositionCalculator.Capture(Sub, new PixelPoint(1950, -300), Clock));

        [Theory]
        [InlineData(100, 100)]
        [InlineData(1500, 100)]
        [InlineData(100, 900)]
        [InlineData(1500, 900)]
        public void 저장한_위치로_다시_배치하면_같은_자리다(int x, int y)
        {
            var monitor = Main with { Scale = 1.5 };
            var placement = PositionCalculator.Capture(monitor, new PixelPoint(x, y), Clock);

            Assert.Equal(new PixelPoint(x, y), PositionCalculator.Locate(monitor, placement, Clock));
        }

        [Fact]
        public void 화면_밖에_걸치게_놓으면_안쪽_위치로_저장한다() =>
            Assert.Equal(new Placement(Corner.TopRight, 0, 0),
                PositionCalculator.Capture(Main, new PixelPoint(1850, -20), Clock));

        [Theory] // P5
        [InlineData(Corner.TopRight, 0, 980)]
        [InlineData(Corner.TopLeft, 1720, 980)]
        public void 저장된_거리가_화면보다_크면_작업_영역_안으로_보정한다(Corner corner, int x, int y) =>
            Assert.Equal(new PixelPoint(x, y),
                PositionCalculator.Locate(Main, new Placement(corner, 9999, 9999), Clock));

        [Fact] // P6
        public void 시계가_작업_영역보다_크면_왼쪽_위에_맞춘다() =>
            Assert.Equal(new PixelPoint(1920, -360),
                PositionCalculator.Locate(Sub, Placement.Default, new PixelSize(3000, 2000)));

        [Theory] // P10
        [InlineData(16, 100, 0, 100)]
        [InlineData(17, 100, 17, 100)]
        [InlineData(100, 5, 100, 0)]
        [InlineData(3, 4, 0, 0)]
        public void 가장자리에_가까우면_붙인다(double x, double y, double expectedX, double expectedY) =>
            Assert.Equal(new Placement(Corner.BottomRight, expectedX, expectedY),
                PositionCalculator.Snap(new Placement(Corner.BottomRight, x, y)));

        [Fact] // P7
        public void 배율이_높으면_거리도_같은_비율로_늘린다() =>
            Assert.Equal(new PixelPoint(4144, -324),
                PositionCalculator.Locate(
                    Sub with { Scale = 1.5 }, new Placement(Corner.TopRight, 24, 24), new PixelSize(300, 90)));
    }
}
