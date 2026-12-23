namespace HotCornersWin.Models;

/// <summary>
/// 与 v1 的 config.json 完全兼容：用 SnakeCaseLower 命名策略读写同一份文件。
/// </summary>
public sealed class AppSettings
{
    public CornerSettings Corners { get; set; } = new();
    public StartupSettings Startup { get; set; } = new();
    public BehaviorSettings Behavior { get; set; } = new();

    public AppSettings Clone() => new()
    {
        Corners = new CornerSettings
        {
            TopLeft = Corners.TopLeft,
            TopRight = Corners.TopRight,
            BottomLeft = Corners.BottomLeft,
            BottomRight = Corners.BottomRight,
        },
        Startup = new StartupSettings
        {
            RunAtLogon = Startup.RunAtLogon,
            MinimizeToTray = Startup.MinimizeToTray,
            StartMinimized = Startup.StartMinimized,
        },
        Behavior = new BehaviorSettings
        {
            HotzonePx = Behavior.HotzonePx,
            DwellMs = Behavior.DwellMs,
            CooldownMs = Behavior.CooldownMs,
            PollMs = Behavior.PollMs,
            IgnoreDrag = Behavior.IgnoreDrag,
            PauseOnFullscreen = Behavior.PauseOnFullscreen,
            MonitorScope = Behavior.MonitorScope,
        },
    };
}

public sealed class CornerSettings
{
    public string TopLeft { get; set; } = "lock";
    public string TopRight { get; set; } = "none";
    public string BottomLeft { get; set; } = "show_desktop";
    public string BottomRight { get; set; } = "none";

    public string this[string corner]
    {
        get => corner switch
        {
            "top_left" => TopLeft,
            "top_right" => TopRight,
            "bottom_left" => BottomLeft,
            "bottom_right" => BottomRight,
            _ => "none",
        };
        set
        {
            switch (corner)
            {
                case "top_left": TopLeft = value; break;
                case "top_right": TopRight = value; break;
                case "bottom_left": BottomLeft = value; break;
                case "bottom_right": BottomRight = value; break;
            }
        }
    }
}

public sealed class StartupSettings
{
    public bool RunAtLogon { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = true;
}

public sealed class BehaviorSettings
{
    public int HotzonePx { get; set; } = 12;
    public int DwellMs { get; set; } = 150;
    public int CooldownMs { get; set; } = 500;
    public int PollMs { get; set; } = 75;
    public bool IgnoreDrag { get; set; } = true;
    public bool PauseOnFullscreen { get; set; } = true;
    public string MonitorScope { get; set; } = "primary";
}

public static class Actions
{
    public static readonly (string Key, string Label)[] All =
    {
        ("none", "不启用"),
        ("lock", "锁定屏幕"),
        ("show_desktop", "显示桌面"),
        ("task_view", "任务视图"),
        ("screensaver", "启动屏幕保护"),
        ("minimize_all", "最小化所有窗口"),
        ("action_center", "通知中心"),
    };

    public static readonly string[] CornerKeys =
        { "top_left", "top_right", "bottom_left", "bottom_right" };

    public static readonly (string Key, string Label)[] CornerLabels =
    {
        ("top_left", "左上角"),
        ("top_right", "右上角"),
        ("bottom_left", "左下角"),
        ("bottom_right", "右下角"),
    };

    public static readonly (string Key, string Label)[] MonitorScopes =
    {
        ("primary", "仅主显示器"),
        ("each", "每块屏幕"),
        ("virtual", "整块虚拟屏幕"),
    };

    public static bool IsValid(string? key) =>
        key is not null && Array.Exists(All, a => a.Key == key);

    public static string Label(string? key)
    {
        foreach (var item in All)
            if (item.Key == key) return item.Label;
        return "不启用";
    }

    public static string KeyOf(string label)
    {
        foreach (var item in All)
            if (item.Label == label) return item.Key;
        return "none";
    }
}
