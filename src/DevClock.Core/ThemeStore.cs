using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DevClock.Core
{
    /// <summary>기본 포함 테마와 폴더에 있는 사용자 테마의 목록</summary>
    public sealed class ThemeStore
    {
        public const int MaxFileSize = 64 * 1024;
        private const int MaxFiles = 100;

        private readonly Action<Exception> _onError;
        private readonly HashSet<string> _reported = new();

        public ThemeStore(string folder, Action<Exception> onError)
        {
            Folder = folder;
            _onError = onError;
            Reload();
        }

        /// <summary>다시 읽은 결과가 전과 다를 때 알린다.</summary>
        public event Action? Changed;

        public string Folder { get; }

        public IReadOnlyList<Theme> Themes { get; private set; } = Theme.BuiltIn;

        /// <summary>잘못되어 쓰지 않은 파일의 이름</summary>
        public IReadOnlyList<string> FailedFiles { get; private set; } = Array.Empty<string>();

        public void Reload()
        {
            var themes = Theme.BuiltIn.ToList();
            var failed = new List<string>();
            foreach (var path in FindFiles())
            {
                try
                {
                    themes.Add(Read(path));
                }
                catch (Exception error) when (IsExpected(error))
                {
                    failed.Add(Path.GetFileName(path));
                    Report(Path.GetFileName(path), error);
                }
            }

            FailedFiles = failed;
            if (themes.SequenceEqual(Themes)) return;
            Themes = themes;
            Changed?.Invoke();
        }

        public Theme Find(string id) => Themes.FirstOrDefault(t => t.Id == id) ?? Theme.Default;

        private IReadOnlyList<string> FindFiles()
        {
            try
            {
                return Directory.Exists(Folder)
                    ? Directory.GetFiles(Folder, "*.json")
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Take(MaxFiles).ToList()
                    : Array.Empty<string>();
            }
            catch (Exception error) when (IsExpected(error))
            {
                Report(Folder, error);
                return Array.Empty<string>();
            }
        }

        private static Theme Read(string path)
        {
            var id = Path.GetFileNameWithoutExtension(path);
            if (Theme.BuiltIn.Any(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase)))
                throw new FormatException("기본 포함 테마와 파일 이름이 같습니다.");
            if (new FileInfo(path).Length > MaxFileSize) throw new FormatException("테마 파일이 너무 큽니다.");
            return ThemeJson.Read(File.ReadAllText(path), id);
        }

        private static bool IsExpected(Exception error) =>
            error is FormatException or IOException or UnauthorizedAccessException;

        // 자주 다시 읽으므로 같은 문제는 한 번만 기록한다.
        private void Report(string name, Exception error)
        {
            if (_reported.Add(name + "|" + error.Message))
                _onError(new FormatException("테마를 읽지 못했습니다: " + name, error));
        }
    }
}
