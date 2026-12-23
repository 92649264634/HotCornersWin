using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace HotCornersWin.Services;

/// <summary>
/// 卸载：把安装时建立的每一处落点逐一对账清掉。
///
/// 安装目录里的 exe 正在运行，无法直接删自己 —— 交给一个独立 cmd 等待进程退出后
/// <c>rmdir</c>，这样安装目录不会残留空壳。
/// </summary>
public static class UninstallService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "HotCornersWin";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HotCornersWin";

    public static string InstallDirectory
    {
        get
        {
            string dir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            return dir;
        }
    }

    private static string StartMenuPrograms => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Microsoft", "Windows", "Start Menu", "Programs");

    private static string DesktopDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    /// <summary>先停掉其它实例（托盘里常驻的那个），否则文件被占用删不掉。</summary>
    public static void StopRunningInstances(Action<string>? report = null)
    {
        int self = Environment.ProcessId;
        foreach (Process process in Process.GetProcessesByName("HotCornersWin"))
        {
            using (process)
            {
                if (process.Id == self) continue;
                try
                {
                    report?.Invoke("正在退出运行中的触发角…");
                    process.Kill();
                    process.WaitForExit(3000);
                }
                catch
                {
                    // 进程可能刚好自己退出，忽略
                }
            }
        }
    }

    public static int DeleteShortcuts()
    {
        int removed = 0;
        removed += DeleteMatchingLinks(StartMenuPrograms);
        removed += DeleteMatchingLinks(DesktopDirectory);
        return removed;
    }

    private static int DeleteMatchingLinks(string directory)
    {
        if (!Directory.Exists(directory)) return 0;
        int removed = 0;
        foreach (string file in Directory.EnumerateFiles(directory, "*.lnk", SearchOption.TopDirectoryOnly))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (name.Contains("HotCornersWin", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("触发角", StringComparison.Ordinal))
            {
                removed += TryDeleteFile(file) ? 1 : 0;
            }
        }

        string folder = Path.Combine(directory, "触发角");
        if (Directory.Exists(folder))
        {
            try
            {
                Directory.Delete(folder, true);
                removed++;
            }
            catch
            {
                // 忽略
            }
        }
        return removed;
    }

    public static void DeleteRegistryEntries()
    {
        TryDeleteRegistryValue(Registry.CurrentUser, RunKey, RunValueName);
        TryDeleteRegistryKey(Registry.CurrentUser, UninstallKey);
    }

    public static bool HasAnyInstallTrace()
    {
        if (Registry.CurrentUser.OpenSubKey(UninstallKey) is not null) return true;
        using RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKey);
        if (run?.GetValue(RunValueName) is string value && value.Length > 0) return true;
        return File.Exists(Path.Combine(InstallDirectory, "HotCornersWin.exe"));
    }

    public static void DeleteSettings()
    {
        string dir = SettingsService.DataDirectory;
        if (Directory.Exists(dir)) TryDeleteDirectory(dir);
    }

    /// <summary>
    /// 启动一个分离的 cmd：等本进程退出后再删安装目录。
    ///
    /// 两个坑都踩过：
    /// 1) <c>/c ""path""</c> 双引号嵌套会被 cmd 解析成非法命令，必须单层引号；
    /// 2) <c>timeout</c> 在无控制台的进程里会立刻退出（stdin 被重定向），改用 ping 计时。
    /// </summary>
    public static void ScheduleDirectoryRemoval(string directory)
    {
        string script = Path.Combine(Path.GetTempPath(), $"hcw-uninstall-{Guid.NewGuid():N}.cmd");
        string body =
            "@echo off\r\n" +
            "chcp 65001 >nul\r\n" +
            "ping -n 5 127.0.0.1 >nul\r\n" +
            $"rmdir /s /q \"{directory}\" 2>nul\r\n";
        File.WriteAllText(script, body, new UTF8Encoding(false));

        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c \"" + script + "\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath(),
        };
        Process.Start(startInfo);
    }

    private static bool TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, true);
        }
        catch
        {
            // 日志文件可能被占用，尽力而为
        }
    }

    private static void TryDeleteRegistryValue(RegistryKey root, string keyPath, string name)
    {
        try
        {
            using RegistryKey? key = root.OpenSubKey(keyPath, writable: true);
            key?.DeleteValue(name, throwOnMissingValue: false);
        }
        catch
        {
            // 忽略
        }
    }

    private static void TryDeleteRegistryKey(RegistryKey root, string keyPath)
    {
        try
        {
            root.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
        }
        catch
        {
            // 忽略
        }
    }
}
