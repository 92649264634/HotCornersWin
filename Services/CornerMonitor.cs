using System.Windows.Threading;
using HotCornersWin.Interop;
using HotCornersWin.Models;

namespace HotCornersWin.Services;

/// <summary>
/// DispatcherTimer 驱动的位置轮询。单次进入只触发一次，离开重进才会再次触发。
/// 配置按文件时间戳热加载，改完设置立即生效、不用重启。
/// </summary>
public sealed class CornerMonitor
{
    private readonly DispatcherTimer _timer;
    private AppSettings _settings;
    private long _stamp;

    private string? _activeCorner;
    private DateTime _enteredAt;
    private DateTime _lastFiredAt;
    private bool _fired;

    public bool Paused { get; set; }
    public AppSettings Settings => _settings;

    public CornerMonitor(AppSettings settings)
    {
        _settings = settings;
        _stamp = SettingsService.Stamp;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(settings.Behavior.PollMs)
        };
        _timer.Tick += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    public void Reload(AppSettings settings)
    {
        _settings = settings;
        _stamp = SettingsService.Stamp;
        _timer.Interval = TimeSpan.FromMilliseconds(settings.Behavior.PollMs);
        ResetHover();
        var behavior = settings.Behavior;
        SettingsService.Log(
            $"配置已热加载（轮询 {behavior.PollMs}ms，生效延迟 {behavior.DwellMs}ms，" +
            $"冷却 {behavior.CooldownMs}ms，热区 {behavior.HotzonePx}px）");
    }

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            if (SettingsService.Stamp != _stamp)
                Reload(SettingsService.Load());

            if (Paused) { ResetHover(); return; }

            var behavior = _settings.Behavior;
            if (behavior.IgnoreDrag && ScreenGeometry.IsDragging()) { ResetHover(); return; }
            if (behavior.PauseOnFullscreen && ScreenGeometry.IsFullscreenActive())
            {
                ResetHover();
                return;
            }

            if (!NativeMethods.GetCursorPos(out POINT point)) return;
            string? corner = Detect(point.X, point.Y, behavior);
            string action = corner is null ? "none" : _settings.Corners[corner];

            if (corner is null || action == "none") { ResetHover(); return; }

            DateTime now = DateTime.UtcNow;
            if (corner != _activeCorner)
            {
                _activeCorner = corner;
                _enteredAt = now;
                _fired = false;
                return;
            }
            if (_fired) return;
            if ((now - _enteredAt).TotalMilliseconds < behavior.DwellMs) return;
            if ((now - _lastFiredAt).TotalMilliseconds < behavior.CooldownMs) return;

            _fired = true;
            _lastFiredAt = now;
            ActionRunner.Run(action);
        }
        catch (Exception error)
        {
            SettingsService.Log($"检测循环异常：{error.Message}");
        }
    }

    private static string? Detect(int x, int y, BehaviorSettings behavior)
    {
        int zone = behavior.HotzonePx;
        switch (behavior.MonitorScope)
        {
            case "virtual":
                return ScreenGeometry.CornerAt(x, y, ScreenGeometry.Virtual(), zone);
            case "each":
                foreach (var screen in ScreenGeometry.Monitors())
                {
                    string? corner = ScreenGeometry.CornerAt(x, y, screen, zone);
                    if (corner is not null) return corner;
                }
                return null;
            default:
                return ScreenGeometry.CornerAt(x, y, ScreenGeometry.Primary(), zone);
        }
    }

    private void ResetHover()
    {
        _activeCorner = null;
        _fired = false;
    }
}
