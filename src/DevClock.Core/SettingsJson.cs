using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace DevClock.Core
{
    /// <summary>
    /// 설정을 JSON으로 바꾼다. 값 하나가 잘못돼도 나머지를 살리기 위해 항목별로 읽는다.
    /// </summary>
    public static class SettingsJson
    {
        private static readonly Dictionary<TimeFormat, string> Formats = new()
        {
            [TimeFormat.Hour12] = "12h",
            [TimeFormat.Hour24] = "24h"
        };

        private static readonly Dictionary<PeriodLabel, string> Labels = new()
        {
            [PeriodLabel.Korean] = "korean",
            [PeriodLabel.English] = "english",
            [PeriodLabel.None] = "none"
        };

        private static readonly Dictionary<ClockLayout, string> Layouts = new()
        {
            [ClockLayout.Auto] = "auto",
            [ClockLayout.Line] = "line",
            [ClockLayout.Rows] = "rows",
            [ClockLayout.Dots] = "dots"
        };

        private static readonly Dictionary<DigitAnimation, string> Animations = new()
        {
            [DigitAnimation.None] = "none",
            [DigitAnimation.Fade] = "fade",
            [DigitAnimation.Slide] = "slide",
            [DigitAnimation.Flip] = "flip"
        };

        private static readonly Dictionary<Corner, string> Corners = new()
        {
            [Corner.TopLeft] = "topLeft",
            [Corner.TopRight] = "topRight",
            [Corner.BottomLeft] = "bottomLeft",
            [Corner.BottomRight] = "bottomRight"
        };

        public static string Write(AppSettings settings)
        {
            var time = settings.Time;
            var look = settings.Look;
            var position = settings.Position;
            var behavior = settings.Behavior;

            var root = Object("root",
                Number("schemaVersion", AppSettings.CurrentSchemaVersion),
                Object("time",
                    Text("format", Formats[time.Format]),
                    Text("periodLabel", Labels[time.PeriodLabel]),
                    Number("radix", time.Radix),
                    Flag("showSeconds", time.ShowSeconds),
                    Flag("showDate", time.ShowDate),
                    Flag("showWeekday", time.ShowWeekday),
                    Flag("showUptime", time.ShowUptime),
                    Item("worldClocks", "array", time.WorldClocks.Select(c =>
                        Object("item", Text("timeZone", c.ZoneId), Text("name", c.Name))))),
                Object("look",
                    Text("theme", look.ThemeId),
                    Number("fontSize", look.FontSize),
                    Number("opacity", look.Opacity),
                    Text("textColor", look.TextColor),
                    Flag("background", look.Background),
                    Text("layout", Layouts[look.Layout]),
                    Text("animation", Animations[look.Animation])),
                Object("position",
                    Text("monitor", position.MonitorId),
                    PlacementObject("home", position.Home),
                    PlacementObject("temporary", position.Temporary),
                    Flag("locked", position.Locked),
                    Flag("snap", position.Snap),
                    Flag("overTaskbar", position.OverTaskbar)),
                Object("behavior",
                    Flag("clickThrough", behavior.ClickThrough),
                    Flag("hideOnFullscreen", behavior.HideOnFullscreen)));

            using var stream = new MemoryStream();
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), false, true))
                root.WriteTo(writer);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <param name="isNewer">이 앱보다 새로운 버전이 만든 파일인지 여부</param>
        /// <exception cref="FormatException">JSON 객체로 읽을 수 없을 때</exception>
        public static AppSettings Read(string json, out bool isNewer)
        {
            var root = Parse(json);
            var time = root.Element("time");
            var look = root.Element("look");
            var position = root.Element("position");
            var behavior = root.Element("behavior");

            isNewer = ReadNumber(root, "schemaVersion") > AppSettings.CurrentSchemaVersion;
            return new AppSettings
            {
                Time =
                {
                    Format = ReadChoice(time, "format", Formats, TimeFormat.Hour12),
                    PeriodLabel = ReadChoice(time, "periodLabel", Labels, PeriodLabel.Korean),
                    Radix = ReadRadix(time),
                    ShowSeconds = ReadFlag(time, "showSeconds"),
                    ShowDate = ReadFlag(time, "showDate"),
                    ShowWeekday = ReadFlag(time, "showWeekday"),
                    ShowUptime = ReadFlag(time, "showUptime"),
                    WorldClocks = ReadWorldClocks(time)
                },
                Look =
                {
                    ThemeId = ReadText(look, "theme") ?? Theme.DefaultId,
                    FontSize = ReadInteger(look, "fontSize",
                        LookSettings.MinFontSize, LookSettings.MaxFontSize, LookSettings.DefaultFontSize),
                    Opacity = ReadInteger(look, "opacity",
                        LookSettings.MinOpacity, LookSettings.MaxOpacity, LookSettings.MaxOpacity),
                    TextColor = ReadTextColor(look),
                    Background = ReadFlag(look, "background"),
                    Layout = ReadChoice(look, "layout", Layouts, ClockLayout.Auto),
                    Animation = ReadChoice(look, "animation", Animations, DigitAnimation.None)
                },
                Position =
                {
                    MonitorId = ReadText(position, "monitor"),
                    Home = ReadPlacement(position, "home") ?? Placement.Default,
                    Temporary = ReadPlacement(position, "temporary"),
                    Locked = ReadFlag(position, "locked"),
                    Snap = ReadFlag(position, "snap", fallback: true),
                    OverTaskbar = ReadFlag(position, "overTaskbar")
                },
                Behavior =
                {
                    ClickThrough = ReadFlag(behavior, "clickThrough"),
                    HideOnFullscreen = ReadFlag(behavior, "hideOnFullscreen")
                }
            };
        }

        internal static XElement Parse(string json)
        {
            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(
                    Encoding.UTF8.GetBytes(json), new XmlDictionaryReaderQuotas());
                var root = XElement.Load(reader);
                if (TypeOf(root) == "object") return root;
            }
            catch (Exception error) when (error is XmlException or InvalidOperationException)
            {
                throw new FormatException("JSON이 올바르지 않습니다.", error);
            }
            throw new FormatException("JSON 객체가 아닙니다.");
        }

        private static XElement Item(string name, string type, object? content) =>
            new XElement(name, new XAttribute("type", type), content);

        private static XElement Object(string name, params XElement[] items) => Item(name, "object", items);
        private static XElement Number(string name, double value) =>
            Item(name, "number", value.ToString("R", CultureInfo.InvariantCulture));
        private static XElement Flag(string name, bool value) => Item(name, "boolean", value ? "true" : "false");
        private static XElement Text(string name, string? value) =>
            value == null ? Item(name, "null", null) : Item(name, "string", value);

        private static XElement PlacementObject(string name, Placement? value) =>
            value == null
                ? Item(name, "null", null)
                : Object(name,
                    Text("corner", Corners[value.Corner]),
                    Number("offsetX", value.OffsetX),
                    Number("offsetY", value.OffsetY));

        internal static string? TypeOf(XElement? item) => (string?)item?.Attribute("type");

        private static string? ReadValue(XElement? parent, string name, string type)
        {
            var item = parent?.Element(name);
            return TypeOf(item) == type ? item!.Value : null;
        }

        private static string? ReadText(XElement? parent, string name) => ReadValue(parent, name, "string");

        private static bool ReadFlag(XElement? parent, string name, bool fallback = false) =>
            ReadValue(parent, name, "boolean") is string value ? value == "true" : fallback;

        private static string? ReadTextColor(XElement? look)
        {
            var color = ReadText(look, "textColor");
            return TextColor.IsValid(color) ? color : null;
        }

        private static IReadOnlyList<WorldClock> ReadWorldClocks(XElement? time)
        {
            var list = time?.Element("worldClocks");
            if (TypeOf(list) != "array") return Array.Empty<WorldClock>();
            return list!.Elements()
                .Select(item => new WorldClock(ReadText(item, "timeZone") ?? "", ReadText(item, "name") ?? ""))
                .Where(c => c.ZoneId.Length > 0 && WorldClock.IsValidName(c.Name))
                .Take(WorldClock.MaxCount)
                .ToArray();
        }

        private static int ReadRadix(XElement? time)
        {
            var value = ReadNumber(time, "radix");
            return Radix.Supported.Any(r => r == value) ? (int)value!.Value : Radix.Default;
        }

        private static double? ReadNumber(XElement? parent, string name) =>
            double.TryParse(ReadValue(parent, name, "number"), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var value) && !double.IsInfinity(value) && !double.IsNaN(value)
                ? value
                : null;

        private static T ReadChoice<T>(XElement? parent, string name, Dictionary<T, string> choices, T fallback)
            where T : struct
        {
            var text = ReadText(parent, name);
            return choices.Where(c => c.Value == text).Select(c => (T?)c.Key).FirstOrDefault() ?? fallback;
        }

        private static int ReadInteger(XElement? parent, string name, int min, int max, int fallback) =>
            ReadNumber(parent, name) is double value && value >= min && value <= max ? (int)value : fallback;

        private static Placement? ReadPlacement(XElement? position, string name)
        {
            var item = position?.Element(name);
            return ReadNumber(item, "offsetX") is double x and >= 0 && ReadNumber(item, "offsetY") is double y and >= 0
                ? new Placement(ReadChoice(item, "corner", Corners, Placement.Default.Corner), x, y)
                : null;
        }
    }
}
