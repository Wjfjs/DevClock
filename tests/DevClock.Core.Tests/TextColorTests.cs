using Xunit;

namespace DevClock.Core.Tests
{
    public class TextColorTests
    {
        [Theory]
        [InlineData("#FFCC00", true)]
        [InlineData("#ffcc00", true)]
        [InlineData("FFCC00", false)]
        [InlineData("#FFCC00\n", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void 여섯_자리_색상_코드만_허용한다(string? color, bool expected) =>
            Assert.Equal(expected, TextColor.IsValid(color));

        [Theory] // 어두운 글자에는 밝은 윤곽을 쓴다.
        [InlineData("#000000", true)]
        [InlineData("#0000FF", true)]
        [InlineData("#FFFFFF", false)]
        [InlineData("#FFFF00", false)]
        public void 어두운_색인지_구분한다(string color, bool expected) =>
            Assert.Equal(expected, TextColor.IsDark(color));
    }
}
