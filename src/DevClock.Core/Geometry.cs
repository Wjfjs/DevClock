namespace DevClock.Core
{
    // 좌표와 크기는 모두 실제 화면 픽셀이다.

    public readonly record struct PixelPoint(int X, int Y);

    public readonly record struct PixelSize(int Width, int Height);

    public readonly record struct PixelRect(int X, int Y, int Width, int Height)
    {
        public int Right => X + Width;
        public int Bottom => Y + Height;
    }
}

namespace System.Runtime.CompilerServices
{
    // .NET Framework에는 없지만 record의 init 속성을 컴파일할 때 필요하다.
    internal static class IsExternalInit { }
}
