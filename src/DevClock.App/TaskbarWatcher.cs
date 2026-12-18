using System;
using System.Windows.Threading;

namespace DevClock.App
{
    /// <summary>
    /// 작업 표시줄이 시계를 가리면 시계를 다시 앞으로 올린다.
    /// 작업 표시줄도 항상 위에 있는 창이라, 사용하면 시계보다 앞으로 나온다.
    /// </summary>
    internal sealed class TaskbarWatcher : IDisposable
    {
        private readonly IntPtr _window;
        private readonly DispatcherTimer _recheck;
        // Windows가 계속 호출하므로, 감시하는 동안 해제되지 않게 필드에 둔다.
        private readonly NativeMethods.WinEventProc _callback;
        private readonly IntPtr _hook;

        public TaskbarWatcher(IntPtr window)
        {
            _window = window;
            // 활성 창이 바뀐 직후에는 창 순서가 아직 정해지지 않았을 수 있어 잠시 뒤 한 번 더 확인한다.
            _recheck = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _recheck.Tick += (_, _) =>
            {
                _recheck.Stop();
                Check();
            };
            _callback = (_, _, _, _, _, _, _) =>
            {
                Check();
                _recheck.Stop();
                _recheck.Start();
            };
            _hook = NativeMethods.WatchForeground(_callback);
            Check();
        }

        public void Check() => NativeMethods.RaiseAboveTaskbar(_window);

        public void Dispose()
        {
            _recheck.Stop();
            NativeMethods.StopWatching(_hook);
        }
    }
}
