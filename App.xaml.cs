using System.Threading;
using System.Windows;
using HotCornersWin.Interop;
using HotCornersWin.Models;
using HotCornersWin.Services;
using Application = System.Windows.Application;

namespace HotCornersWin;

public partial class App : Application
{
    private Mutex? _mutex;
    private TrayService? _tray;
    private CornerMonitor? _monitor;
    private MainWindow? _window;
    private AppSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // --uninstall 由安装器写进「应用和功能」的卸载入口唤起。
        // 必须早于单实例互斥体：托盘里正跑着一个实例时，卸载不能因为互斥体失败而弹不出窗口。
        if (e.Args.Contains("--uninstall"))
        {
            ThemeManager.Apply(!WindowBackdrop.SystemUsesLightTheme());
            var uninstall = new UninstallWindow();
            MainWindow = uninstall;
            uninstall.Show();
            return;
        }

        // --verify 是自检用的隔离模式：独立互斥体、不启动角落检测、不建托盘，
        // 只验证 XAML / 主题 / 窗口能正常渲染，不会打扰正在常驻的 v2。
        bool verifyMode = e.Args.Contains("--verify");
        string mutexName = verifyMode
            ? @"Local\HotCornersWin.Verify.v3"
            : @"Local\HotCornersWin.SingleInstance.v2";

        // 正式模式沿用同一个互斥体：v2 与 v3 不允许同时常驻，
        // 否则同一次鼠标移动会触发两遍动作
        _mutex = new Mutex(true, mutexName, out bool createdNew);
        if (!createdNew)
        {
            // 优先唤起 v3 窗口；若常驻的是 v2，也能把它带到前台
            IntPtr existing = NativeMethods.FindWindow(null, HotCornersWin.MainWindow.WindowTitle);
            if (existing == IntPtr.Zero)
                existing = NativeMethods.FindWindow(null, "触发角设置 · HotCornersWin v2");
            if (existing != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(existing, WinConst.SW_RESTORE);
                NativeMethods.SetForegroundWindow(existing);
            }
            Shutdown();
            return;
        }

        _settings = SettingsService.Load();
        // --dark 仅在自检时强制深色，用来核对深色下的对比度
        bool forceDark = verifyMode && e.Args.Contains("--dark");
        ThemeManager.Apply(forceDark || !WindowBackdrop.SystemUsesLightTheme());
        SettingsService.Log("v3.2 启动（WPF / .NET 8 / Graphite）");

        _window = new MainWindow();
        this.MainWindow = _window;
        _window.BindSettings(_settings);
        if (verifyMode || !_settings.Startup.StartMinimized)
        {
            _window.Show();
            _window.ApplyBackdrop();
        }

        // 自检模式不检测角落：避免与正在运行的 v2 抢鼠标、误触发锁屏 / 回桌面
        if (!verifyMode)
        {
            _monitor = new CornerMonitor(_settings);
            _monitor.Start();
        }

        if (!verifyMode)
        {
            _tray = new TrayService(
                openSettings: ShowSettings,
                exit: ExitApp,
                isPaused: () => _monitor?.Paused ?? false,
                togglePause: () =>
                {
                    if (_monitor is not null) _monitor.Paused = !_monitor.Paused;
                    SettingsService.Log(_monitor?.Paused == true ? "触发角已暂停" : "触发角已恢复");
                },
                isAutostart: StartupService.IsEnabled,
                toggleAutostart: () => StartupService.SetEnabled(!StartupService.IsEnabled()));
            _ = AutoCheckUpdatesAsync();
        }

        if (e.Args.Contains("--settings")) ShowSettings();
    }

    private async Task AutoCheckUpdatesAsync()
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3));
            UpdateInfo? info = await UpdateService.CheckAsync();
            if (info is not null)
            {
                SettingsService.Log($"自动检查更新：发现新版本 v{info.Version}");
                _tray?.ShowUpdateBalloon(info.Version);
            }
            else
            {
                SettingsService.Log("自动检查更新：已是最新版本");
            }
        }
        catch (Exception error)
        {
            SettingsService.Log($"自动检查更新失败：{error.Message}");
        }
    }

    public void ShowSettings()
    {
        if (_window is null) return;
        _window.Dispatcher.Invoke(() =>
        {
            if (!_window.IsVisible) _window.Show();
            if (_window.WindowState == WindowState.Minimized)
                _window.WindowState = WindowState.Normal;
            _window.ApplyBackdrop();
            _window.Activate();
        });
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        _monitor?.Reload(settings);
        StartupService.SetEnabled(settings.Startup.RunAtLogon);
        ThemeManager.Apply(!WindowBackdrop.SystemUsesLightTheme());
        _window?.ApplyBackdrop();
    }

    public void ExitApp()
    {
        _monitor?.Stop();
        _tray?.Dispose();
        SettingsService.Log("v3 退出");
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _monitor?.Stop();
        _tray?.Dispose();
        try { _mutex?.ReleaseMutex(); } catch { /* 已释放 */ }
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
