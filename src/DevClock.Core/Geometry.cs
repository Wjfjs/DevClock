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
