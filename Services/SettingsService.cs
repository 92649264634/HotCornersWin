using System.IO;
using System.Text.Json;
using HotCornersWin.Models;

namespace HotCornersWin.Services;

public static class SettingsService
{
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HotCornersWin");

    /// <summary>配置与日志所在目录，卸载时按需整体删除。</summary>
    public static string DataDirectory => DirectoryPath;

    public static string FilePath => Path.Combine(DirectoryPath, "config.json");
    public static string LogPath => Path.Combine(DirectoryPath, "hotcorners-v3.log");

    // 与 v1 / v2 的 config.json 完全兼容（同一路径、同一 snake_case 字段）
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    public static AppSettings Load()
    {
        AppSettings? settings = null;
        try
        {
            if (File.Exists(FilePath))
                settings = JsonSerializer.Deserialize<AppSettings>(
                    File.ReadAllText(FilePath), JsonOptions);
        }
        catch (Exception error)
        {
            Log($"读取配置失败，使用默认值：{error.Message}");
        }
        return Normalize(settings ?? new AppSettings());
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = FilePath + ".tmp";
        File.WriteAllText(temporary,
            JsonSerializer.Serialize(Normalize(settings), JsonOptions));
        File.Move(temporary, FilePath, true);
    }

    public static long Stamp =>
        File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath).Ticks : 0;

    public static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(LogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // 日志失败不影响主流程
        }
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        foreach (string corner in Actions.CornerKeys)
            if (!Actions.IsValid(settings.Corners[corner]))
                settings.Corners[corner] = "none";

        var behavior = settings.Behavior;
        behavior.HotzonePx = Math.Clamp(behavior.HotzonePx, 2, 80);
        behavior.DwellMs = Math.Clamp(behavior.DwellMs, 0, 5000);
        behavior.CooldownMs = Math.Clamp(behavior.CooldownMs, 0, 10000);
        behavior.PollMs = Math.Clamp(behavior.PollMs, 20, 1000);
        bool validScope = Array.Exists(Actions.MonitorScopes, s => s.Key == behavior.MonitorScope);
        if (!validScope) behavior.MonitorScope = "primary";
        return settings;
    }
}
