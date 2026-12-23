using Microsoft.Win32;
using HotCornersWin.Services;

namespace HotCornersWin.Interop;

/// <summary>
/// V3.1 不再使用分层透明窗口，材质交给 DWM：
/// 系统圆角 + 1px 外框色 + 深色标题栏属性。
/// 不启用 Mica / Acrylic —— 中性灰面需要稳定不透明，材质采样会让底色发花。
/// Windows 10 上 DwmSetWindowAttribute 返回不支持时静默回退。
/// </summary>
public static class WindowBackdrop
{
    public static void Apply(IntPtr window, bool dark)
    {
        Set(window, WinConst.DWMWA_WINDOW_CORNER_PREFERENCE, WinConst.DWMWCP_ROUND);
        Set(window, WinConst.DWMWA_USE_IMMERSIVE_DARK_MODE, dark ? 1 : 0);
        Set(window, WinConst.DWMWA_BORDER_COLOR, ThemeManager.WindowBorderColor);
    }

    private static void Set(IntPtr window, int attribute, int value)
    {
        try
        {
            NativeMethods.DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));
        }
        catch
        {
            // 旧版 Windows 不支持该属性，忽略
        }
    }

    public static bool SystemUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme", 1);
            return value is not int number || number != 0;
        }
        catch
        {
            return true;
        }
    }
}
