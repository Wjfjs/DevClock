using System;
using System.IO;
using System.Linq;
using System.Threading;
using DevClock.Core;

namespace DevClock.App
{
    internal static class Program
    {
        // Local\ 은 현재 로그인한 사용자 안에서만 구분한다.
        private const string InstanceName = @"Local\DevClock.Instance";
        private const string ShowSettingsName = @"Local\DevClock.ShowSettings";
        private const string ExitName = @"Local\DevClock.Exit";

        /// <summary>설치와 제거 전에 실행 중인 앱을 종료할 때 쓴다.</summary>
        private const string ExitArgument = "--exit";

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Contains(ExitArgument))
            {
                ExitRunningApp();
                return;
            }

            var logFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevClock", "logs");
            var log = new ErrorLog(logFolder);
            Action<Exception> onError = error => log.Write(DateTime.Now, error);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception error) onError(error);
            };

            using var showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsName);
            using var exit = new EventWaitHandle(false, EventResetMode.AutoReset, ExitName);
            using var instance = new Mutex(false, InstanceName, out var isFirst);
            if (!isFirst)
            {
                showSettings.Set(); // 이미 실행 중인 앱이 설정 창을 연다.
                return;
            }

            new ClockApp(showSettings, exit, logFolder, onError).Run();
        }

        private static void ExitRunningApp()
        {
            if (!EventWaitHandle.TryOpenExisting(ExitName, out var exit)) return;
            using (exit) exit.Set();
            // 파일을 바꿀 수 있도록 앱이 설정을 저장하고 끝날 때까지 기다린다.
            for (var i = 0; i < 50 && Mutex.TryOpenExisting(InstanceName, out var instance); i++)
            {
                instance.Dispose();
                Thread.Sleep(100);
            }
        }
    }
}
