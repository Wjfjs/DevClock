using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace DevClock.Core.Tests
{
    public class SettingsStorageTests
    {
        private sealed class FakeFile : ISettingsFile
        {
            public string? Content;
            public int Backups;
            public bool Fails;
            public readonly List<string> Writes = new();

            public string? Read() => Fails ? throw new IOException("읽기 실패") : Content;
            public void Backup() { if (Fails) throw new IOException("사본 실패"); Backups++; }
            public void Write(string content)
            {
                if (Fails) throw new IOException("쓰기 실패");
                Writes.Add(content);
            }
        }

        private sealed class FakeClock : IElapsedClock
        {
            public TimeSpan Elapsed { get; set; }
        }

        private readonly FakeFile _file = new();
        private readonly FakeClock _clock = new();
        private readonly AppSettings _settings = new();
        private readonly List<Exception> _errors = new();

        private SettingsSaver Saver() => new(_settings, _file, _clock, _errors.Add);

        [Fact] // S1
        public void 파일이_없으면_오류_없이_기본값을_쓴다()
        {
            Assert.Equal(48, SettingsLoader.Load(_file, _errors.Add).Look.FontSize);
            Assert.Empty(_errors);
            Assert.Equal(0, _file.Backups);
        }

        [Fact]
        public void 정상_파일은_사본_없이_읽는다()
        {
            _file.Content = "{\"look\":{\"fontSize\":60}}";

            Assert.Equal(60, SettingsLoader.Load(_file, _errors.Add).Look.FontSize);
            Assert.Equal(0, _file.Backups);
        }

        [Fact] // S7
        public void 깨진_파일은_사본을_남기고_기본값을_쓴다()
        {
            _file.Content = "{깨짐";

            Assert.Equal(48, SettingsLoader.Load(_file, _errors.Add).Look.FontSize);
            Assert.Equal(1, _file.Backups);
            Assert.Single(_errors);
        }

        [Fact] // S8
        public void 더_새로운_버전의_파일은_사본을_남기고_읽는다()
        {
            _file.Content = "{\"schemaVersion\":2,\"look\":{\"fontSize\":60}}";

            Assert.Equal(60, SettingsLoader.Load(_file, _errors.Add).Look.FontSize);
            Assert.Equal(1, _file.Backups);
        }

        [Fact]
        public void 파일을_읽지_못해도_멈추지_않고_기본값을_쓴다()
        {
            _file.Fails = true;

            Assert.Equal(48, SettingsLoader.Load(_file, _errors.Add).Look.FontSize);
            Assert.NotEmpty(_errors);
        }

        [Fact] // S11
        public void 연속으로_바꾸면_멈춘_뒤_마지막_값으로_한_번_저장한다()
        {
            var saver = Saver();
            for (var size = 51; size <= 60; size++)
            {
                _settings.Look.FontSize = size;
                saver.MarkChanged();
                _clock.Elapsed += TimeSpan.FromMilliseconds(100);
                saver.SaveIfDue();
            }
            Assert.Empty(_file.Writes);

            _clock.Elapsed += SettingsSaver.Delay;
            saver.SaveIfDue();
            saver.SaveIfDue();

            Assert.Contains("\"fontSize\": 60", Assert.Single(_file.Writes));
            Assert.False(saver.IsWaiting);
        }

        [Fact] // S12
        public void 저장을_기다리는_중에_종료하면_바로_저장한다()
        {
            var saver = Saver();
            saver.MarkChanged();
            Assert.True(saver.IsWaiting);

            saver.Flush();

            Assert.Single(_file.Writes);
        }

        [Fact]
        public void 바뀐_것이_없으면_종료할_때_저장하지_않는다()
        {
            Saver().Flush();
            Assert.Empty(_file.Writes);
        }

        [Fact] // S10
        public void 저장에_실패하면_한_번_알리고_종료할_때_다시_시도한다()
        {
            var saver = Saver();
            _file.Fails = true;
            saver.MarkChanged();
            _clock.Elapsed += SettingsSaver.Delay;
            saver.SaveIfDue();
            saver.SaveIfDue();
            Assert.Single(_errors);

            _file.Fails = false;
            saver.Flush();
            Assert.Single(_file.Writes);
        }
    }
}
