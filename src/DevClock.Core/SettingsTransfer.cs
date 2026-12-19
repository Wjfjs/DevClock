using System;
using System.IO;

namespace DevClock.Core
{
    /// <summary>내보낸 설정 파일을 가져온다.</summary>
    public static class SettingsTransfer
    {
        public const int MaxFileSize = 64 * 1024;

        /// <exception cref="FormatException">파일이 너무 크거나 쓸 수 있는 설정 파일이 아닐 때. target은 바뀌지 않는다.</exception>
        public static void ImportFile(string path, AppSettings target)
        {
            if (new FileInfo(path).Length > MaxFileSize) throw new FormatException("파일이 너무 큽니다.");
            Import(File.ReadAllText(path), target);
        }

        /// <exception cref="FormatException">이 앱이 쓸 수 있는 설정 파일이 아닐 때. target은 바뀌지 않는다.</exception>
        public static void Import(string json, AppSettings target)
        {
            // 다른 JSON 파일을 고르면 모든 값이 기본값으로 바뀌어 버리므로, 설정 파일인지 먼저 확인한다.
            if (SettingsJson.TypeOf(SettingsJson.Parse(json).Element("schemaVersion")) != "number")
                throw new FormatException("DevClock 설정 파일이 아닙니다.");

            var imported = SettingsJson.Read(json, out var isNewer);
            if (isNewer) throw new FormatException("더 새로운 버전의 DevClock에서 만든 설정 파일입니다.");
            target.ReplaceWith(imported);
        }
    }
}
