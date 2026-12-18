using System.Collections.Generic;

namespace DevClock.Core
{
    /// <summary>시각을 다른 진법으로 바꾼다.</summary>
    public static class Radix
    {
        public const int Default = 10;

        private const string AllDigits = "0123456789ABCDEF";

        public static IReadOnlyList<int> Supported { get; } = new[] { 2, 3, 8, 10, 12, 16 };

        public static string DigitsOf(int radix) => AllDigits.Substring(0, radix);

        /// <summary>시각에 따라 폭이 바뀌지 않게, 가장 큰 값의 자릿수에 맞춰 앞을 0으로 채운다.</summary>
        public static string Convert(int value, int radix, int maxValue)
        {
            var text = "";
            for (; maxValue > 0; maxValue /= radix, value /= radix)
                text = AllDigits[value % radix] + text;
            return text;
        }
    }
}
