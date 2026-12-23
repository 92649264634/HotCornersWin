using System.Text;

namespace HotCornersWin.Interop;

public readonly record struct ScreenRect(int L, int T, int R, int B);

public static class ScreenGeometry
{
    public static ScreenRect Primary() => new(
        0, 0,
        NativeMethods.GetSystemMetrics(WinConst.SM_CXSCREEN),
        NativeMethods.GetSystemMetrics(WinConst.SM_CYSCREEN));

    public static ScreenRect Virtual()
    {
        int x = NativeMethods.GetSystemMetrics(WinConst.SM_XVIRTUALSCREEN);
        int y = NativeMethods.GetSystemMetrics(WinConst.SM_YVIRTUALSCREEN);
        return new ScreenRect(
            x, y,
            x + NativeMethods.GetSystemMetrics(WinConst.SM_CXVIRTUALSCREEN),
            y + NativeMethods.GetSystemMetrics(WinConst.SM_CYVIRTUALSCREEN));
    }

    public static List<ScreenRect> Monitors()
    {
        var found = new List<ScreenRect>();
        MonitorEnumProc callback = (IntPtr monitor, IntPtr dc, ref RECT rect, IntPtr data) =>
        {
            found.Add(new ScreenRect(rect.Left, rect.Top, rect.Right, rect.Bottom));
            return true;
        };
        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        if (found.Count == 0) found.Add(Primary());
        return found;
    }

    public static string? CornerAt(int x, int y, ScreenRect rect, int zone)
    {
        bool left = x <= rect.L + zone;
        bool right = x >= rect.R - zone - 1;
        bool top = y <= rect.T + zone;
        bool bottom = y >= rect.B - zone - 1;
        if (left && top) return "top_left";
        if (right && top) return "top_right";
        if (left && bottom) return "bottom_left";
        if (right && bottom) return "bottom_right";
        return null;
    }

    public static bool IsDragging()
    {
        foreach (int key in new[] { WinConst.VK_LBUTTON, WinConst.VK_RBUTTON, WinConst.VK_MBUTTON })
            if ((NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0) return true;
        return false;
    }

    /// <summary>前台窗口铺满某块显示器时视为全屏（排除桌面与任务栏窗口）。</summary>
    public static bool IsFullscreenActive()
    {
        IntPtr window = NativeMethods.GetForegroundWindow();
        if (window == IntPtr.Zero) return false;

        var buffer = new StringBuilder(256);
        NativeMethods.GetClassName(window, buffer, buffer.Capacity);
        string className = buffer.ToString();
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd") return false;

        if (!NativeMethods.GetWindowRect(window, out RECT rect)) return false;
        foreach (var screen in Monitors())
        {
            if (rect.Left <= screen.L + 2 && rect.Top <= screen.T + 2 &&
                rect.Right >= screen.R - 2 && rect.Bottom >= screen.B - 2)
                return true;
        }
        return false;
    }
}
