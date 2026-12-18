using System;

namespace DevClock.Core
{
    /// <summary>Windows 시작 프로그램 등록 값의 의미를 해석한다.</summary>
    public static class AutoStartStatus
    {
        public static string CommandFor(string exePath) => "\"" + exePath + "\"";

        /// <param name="command">시작 프로그램에 등록된 명령. 없으면 null</param>
        /// <param name="approval">작업 관리자가 저장하는 상태. 첫 바이트가 홀수면 사용 안 함이다.</param>
        public static bool IsEnabled(string? command, byte[]? approval, string exePath)
        {
            var isRegistered = string.Equals(command?.Trim('"'), exePath, StringComparison.OrdinalIgnoreCase);
            var isBlocked = approval is { Length: > 0 } && (approval[0] & 1) == 1;
            return isRegistered && !isBlocked;
        }
    }
}
