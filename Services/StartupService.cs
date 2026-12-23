using Microsoft.Win32;

namespace HotCornersWin.Services;

public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "HotCornersWin";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppName) is string value && value.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
            if (key is null) return;
            if (enabled)
            {
                string executable = Environment.ProcessPath ?? "";
                key.SetValue(AppName, $"\"{executable}\" --tray", RegistryValueKind.String);
                SettingsService.Log($"已开启开机自启动：{executable}");
            }
            else
            {
                key.DeleteValue(AppName, false);
                SettingsService.Log("已关闭开机自启动");
            }
        }
        catch (Exception error)
        {
            SettingsService.Log($"设置开机自启动失败：{error.Message}");
        }
    }
}
