using System;
using System.Windows.Threading;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>시계와 같은 모니터에 전체 화면 앱이 나타나거나 사라지면 알린다.</summary>
    internal sealed class FullscreenWatcher : IDisposable
    {
        private readonly IntPtr _window;
        private readonly Action<bool> _onChanged;
        private readonly DispatcherTimer _timer;
        // Windows가 계속 호출하므로, 감시하는 동안 해제되지 않게 필드에 둔다.
        private readonly NativeMethods.WinEventProc _callback;
        private readonly IntPtr _hook;
        private bool _isFullscreen;

        public FullscreenWatcher(IntPtr window, Action<bool> onChanged)
        {
            _window = window;
            _onChanged = onChanged;
            // 브라우저 영상처럼 활성 창이 그대로인 채 전체 화면이 되면 신호가 없어 주기적으로도 확인한다.
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) => Check();
            _timer.Start();
            _callback = (_, _, _, _, _, _, _) => Check();
            _hook = NativeMethods.WatchForeground(_callback);
        }

        public void Dispose()
        {
            _timer.Stop();
            NativeMethods.StopWatching(_hook);
        }

        private void Check()
        {
            // 모니터를 바꾸는 도중에는 읽을 수 없을 수 있다. 그때는 현재 상태를 유지한다.
            if (NativeMethods.GetMonitorOf(_window) is not (PixelRect monitor, PixelRect work)) return;
            var isFullscreen = FullscreenRule.ShouldHide(NativeMethods.GetVisibleWindows(except: _window), monitor, work);
            if (isFullscreen == _isFullscreen) return;
            _isFullscreen = isFullscreen;
            _onChanged(isFullscreen);
        }
    }
}
