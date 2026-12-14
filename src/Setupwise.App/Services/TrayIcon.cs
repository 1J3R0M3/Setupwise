using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Setupwise.App.Infrastructure;
using Setupwise.Core.Icons;

namespace Setupwise.App.Services;

/// <summary>
/// The Setupwise icon in the notification area (R-24), straight on top of <c>Shell_NotifyIcon</c>: WinForms'
/// NotifyIcon would add WinForms and System.Drawing to the self-contained build. Notifications are "balloons", which
/// Windows 10/11 shows as normal notifications; they follow the user's notification settings and "Do not disturb".
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private const int CallbackMessage = 0x8000 + 24; // WM_APP + n
    private const int IconId = 1;

    private readonly HwndSource _window;
    private readonly int _taskbarCreated;
    private readonly IntPtr _smallIcon;
    private readonly IntPtr _largeIcon;
    private readonly string _toolTip;
    private bool _added;
    private bool _disposed;

    public TrayIcon(string toolTip)
    {
        _toolTip = toolTip;
        // A hidden top-level window: message-only windows do not get "TaskbarCreated" after Explorer restarts.
        _window = new HwndSource(new HwndSourceParameters("SetupwiseTray") { Width = 0, Height = 0, WindowStyle = 0 });
        _window.AddHook(WndProc);
        _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        _smallIcon = LoadAppIcon(GetSystemMetrics(SmCxSmIcon));
        _largeIcon = LoadAppIcon(GetSystemMetrics(SmCxIcon));
    }

    /// <summary>Left click or Enter on the icon.</summary>
    public event EventHandler? Activated;

    /// <summary>Right click or the context menu key on the icon.</summary>
    public event EventHandler? ContextMenuRequested;

    /// <summary>The user clicked the last notification.</summary>
    public event EventHandler? NotificationClicked;

    /// <summary>The last notification went away without a click (timed out, closed, or moved to the notification center).</summary>
    public event EventHandler? NotificationClosed;

    /// <summary>The hidden window that owns the icon; a menu of the icon must be in the foreground to close on a click elsewhere.</summary>
    public IntPtr Handle => _window.Handle;

    public bool IsVisible
    {
        get => _added;
        set
        {
            if (value == _added || _disposed) return;
            if (value) Add();
            else Remove();
        }
    }

    /// <summary>Shows a notification; makes the icon visible first if needed (Windows needs an icon for it).</summary>
    public void ShowNotification(string title, string text)
    {
        if (_disposed) return;
        IsVisible = true;
        var data = NewData(NifInfo);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(text, 255);
        // Our own icon, big; no sound of its own; held back while the user is in a fullscreen app or presenting.
        data.dwInfoFlags = NiifUser | NiifLargeIcon | NiifRespectQuietTime;
        data.hBalloonIcon = _largeIcon;
        if (!Shell_NotifyIcon(NimModify, ref data)) AppLog.Write("Notification could not be shown");
    }

    private void Add()
    {
        var data = NewData(NifMessage | NifIcon | NifTip | NifShowTip);
        _added = Shell_NotifyIcon(NimAdd, ref data);
        if (!_added)
        {
            AppLog.Write("Notification area icon could not be added");
            return;
        }
        data.uTimeoutOrVersion = NotifyIconVersion4;
        Shell_NotifyIcon(NimSetVersion, ref data);
    }

    private void Remove()
    {
        var data = NewData(0);
        Shell_NotifyIcon(NimDelete, ref data);
        _added = false;
    }

    private NotifyIconData NewData(int flags) => new()
    {
        cbSize = Marshal.SizeOf<NotifyIconData>(),
        hWnd = _window.Handle,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = CallbackMessage,
        hIcon = _smallIcon,
        szTip = Truncate(_toolTip, 127),
        szInfo = string.Empty,
        szInfoTitle = string.Empty,
    };

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == _taskbarCreated && _added)
        {
            // Explorer restarted and forgot all icons.
            _added = false;
            Add();
        }
        else if (msg == CallbackMessage)
        {
            // NOTIFYICON_VERSION_4: the event is in the low word of lParam.
            switch (lParam.ToInt64() & 0xFFFF)
            {
                case NinSelect:
                case NinKeySelect:
                    Activated?.Invoke(this, EventArgs.Empty);
                    break;
                case WmContextMenu:
                    ContextMenuRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case NinBalloonUserClick:
                    NotificationClicked?.Invoke(this, EventArgs.Empty);
                    break;
                case NinBalloonTimeout:
                case NinBalloonHide:
                    NotificationClosed?.Invoke(this, EventArgs.Empty);
                    break;
            }
            handled = true;
        }
        return IntPtr.Zero;
    }

    /// <summary>The app icon in the size Windows wants, from the same .ico file as the exe icon.</summary>
    private static IntPtr LoadAppIcon(int size)
    {
        try
        {
            var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Setupwise;component/Assets/setupwise.ico", UriKind.Absolute));
            if (resource is null) return IntPtr.Zero;
            using var stream = resource.Stream;
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();
            if (IcoFile.Pick(bytes, size) is not { } image) return IntPtr.Zero;
            return CreateIconFromResourceEx(ref bytes[image.Offset], image.Length, true, 0x00030000, size, size, 0);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            AppLog.Write($"App icon for the notification area could not be loaded: {ex.Message}");
            return IntPtr.Zero;
        }
    }

    /// <summary>Puts a window (e.g. the menu of the icon) into the foreground.</summary>
    public static void BringToForeground(IntPtr window) => SetForegroundWindow(window);

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";

    public void Dispose()
    {
        if (_disposed) return;
        IsVisible = false;
        _disposed = true;
        _window.RemoveHook(WndProc);
        _window.Dispose();
        if (_smallIcon != IntPtr.Zero) DestroyIcon(_smallIcon);
        if (_largeIcon != IntPtr.Zero) DestroyIcon(_largeIcon);
    }

    // ---------- Win32 ----------

    private const int NimAdd = 0, NimModify = 1, NimDelete = 2, NimSetVersion = 4;
    private const int NifMessage = 0x01, NifIcon = 0x02, NifTip = 0x04, NifInfo = 0x10, NifShowTip = 0x80;
    private const int NiifUser = 0x04, NiifLargeIcon = 0x20, NiifRespectQuietTime = 0x80;
    private const int NotifyIconVersion4 = 4;
    private const int WmContextMenu = 0x007B;
    private const int NinSelect = 0x0400, NinKeySelect = 0x0401, NinBalloonHide = 0x0403, NinBalloonTimeout = 0x0404, NinBalloonUserClick = 0x0405;
    private const int SmCxIcon = 11, SmCxSmIcon = 49;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState;
        public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIcon(int message, ref NotifyIconData data);

    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RegisterWindowMessage(string name);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern IntPtr CreateIconFromResourceEx(ref byte data, int size, [MarshalAs(UnmanagedType.Bool)] bool icon, int version, int width, int height, int flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);
}
