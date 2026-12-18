using System.Reflection;
using DevClock.Core;
using Microsoft.Win32;

namespace DevClock.App
{
    /// <summary>현재 사용자의 시작 프로그램에 DevClock을 등록하거나 지운다.</summary>
    internal static class AutoStart
    {
        private const string ValueName = "DevClock";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        // 작업 관리자의 시작프로그램 탭에서 켜고 끈 상태가 저장되는 곳
        private const string ApprovalKey =
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        private static string ExePath => Assembly.GetExecutingAssembly().Location;

        public static bool IsEnabled()
        {
            using var run = Registry.CurrentUser.OpenSubKey(RunKey);
            using var approval = Registry.CurrentUser.OpenSubKey(ApprovalKey);
            return AutoStartStatus.IsEnabled(
                run?.GetValue(ValueName) as string, approval?.GetValue(ValueName) as byte[], ExePath);
        }

        public static void SetEnabled(bool enabled)
        {
            using var run = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) run.SetValue(ValueName, AutoStartStatus.CommandFor(ExePath));
            else run.DeleteValue(ValueName, throwOnMissingValue: false);

            // 작업 관리자에서 껐던 기록이 남아 있으면 등록해도 실행되지 않는다.
            using var approval = Registry.CurrentUser.OpenSubKey(ApprovalKey, writable: true);
            approval?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
