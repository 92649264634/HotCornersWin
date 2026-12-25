using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using HotCornersWin.Interop;
using HotCornersWin.Models;
using HotCornersWin.Services;
using ComboBox = System.Windows.Controls.ComboBox;

namespace HotCornersWin;

public partial class MainWindow : Window
{
    public const string WindowTitle = "触发角设置 · HotCornersWin v3";

    private readonly Dictionary<string, ComboBox> _cornerCombos = new();
    private readonly Dictionary<string, Border> _zones = new();
    private readonly Dictionary<string, TextBlock> _zoneLabels = new();
    private AppSettings _settings = new();
    private UpdateInfo? _updateInfo;
    private bool _checkingUpdate;
    private bool _downloadingUpdate;

    public MainWindow()
    {
        InitializeComponent();
        Title = WindowTitle;
        VersionBadge.Text = $"v{UpdateService.CurrentVersionShort}";
        UpdateStatusText.Text = $"v{UpdateService.CurrentVersion}";
        UpdateService.AvailableChanged += OnUpdateAvailableChanged;

        // 小屏 / 高缩放下不超出工作区，超出部分交给内容区的滚动条
        double workArea = SystemParameters.WorkArea.Height - 24;
        if (Height > workArea)
        {
            Height = Math.Max(MinHeight, workArea);
        }

        _cornerCombos["top_left"] = TopLeftCombo;
        _cornerCombos["top_right"] = TopRightCombo;
        _cornerCombos["bottom_left"] = BottomLeftCombo;
        _cornerCombos["bottom_right"] = BottomRightCombo;

        _zones["top_left"] = ZoneTopLeft;
        _zones["top_right"] = ZoneTopRight;
        _zones["bottom_left"] = ZoneBottomLeft;
        _zones["bottom_right"] = ZoneBottomRight;

        _zoneLabels["top_left"] = ZoneTopLeftLabel;
        _zoneLabels["top_right"] = ZoneTopRightLabel;
        _zoneLabels["bottom_left"] = ZoneBottomLeftLabel;
        _zoneLabels["bottom_right"] = ZoneBottomRightLabel;

        var actionLabels = Actions.All.Select(a => a.Label).ToList();
        foreach (var combo in _cornerCombos.Values)
            combo.ItemsSource = actionLabels;
        ScopeCombo.ItemsSource = Actions.MonitorScopes.Select(s => s.Label).ToList();

        Loaded += (_, _) =>
        {
            ApplyBackdrop();
            if (UpdateService.Available is { } available) ShowUpdateAvailable(available);
        };
        Closed += (_, _) => UpdateService.AvailableChanged -= OnUpdateAvailableChanged;
        Closing += OnClosing;
    }

    private void OnUpdateAvailableChanged()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (UpdateService.Available is { } info) ShowUpdateAvailable(info);
        }));
    }

    private void SetUpdateStatus(string text, string token = "TextTertiary")
    {
        UpdateStatusText.Text = text;
        UpdateStatusText.Foreground = (Brush)FindResource(token);
        UpdateStatusText.ToolTip = text;
    }

    private void ShowUpdateAvailable(UpdateInfo info)
    {
        _updateInfo = info;
        bool downloaded = UpdateService.DownloadedPathFor(info) is not null;
        InstallUpdateButton.Content = downloaded ? "安装更新" : "下载并安装";
        InstallUpdateButton.Visibility = Visibility.Visible;
        InstallUpdateButton.IsEnabled = !_downloadingUpdate;
        ReleaseNotesButton.Visibility = Visibility.Visible;
        CheckUpdateButton.Visibility = Visibility.Collapsed;
        if (_downloadingUpdate) return;
        if (downloaded)
            SetUpdateStatus($"v{info.Version} 已下载并通过校验", "Success");
        else
            SetUpdateStatus($"发现新版本 v{info.Version}", "Accent");
    }

    private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_checkingUpdate || _downloadingUpdate) return;
        _checkingUpdate = true;
        CheckUpdateButton.IsEnabled = false;
        CheckUpdateButton.Content = "检查中…";
        SetUpdateStatus("正在检查更新…");
        try
        {
            UpdateInfo? info = await UpdateService.CheckAsync();
            if (info is not null)
            {
                ShowUpdateAvailable(info);
            }
            else
            {
                _updateInfo = null;
                InstallUpdateButton.Visibility = Visibility.Collapsed;
                ReleaseNotesButton.Visibility = Visibility.Collapsed;
                CheckUpdateButton.Visibility = Visibility.Visible;
                SetUpdateStatus($"v{UpdateService.CurrentVersion} · 已是最新版本", "Success");
            }
        }
        catch (Exception error)
        {
            _updateInfo = null;
            InstallUpdateButton.Visibility = Visibility.Collapsed;
            ReleaseNotesButton.Visibility = Visibility.Collapsed;
            CheckUpdateButton.Visibility = Visibility.Visible;
            SetUpdateStatus($"检查更新失败：{error.Message}", "Danger");
            SettingsService.Log($"检查更新失败：{error.Message}");
        }
        finally
        {
            _checkingUpdate = false;
            CheckUpdateButton.IsEnabled = true;
            CheckUpdateButton.Content = "检查更新";
        }
    }

    private async void InstallUpdate_Click(object sender, RoutedEventArgs e)
    {
        UpdateInfo? info = _updateInfo ?? UpdateService.Available;
        if (info is null || _downloadingUpdate) return;

        string? installerPath = UpdateService.DownloadedPathFor(info);
        if (installerPath is null)
        {
            _downloadingUpdate = true;
            CheckUpdateButton.IsEnabled = false;
            InstallUpdateButton.IsEnabled = false;
            InstallUpdateButton.Content = "下载中…";
            SetUpdateStatus($"正在下载 v{info.Version}… 0%");
            try
            {
                var progress = new Progress<DownloadProgress>(p => ShowDownloadProgress(info.Version, p));
                installerPath = await UpdateService.DownloadAsync(info, progress);
                InstallUpdateButton.Content = "安装更新";
                SetUpdateStatus($"v{info.Version} 已下载并通过校验", "Success");
            }
            catch (Exception error)
            {
                InstallUpdateButton.Content = "下载并安装";
                SetUpdateStatus($"下载失败：{error.Message}", "Danger");
                SettingsService.Log($"更新下载失败：{error.Message}");
                return;
            }
            finally
            {
                _downloadingUpdate = false;
                InstallUpdateButton.IsEnabled = true;
                CheckUpdateButton.IsEnabled = true;
            }
        }

        ConfirmAndRunInstaller(info, installerPath);
    }

    private void ShowDownloadProgress(string version, DownloadProgress progress)
    {
        string detail = progress.Total > 0
            ? $"{Math.Clamp(progress.Received * 100 / progress.Total, 0, 100)}%"
            : $"{progress.Received / 1048576.0:0.0} MB";
        SetUpdateStatus($"正在下载 v{version}… {detail}");
    }

    private void ConfirmAndRunInstaller(UpdateInfo info, string installerPath)
    {
        MessageBoxResult confirm = MessageBox.Show(
            this,
            $"HotCornersWin v{info.Version} 已下载并通过 SHA-256 校验。\n\n"
            + "点击「确定」将退出当前程序并启动安装向导，按向导完成安装即可使用新版本。",
            "安装更新",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Information);
        if (confirm != MessageBoxResult.OK) return;
        try
        {
            Process.Start(new ProcessStartInfo(installerPath)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(installerPath) ?? UpdateService.UpdatesDirectory,
            });
            SettingsService.Log($"启动更新安装向导：{installerPath}");
            ((App)Application.Current).ExitApp();
        }
        catch (Exception error)
        {
            SetUpdateStatus($"无法启动安装向导：{error.Message}", "Danger");
            SettingsService.Log($"启动更新安装向导失败：{error.Message}");
        }
    }

    private void ReleaseNotes_Click(object sender, RoutedEventArgs e)
    {
        UpdateInfo? info = _updateInfo ?? UpdateService.Available;
        if (info is null) return;
        try
        {
            Process.Start(new ProcessStartInfo(info.ReleaseUrl) { UseShellExecute = true });
        }
        catch (Exception error)
        {
            SetUpdateStatus($"无法打开发布页：{error.Message}", "Danger");
        }
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Alt+F4 / 外部 WM_CLOSE 也要遵守「最小化到托盘」，
        // 否则窗口销毁而应用因 OnExplicitShutdown 继续常驻，留下一个看不见的进程。
        if (_settings.Startup.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
        }
        else
        {
            ((App)Application.Current).ExitApp();
        }
    }

    public void ApplyBackdrop()
    {
        try
        {
            var helper = new WindowInteropHelper(this);
            if (helper.Handle == IntPtr.Zero) helper.EnsureHandle();
            if (helper.Handle != IntPtr.Zero)
                WindowBackdrop.Apply(helper.Handle, ThemeManager.IsDark);
        }
        catch (Exception error)
        {
            SettingsService.Log($"应用 Fluent 材质失败：{error.Message}");
        }
    }

    public void BindSettings(AppSettings settings)
    {
        _settings = settings.Clone();

        foreach (string corner in Actions.CornerKeys)
            _cornerCombos[corner].SelectedItem = Actions.Label(_settings.Corners[corner]);

        RunAtLogonToggle.IsChecked = _settings.Startup.RunAtLogon;
        MinimizeToTrayToggle.IsChecked = _settings.Startup.MinimizeToTray;
        StartMinimizedToggle.IsChecked = _settings.Startup.StartMinimized;

        var behavior = _settings.Behavior;
        HotzoneBox.Text = behavior.HotzonePx.ToString();
        DwellBox.Text = behavior.DwellMs.ToString();
        CooldownBox.Text = behavior.CooldownMs.ToString();
        PollBox.Text = behavior.PollMs.ToString();
        IgnoreDragToggle.IsChecked = behavior.IgnoreDrag;
        FullscreenToggle.IsChecked = behavior.PauseOnFullscreen;

        string scope = Actions.MonitorScopes
            .FirstOrDefault(s => s.Key == behavior.MonitorScope).Label ?? "仅主显示器";
        ScopeCombo.SelectedItem = scope;

        RefreshPreview();
        StatusText.Text = "所有更改已保存 · 即刻生效";
    }

    private void Corner_Changed(object sender, SelectionChangedEventArgs e) => RefreshPreview();

    private void RefreshPreview()
    {
        var enabled = new List<string>();

        foreach (string corner in Actions.CornerKeys)
        {
            string label = _cornerCombos[corner].SelectedItem as string ?? "不启用";
            bool on = Actions.KeyOf(label) != "none";
            // V3：颜色是固定的「位置标识」，不随启用状态变色；
            // 启用与否只用透明度表达，颜色始终与下拉色点一一对应。
            _zones[corner].Opacity = on ? 1.0 : 0.42;
            _zoneLabels[corner].Text = label;
            if (on)
            {
                string name = Actions.CornerLabels.First(c => c.Key == corner).Label;
                enabled.Add($"{name} → {label}");
            }
        }
        CornerCount.Text = $"{enabled.Count} / {Actions.CornerKeys.Length} 已启用";
        CornerSummary.Text = enabled.Count > 0
            ? string.Join("  ·  ", enabled)
            : "尚未启用任何角落，四个角都不会响应";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var settings = new AppSettings();

        foreach (string corner in Actions.CornerKeys)
            settings.Corners[corner] = Actions.KeyOf(
                _cornerCombos[corner].SelectedItem as string ?? "不启用");

        settings.Startup.RunAtLogon = RunAtLogonToggle.IsChecked ?? false;
        settings.Startup.MinimizeToTray = MinimizeToTrayToggle.IsChecked ?? true;
        settings.Startup.StartMinimized = StartMinimizedToggle.IsChecked ?? true;

        var behavior = settings.Behavior;
        behavior.HotzonePx = ReadInt(HotzoneBox.Text, 2, 80, 12);
        behavior.DwellMs = ReadInt(DwellBox.Text, 0, 5000, 150);
        behavior.CooldownMs = ReadInt(CooldownBox.Text, 0, 10000, 500);
        behavior.PollMs = ReadInt(PollBox.Text, 20, 1000, 75);
        behavior.IgnoreDrag = IgnoreDragToggle.IsChecked ?? true;
        behavior.PauseOnFullscreen = FullscreenToggle.IsChecked ?? true;
        string scopeLabel = ScopeCombo.SelectedItem as string ?? "仅主显示器";
        behavior.MonitorScope = Actions.MonitorScopes
            .FirstOrDefault(s => s.Label == scopeLabel).Key ?? "primary";

        try
        {
            SettingsService.Save(settings);
            _settings = settings;
            ((App)Application.Current).ApplySettings(settings);

            // 回填被钳制过的数值，界面与实际生效值保持一致
            HotzoneBox.Text = behavior.HotzonePx.ToString();
            DwellBox.Text = behavior.DwellMs.ToString();
            CooldownBox.Text = behavior.CooldownMs.ToString();
            PollBox.Text = behavior.PollMs.ToString();

            StatusText.Text = "已保存，托盘程序已即时生效";
            StatusText.Foreground = (Brush)FindResource("Success");
        }
        catch (Exception error)
        {
            StatusText.Text = $"保存失败：{error.Message}";
            StatusText.Foreground = (Brush)FindResource("Danger");
            SettingsService.Log($"保存失败：{error.Message}");
        }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        BindSettings(new AppSettings());
        StatusText.Text = "已恢复默认值，点击「保存设置」后生效";
        StatusText.Foreground = (Brush)FindResource("Accent");
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.Startup.MinimizeToTray) Hide();
        else ((App)Application.Current).ExitApp();
    }

    private static int ReadInt(string text, int min, int max, int fallback) =>
        int.TryParse(text, out int value) ? Math.Clamp(value, min, max) : fallback;
}
