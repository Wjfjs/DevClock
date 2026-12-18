using System;
using System.IO;
using System.Threading;
using DevClock.Core;

namespace DevClock.App
{
    internal static class Program
    {
        // Local\ 은 현재 로그인한 사용자 안에서만 구분한다.
        private const string InstanceName = @"Local\DevClock.Instance";
        private const string ShowSettingsName = @"Local\DevClock.ShowSettings";

        [STAThread]
        private static void Main()
        {
            var logFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevClock", "logs");
            var log = new ErrorLog(logFolder);
            Action<Exception> onError = error => log.Write(DateTime.Now, error);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception error) onError(error);
            };

            using var showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsName);
            using var instance = new Mutex(false, InstanceName, out var isFirst);
            if (!isFirst)
            {
                showSettings.Set(); // 이미 실행 중인 앱이 설정 창을 연다.
                return;
            }

            new ClockApp(showSettings, logFolder, onError).Run();
        }
    }
}
