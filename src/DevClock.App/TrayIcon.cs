using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using DevClock.Core;

namespace DevClock.App
{
    /// <summary>시계가 안 보이거나 클릭할 수 없을 때도 설정과 종료를 쓸 수 있게 한다.</summary>
    internal sealed class TrayIcon : IDisposable
    {
        private readonly NotifyIcon _icon;

        public TrayIcon(AppSettings settings, Action openSettings, Action toggleLock, Action toggleClickThrough, Action exit)
        {
            var lockItem = new MenuItem(Strings.MenuLock, (_, _) => toggleLock());
            var clickThroughItem = new MenuItem(Strings.ClickThrough, (_, _) => toggleClickThrough());
            var menu = new ContextMenu(new[]
            {
                new MenuItem(Strings.MenuSettings, (_, _) => openSettings()) { DefaultItem = true },
                lockItem,
                clickThroughItem,
                new MenuItem("-"),
                new MenuItem(Strings.MenuExit, (_, _) => exit())
            });
            menu.Popup += (_, _) =>
            {
                lockItem.Checked = settings.Position.Locked;
                clickThroughItem.Checked = settings.Behavior.ClickThrough;
            };

            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DevClock.ico");
            _icon = new NotifyIcon
            {
                Icon = new Icon(stream!, SystemInformation.SmallIconSize),
                Text = Strings.AppName,
                ContextMenu = menu,
                Visible = true
            };
            _icon.DoubleClick += (_, _) => openSettings();
        }

        public void ShowWarning(string message) =>
            _icon.ShowBalloonTip(5000, Strings.AppName, message, ToolTipIcon.Warning);

        public void Dispose()
        {
            var image = _icon.Icon;
            _icon.Visible = false; // 종료 후 빈 아이콘이 남지 않게 한다.
            _icon.Dispose();
            image?.Dispose();
        }
    }
}
