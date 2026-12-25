using System.Windows.Forms;
using SysIcon = System.Drawing.Icon;

namespace HotCornersWin.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayService(
        Action openSettings,
        Action exit,
        Func<bool> isPaused,
        Action togglePause,
        Func<bool> isAutostart,
        Action toggleAutostart)
    {
        SysIcon? icon = null;
        try
        {
            string path = Environment.ProcessPath ?? "";
            if (path.Length > 0) icon = SysIcon.ExtractAssociatedIcon(path);
        }
        catch
        {
            // 回退到系统默认图标
        }

        _icon = new NotifyIcon
        {
            Icon = icon ?? System.Drawing.SystemIcons.Application,
            Text = "触发角 HotCornersWin v3 · Soft Halo",
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => openSettings();
        _icon.BalloonTipClicked += (_, _) => openSettings();

        var menu = new ContextMenuStrip();

        var openItem = new ToolStripMenuItem("打开设置");
        openItem.Click += (_, _) => openSettings();

        var pauseItem = new ToolStripMenuItem("暂停触发角") { Checked = isPaused() };
        pauseItem.Click += (_, _) =>
        {
            togglePause();
            pauseItem.Checked = isPaused();
        };

        var autoItem = new ToolStripMenuItem("开机自启动") { Checked = isAutostart() };
        autoItem.Click += (_, _) =>
        {
            toggleAutostart();
            autoItem.Checked = isAutostart();
        };

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => exit();

        menu.Items.AddRange(new ToolStripItem[]
        {
            openItem, pauseItem, autoItem, new ToolStripSeparator(), exitItem
        });
        _icon.ContextMenuStrip = menu;
    }

    public void ShowUpdateBalloon(string version)
    {
        _icon.ShowBalloonTip(5000, "发现新版本",
            $"HotCornersWin v{version} 已发布，点击打开设置进行更新。", ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
