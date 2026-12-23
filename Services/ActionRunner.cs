using System.Runtime.InteropServices;
using HotCornersWin.Interop;
using HotCornersWin.Models;

namespace HotCornersWin.Services;

public static class ActionRunner
{
    public static void Run(string key)
    {
        if (string.IsNullOrEmpty(key) || key == "none") return;
        try
        {
            switch (key)
            {
                case "lock":
                    NativeMethods.LockWorkStation();
                    break;
                case "show_desktop":
                    SendCombo(WinConst.VK_LWIN, 0x44);   // Win + D
                    break;
                case "task_view":
                    SendCombo(WinConst.VK_LWIN, WinConst.VK_TAB);
                    break;
                case "minimize_all":
                    SendCombo(WinConst.VK_LWIN, 0x4D);   // Win + M
                    break;
                case "action_center":
                    SendCombo(WinConst.VK_LWIN, 0x41);   // Win + A
                    break;
                case "screensaver":
                    NativeMethods.SendMessageTimeout(
                        new IntPtr(WinConst.HWND_BROADCAST), WinConst.WM_SYSCOMMAND,
                        (IntPtr)WinConst.SC_SCREENSAVE, IntPtr.Zero,
                        WinConst.SMTO_ABORTIFHUNG, 1000, out _);
                    break;
                default:
                    SettingsService.Log($"未知动作：{key}");
                    return;
            }
            SettingsService.Log($"执行动作：{Actions.Label(key)}");
        }
        catch (Exception error)
        {
            SettingsService.Log($"动作 {key} 异常：{error.Message}");
        }
    }

    private static void SendCombo(params int[] keys)
    {
        var inputs = new List<INPUT>();
        foreach (int key in keys)
            inputs.Add(MakeInput((ushort)key, 0));
        foreach (int key in keys.Reverse())
            inputs.Add(MakeInput((ushort)key, WinConst.KEYEVENTF_KEYUP));

        uint sent = NativeMethods.SendInput(
            (uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        if (sent != inputs.Count)
            SettingsService.Log($"SendInput 只发送 {sent}/{inputs.Count}，可能被 UIPI 拦截");
    }

    private static INPUT MakeInput(ushort virtualKey, uint flags) => new()
    {
        Type = WinConst.INPUT_KEYBOARD,
        U = new InputUnion
        {
            Ki = new KEYBDINPUT { WVk = virtualKey, DwFlags = flags }
        }
    };
}
