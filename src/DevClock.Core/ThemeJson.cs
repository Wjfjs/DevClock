using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DevClock.Core
{
    /// <summary>
    /// 테마 파일을 읽는다. 일부만 적용된 테마는 알아보기 어려우므로, 잘못된 값이 하나라도 있으면 전체를 거부한다.
    /// </summary>
    public static class ThemeJson
    {
        private const int MaxNameLength = 40;

        /// <exception cref="FormatException">JSON이 아니거나 잘못된 값이 있을 때</exception>
        public static Theme Read(string json, string id)
        {
            var root = SettingsJson.Parse(json);
            var background = Child(root, "background");
            var padding = Child(root, "padding");
            var basis = Theme.Default;

            return new Theme(id, Text(root, "name", id, IsName))
            {
                Font = Text(root, "font", basis.Font, IsFontName),
                FontWeight = Integer(root, "fontWeight", basis.FontWeight, 100, 900),
                TextColor = Text(root, "textColor", basis.TextColor, TextColor.IsValid),
                ShowBackground = Flag(background, "show", basis.ShowBackground),
                BackgroundColor = Text(background, "color", basis.BackgroundColor, TextColor.IsValid),
                BackgroundOpacity = Integer(background, "opacity", basis.BackgroundOpacity, 0, 100),
                CornerRadius = Integer(background, "cornerRadius", basis.CornerRadius, 0, 50),
                PaddingX = Integer(padding, "horizontal", basis.PaddingX, 0, 100),
                PaddingY = Integer(padding, "vertical", basis.PaddingY, 0, 100)
            };
        }

        private static bool IsName(string name) => name.Trim().Length > 0 && name.Length <= MaxNameLength;

        // WPF는 글꼴 이름 자리에 적힌 인터넷 주소나 네트워크 폴더에서도 글꼴을 읽으므로, 이름에 쓰는 글자만 받는다.
        private static bool IsFontName(string font) => Regex.IsMatch(font, @"\A[\p{L}\p{N}][\p{L}\p{N} _-]{0,63}\z");

        private static XElement? Child(XElement root, string name)
        {
            var item = root.Element(name);
            return item == null || SettingsJson.TypeOf(item) == "object" ? item : throw Invalid(name);
        }

        private static string Text(XElement? parent, string name, string fallback, Func<string, bool> isValid)
        {
            var value = Value(parent, name, "string");
            return value == null ? fallback : isValid(value) ? value : throw Invalid(name);
        }

        private static bool Flag(XElement? parent, string name, bool fallback) =>
            Value(parent, name, "boolean") is string value ? value == "true" : fallback;

        private static int Integer(XElement? parent, string name, int fallback, int min, int max)
        {
            var value = Value(parent, name, "number");
            if (value == null) return fallback;
            return int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                   && number >= min && number <= max
                ? number
                : throw Invalid(name);
        }

        private static string? Value(XElement? parent, string name, string type)
        {
            var item = parent?.Element(name);
            return item == null ? null : SettingsJson.TypeOf(item) == type ? item.Value : throw Invalid(name);
        }

        private static FormatException Invalid(string name) => new("테마의 " + name + " 값이 올바르지 않습니다.");
    }
}
