using Xunit;

namespace DevClock.Core.Tests
{
    public class AutoStartStatusTests
    {
        private const string Exe = @"C:\Program Files\DevClock\DevClock.exe";

        [Fact]
        public void 공백이_있는_경로도_실행되도록_따옴표로_감싼다() =>
            Assert.Equal("\"" + Exe + "\"", AutoStartStatus.CommandFor(Exe));

        [Theory]
        [InlineData(null, null, false)]                  // 등록 안 됨
        [InlineData("\"" + Exe + "\"", null, true)]
        [InlineData(Exe, null, true)]
        [InlineData("\"c:\\program files\\devclock\\DEVCLOCK.EXE\"", null, true)]
        [InlineData("\"D:\\옛 위치\\DevClock.exe\"", null, false)]
        [InlineData("\"" + Exe + "\"", new byte[] { 2, 0 }, true)]  // 작업 관리자에서 사용
        [InlineData("\"" + Exe + "\"", new byte[] { 6, 0 }, true)]
        [InlineData("\"" + Exe + "\"", new byte[] { 3, 0 }, false)] // 작업 관리자에서 사용 안 함
        [InlineData("\"" + Exe + "\"", new byte[0], true)]
        public void 등록_값과_작업_관리자_상태로_켜짐을_판단한다(string? command, byte[]? approval, bool expected) =>
            Assert.Equal(expected, AutoStartStatus.IsEnabled(command, approval, Exe));
    }
}
