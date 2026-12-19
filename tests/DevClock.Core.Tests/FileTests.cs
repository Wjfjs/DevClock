using System;
using System.IO;
using System.Linq;
using Xunit;

namespace DevClock.Core.Tests
{
    /// <summary>실제 파일을 쓰는 통합 테스트</summary>
    public sealed class FileTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "DevClock.Tests." + Guid.NewGuid());
        private string SettingsPath => Path.Combine(_folder, "하위", "settings.json");

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        [Fact]
        public void 파일이_없으면_null을_돌려준다() => Assert.Null(new SettingsFile(SettingsPath).Read());

        [Fact]
        public void 폴더를_만들어_저장하고_덮어쓴다()
        {
            var file = new SettingsFile(SettingsPath);
            file.Write("처음");
            file.Write("나중");

            Assert.Equal("나중", file.Read());
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(SettingsPath)!)); // 임시 파일이 남지 않음
        }

        [Fact]
        public void 사본을_남기면_원본도_그대로_있다()
        {
            var file = new SettingsFile(SettingsPath);
            file.Write("내용");
            file.Backup();
            file.Backup();

            Assert.Equal("내용", file.Read());
            Assert.Equal("내용", File.ReadAllText(Path.Combine(_folder, "하위", "settings.backup.json")));
        }

        [Fact] // S16
        public void 너무_큰_파일은_가져오지_않고_현재_설정을_유지한다()
        {
            Directory.CreateDirectory(_folder);
            var path = Path.Combine(_folder, "가져오기.json");
            var json = SettingsJson.Write(new AppSettings { Look = { FontSize = 90 } });
            var target = new AppSettings();

            File.WriteAllText(path, json.PadRight(SettingsTransfer.MaxFileSize + 1));
            Assert.Throws<FormatException>(() => SettingsTransfer.ImportFile(path, target));
            Assert.Equal(LookSettings.DefaultFontSize, target.Look.FontSize);

            File.WriteAllText(path, json.PadRight(SettingsTransfer.MaxFileSize));
            SettingsTransfer.ImportFile(path, target);
            Assert.Equal(90, target.Look.FontSize);
        }

        [Fact]
        public void 오류의_시각과_내용을_기록한다()
        {
            new ErrorLog(_folder).Write(new DateTime(2026, 12, 18, 15, 5, 9), new IOException("디스크 오류"));

            var text = File.ReadAllText(Path.Combine(_folder, "devclock.log"));
            Assert.Contains("2026-12-18 15:05:09", text);
            Assert.Contains("디스크 오류", text);
        }

        [Fact]
        public void 로그가_커지면_정해진_개수만_남긴다()
        {
            var log = new ErrorLog(_folder, maxBytes: 100, maxFiles: 3);
            for (var i = 1; i <= 10; i++)
                log.Write(new DateTime(2026, 12, 18), new Exception("오류 " + i + new string('x', 100)));

            Assert.Equal(new[] { "devclock.1.log", "devclock.2.log", "devclock.log" },
                Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal));
            Assert.Contains("오류 10", File.ReadAllText(Path.Combine(_folder, "devclock.log")));
            Assert.Contains("오류 8", File.ReadAllText(Path.Combine(_folder, "devclock.2.log")));
        }

        [Fact]
        public void 로그를_쓸_수_없어도_예외를_내지_않는다()
        {
            Directory.CreateDirectory(_folder);
            var blocked = Path.Combine(_folder, "파일");
            File.WriteAllText(blocked, "");

            new ErrorLog(blocked).Write(DateTime.MinValue, new Exception());
        }
    }
}
