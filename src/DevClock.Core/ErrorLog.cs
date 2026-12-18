using System;
using System.Globalization;
using System.IO;

namespace DevClock.Core
{
    /// <summary>오류를 파일에 남긴다. 로그 때문에 앱이 멈추지 않도록 예외를 밖으로 내지 않는다.</summary>
    public sealed class ErrorLog
    {
        private readonly string _folder;
        private readonly long _maxBytes;
        private readonly int _maxFiles;

        public ErrorLog(string folder, long maxBytes = 1024 * 1024, int maxFiles = 3)
        {
            _folder = folder;
            _maxBytes = maxBytes;
            _maxFiles = maxFiles;
        }

        public void Write(DateTime time, Exception error)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                var current = new FileInfo(PathOf(0));
                if (current.Exists && current.Length >= _maxBytes) Rotate();
                File.AppendAllText(current.FullName,
                    time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + error +
                    Environment.NewLine);
            }
            catch (Exception)
            {
                // 로그를 쓸 수 없으면 알릴 곳도 없으므로 무시한다.
            }
        }

        private void Rotate()
        {
            File.Delete(PathOf(_maxFiles - 1));
            for (var i = _maxFiles - 2; i >= 0; i--)
                if (File.Exists(PathOf(i))) File.Move(PathOf(i), PathOf(i + 1));
        }

        private string PathOf(int index) =>
            Path.Combine(_folder, index == 0 ? "devclock.log" : "devclock." + index + ".log");
    }
}
