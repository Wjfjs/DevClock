using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace DevClock.Core.Tests
{
    public class ThemeJsonTests
    {
        private const string Full =
            "{\"name\":\"내 테마\",\"font\":\"Cascadia Mono\",\"fontWeight\":400,\"textColor\":\"#FFCC00\"," +
            "\"background\":{\"show\":true,\"color\":\"#102030\",\"opacity\":70,\"cornerRadius\":3}," +
            "\"padding\":{\"horizontal\":20,\"vertical\":9}}";

        [Fact] // T1
        public void 모든_항목을_읽는다() =>
            Assert.Equal(
                new Theme("mine", "내 테마")
                {
                    Font = "Cascadia Mono", FontWeight = 400, TextColor = "#FFCC00", ShowBackground = true,
                    BackgroundColor = "#102030", BackgroundOpacity = 70, CornerRadius = 3, PaddingX = 20, PaddingY = 9
                },
                ThemeJson.Read(Full, "mine"));

        [Fact]
        public void 없는_항목은_기본값을_쓰고_이름은_파일_이름을_쓴다() =>
            Assert.Equal(new Theme("mine", "mine") { TextColor = "#FFCC00" },
                ThemeJson.Read("{\"textColor\":\"#FFCC00\"}", "mine"));

        [Theory] // T2
        [InlineData("")]
        [InlineData("[]")]
        [InlineData("{\"textColor\":")]
        [InlineData("{\"textColor\":\"red\"}")]
        [InlineData("{\"textColor\":null}")]
        [InlineData("{\"background\":\"#000000\"}")]
        [InlineData("{\"background\":{\"color\":\"#12345\"}}")]
        [InlineData("{\"background\":{\"show\":\"true\"}}")]
        [InlineData("{\"background\":{\"opacity\":101}}")]
        [InlineData("{\"background\":{\"cornerRadius\":-1}}")]
        [InlineData("{\"padding\":{\"horizontal\":101}}")]
        [InlineData("{\"padding\":{\"vertical\":1.5}}")]
        [InlineData("{\"fontWeight\":99}")]
        [InlineData("{\"fontWeight\":901}")]
        [InlineData("{\"name\":\" \"}")]
        public void 잘못된_값이_있으면_형식_오류를_낸다(string json) =>
            Assert.Throws<FormatException>(() => ThemeJson.Read(json, "mine"));

        [Theory] // T7: WPF는 글꼴 이름 자리에 적힌 주소에서도 글꼴을 읽는다.
        [InlineData("http://example.com/#Font")]
        [InlineData("\\\\\\\\server\\\\share\\\\#Font")]
        [InlineData("file:///C:/fonts/#Font")]
        [InlineData("./#Font")]
        [InlineData("Arial, Consolas")]
        [InlineData("")]
        public void 글꼴에_주소나_경로를_쓸_수_없다(string font) =>
            Assert.Throws<FormatException>(() => ThemeJson.Read("{\"font\":\"" + font + "\"}", "mine"));

        [Theory]
        [InlineData("맑은 고딕")]
        [InlineData("Segoe UI Variable")]
        [InlineData("D2Coding-ligature")]
        public void 설치된_글꼴_이름을_쓸_수_있다(string font) =>
            Assert.Equal(font, ThemeJson.Read("{\"font\":\"" + font + "\"}", "mine").Font);
    }

    public sealed class ThemeStoreTests : IDisposable
    {
        private readonly string _folder =
            Path.Combine(Path.GetTempPath(), "DevClock.Tests", Guid.NewGuid().ToString("N"));
        private readonly List<Exception> _errors = new();

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        private void Put(string file, string content)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, file), content);
        }

        private ThemeStore Store() => new(_folder, _errors.Add);

        [Fact]
        public void 폴더가_없으면_기본_포함_테마만_있다()
        {
            var store = Store();

            Assert.Equal(new[] { "default", "terminal", "midnight", "paper" }, store.Themes.Select(t => t.Id));
            Assert.Empty(store.FailedFiles);
            Assert.Empty(_errors);
        }

        [Fact]
        public void 폴더의_테마를_기본_포함_테마_뒤에_더한다()
        {
            Put("my.json", "{\"name\":\"내 테마\"}");

            var store = Store();

            Assert.Equal(Theme.BuiltIn.Concat(new[] { new Theme("my", "내 테마") }), store.Themes);
        }

        [Fact] // T2
        public void 잘못된_파일만_건너뛰고_알려준다()
        {
            Put("bad.json", "{");
            Put("good.json", "{}");
            Put("readme.txt", "테마가 아님");

            var store = Store();

            Assert.Equal("good", store.Themes.Last().Id);
            Assert.Equal(new[] { "bad.json" }, store.FailedFiles);
            Assert.Single(_errors);
        }

        [Fact] // T3
        public void 없는_테마를_찾으면_기본_테마를_쓴다()
        {
            var store = Store();

            Assert.Equal(Theme.Default, store.Find("없음"));
            Assert.Equal("터미널", store.Find("terminal").Name);
        }

        [Fact] // T5
        public void 기본_포함_테마와_이름이_같은_파일은_쓰지_않는다()
        {
            Put("Terminal.json", "{\"name\":\"가짜\"}");

            var store = Store();

            Assert.Equal(Theme.BuiltIn, store.Themes);
            Assert.Equal(new[] { "Terminal.json" }, store.FailedFiles);
        }

        [Theory] // T6
        [InlineData(ThemeStore.MaxFileSize, true)]
        [InlineData(ThemeStore.MaxFileSize + 1, false)]
        public void 너무_큰_파일은_읽지_않는다(int size, bool expected)
        {
            Put("big.json", "{}".PadRight(size));

            Assert.Equal(expected, Store().Themes.Any(t => t.Id == "big"));
        }

        [Fact]
        public void 다시_읽어_달라진_경우에만_알린다()
        {
            var store = Store();
            var changes = 0;
            store.Changed += () => changes++;

            store.Reload();
            Assert.Equal(0, changes);

            Put("my.json", "{}");
            store.Reload();
            Assert.Equal(1, changes);

            Put("my.json", "{\"textColor\":\"#FFCC00\"}");
            store.Reload();
            Assert.Equal(2, changes);
            Assert.Equal("#FFCC00", store.Find("my").TextColor);
        }

        [Fact] // 설정 창으로 돌아올 때마다 다시 읽으므로 로그가 쌓이지 않아야 한다.
        public void 같은_오류는_한_번만_기록한다()
        {
            Put("bad.json", "{");
            var store = Store();

            store.Reload();

            Assert.Single(_errors);
            Assert.Equal(new[] { "bad.json" }, store.FailedFiles);
        }
    }

    public class ThemeChoiceTests
    {
        private static readonly Theme Terminal = Theme.BuiltIn.Single(t => t.Id == "terminal");

        [Fact] // T4
        public void 직접_고른_글자색을_테마_색보다_먼저_쓴다()
        {
            Assert.Equal("#7CFF9B", Terminal.TextColorFor(new LookSettings()));
            Assert.Equal("#FF0000", Terminal.TextColorFor(new LookSettings { TextColor = "#FF0000" }));
        }

        [Fact] // T8
        public void 테마를_고르면_글자색과_배경만_테마를_따른다()
        {
            var settings = new AppSettings
            {
                Time = { Radix = 16 },
                Look = { TextColor = "#FF0000", FontSize = 100, Opacity = 50, Animation = DigitAnimation.Flip }
            };

            settings.ChooseTheme(Terminal);

            Assert.Equal("terminal", settings.Look.ThemeId);
            Assert.Null(settings.Look.TextColor);
            Assert.True(settings.Look.Background);
            Assert.Equal(100, settings.Look.FontSize);
            Assert.Equal(50, settings.Look.Opacity);
            Assert.Equal(DigitAnimation.Flip, settings.Look.Animation);
            Assert.Equal(16, settings.Time.Radix);
        }

        [Fact]
        public void 기본_테마로_돌아오면_배경을_끈다()
        {
            var settings = new AppSettings();
            settings.ChooseTheme(Terminal);

            settings.ChooseTheme(Theme.Default);

            Assert.Equal("default", settings.Look.ThemeId);
            Assert.False(settings.Look.Background);
        }
    }
}
