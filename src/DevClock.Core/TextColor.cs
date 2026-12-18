using System.Globalization;
using System.Text.RegularExpressions;

namespace DevClock.Core
{
    /// <summary>"#RRGGBB" 형식의 글자색</summary>
    public static class TextColor
    {
        public static bool IsValid(string? color) =>
            color != null && Regex.IsMatch(color, @"\A#[0-9A-Fa-f]{6}\z");

        public static bool IsDark(string color)
        {
            var rgb = int.Parse(color.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            // 사람 눈이 느끼는 밝기에 맞춘 가중치
            var brightness = 0.299 * (rgb >> 16) + 0.587 * (rgb >> 8 & 0xFF) + 0.114 * (rgb & 0xFF);
            return brightness < 128;
        }
    }
}
