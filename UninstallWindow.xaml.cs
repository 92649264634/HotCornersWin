using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using HotCornersWin.Interop;
using HotCornersWin.Services;

namespace HotCornersWin;

/// <summary>
/// 卸载确认窗口。正常由安装器写入的「应用和功能」条目唤起：
/// <c>HotCornersWin.exe --uninstall</c>
/// </summary>
public partial class UninstallWindow : Window
{
    private bool _running;

    public UninstallWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyBackdrop();
    }

    private void ApplyBackdrop()
    {
        try
        {
            var helper = new WindowInteropHelper(this);
            if (helper.Handle == IntPtr.Zero) helper.EnsureHandle();
            if (helper.Handle != IntPtr.Zero)
                WindowBackdrop.Apply(helper.Handle, ThemeManager.IsDark);
        }
        catch
        {
            // 材质失败不影响卸载
        }
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 && e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_running) return;
        Close();
    }

    private async void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        if (_running) return;
        _running = true;
        UninstallButton.IsEnabled = false;
        CancelButton.IsEnabled = false;
        RemoveSettings.IsEnabled = false;
        Headline.Text = "正在卸载…";

        bool removeSettings = RemoveSettings.IsChecked == true;
        string installDir = UninstallService.InstallDirectory;

        try
        {
            // 清点落点与删除都放到后台，避免界面卡住
            await Task.Run(() => UninstallService.StopRunningInstances(text => Report(text)));

            Report("正在移除快捷方式…");
            await Task.Run(UninstallService.DeleteShortcuts);

            Report("正在清理开机自启与卸载信息…");
            await Task.Run(UninstallService.DeleteRegistryEntries);

            if (removeSettings)
            {
                Report("正在删除配置与日志…");
                await Task.Run(UninstallService.DeleteSettings);
            }

            Report("正在移除程序文件…");
            UninstallService.ScheduleDirectoryRemoval(installDir);

            SettingsService.Log("已执行卸载");
            Body.Text = removeSettings
                ? "程序文件、快捷方式、自启项与配置均已移除。"
                : "程序文件、快捷方式与自启项已移除，角落设置仍保留。";
            StatusText.Text = "卸载完成，窗口即将关闭";
            UninstallButton.Visibility = Visibility.Collapsed;
            CancelButton.Content = "关闭";
            CancelButton.IsEnabled = true;
            CancelButton.Style = (Style)FindResource("AccentButton");

            await Task.Delay(1400);
            Application.Current.Shutdown();
        }
        catch (Exception error)
        {
            _running = false;
            Headline.Text = "卸载未完成";
            Body.Text = error.Message;
            StatusText.Text = string.Empty;
            UninstallButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
            RemoveSettings.IsEnabled = true;
        }
    }

    private void Report(string text) => Dispatcher.Invoke(() => StatusText.Text = text);
}
