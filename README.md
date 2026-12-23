# HotCornersWin

![version](https://img.shields.io/badge/version-v3.1%20Graphite-111418?style=flat-square)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![Platform](https://img.shields.io/badge/platform-Windows%2011-0078D4?style=flat-square&logo=windows)](https://www.microsoft.com/windows)
![License](https://img.shields.io/badge/license-%E5%BE%85%E7%A1%AE%E5%AE%9A-lightgrey?style=flat-square)

> 把屏幕四角变成快捷开关：鼠标进入角落热区即可触发锁屏 / 回桌面。托盘常驻、开机自启、零运行时依赖的单文件 Windows 工具。

当前版本 **v3.1「Graphite」**——中性冷灰界面 + 四角识别色，只重做视觉层，功能与配置格式与 v2 保持一致。基于 **C# / .NET 8 / WPF**，产物为自包含单文件 exe（约 68 MB），目标机器无需安装 .NET 或 Python。

![主界面 · Graphite 浅色](docs/ui-main.png)

## 特性

- **四角触发**：`GetCursorPos` + `EnumDisplayMonitors` 检测，热区尺寸 / 生效延迟 / 触发冷却 / 轮询间隔均可调
- **内置动作**：锁屏（`LockWorkStation()`）、回桌面（`SendInput` 模拟 Win+D）
- **防误触**：拖拽忽略、全屏应用暂停、一次进入只触发一次
- **常驻与自启**：托盘菜单（打开设置 / 暂停触发角 / 开机自启动 / 退出），自启动写 `HKCU\...\Run`，无需管理员权限
- **深浅双主题**：启动时按 `AppsUseLightTheme` 生成两套 brush，界面统一 `DynamicResource`
- **Graphite 视觉**：无彩中性三层界面 + 1px 发丝描边 + 零阴影，四角识别色只承担位置信息
- **配置兼容**：`%APPDATA%\HotCornersWin\config.json`，`SnakeCaseLower` 字段，与 v1/v2 完全兼容

## 截图

| 浅色主题 | 深色主题 |
| --- | --- |
| ![浅色](docs/ui-main.png) | ![深色](docs/ui-main-dark.png) |

![控件细节](docs/ui-detail.png)

## 快速开始

仓库目前不提供 CI 构建产物或 Release 下载，需从源码构建（仅**制作机器**需要 .NET 8 SDK）：

```bat
build.bat
```

产物为 `dist\HotCornersWin.exe`，双击即可绿色运行，不写系统目录、不需要管理员权限。首次运行后在托盘图标打开设置，为每个角指定动作并保存。

> ⚠️ **v2 / v3 共用同一个单实例互斥体**（`Local\HotCornersWin.SingleInstance.v2`），这是刻意设计，避免同一次鼠标移动触发两遍动作。**运行 v3.1 前请先退出 v1 / v2 的托盘程序**，否则新进程只会把已有窗口带到前台并退出。

`build.bat` 优先使用 `..\dotnet-sdk\local\dotnet.exe`；该路径不存在时自动回退到 PATH 中的 `dotnet`。

## 构建与验证

```bat
:: 构建（需要 .NET 8 SDK）
build.bat

:: 自检（不依赖 .NET，但依赖 dist/HotCornersWin.exe）
python verify.py
python verify.py --with-ui

:: 抓原生像素截图（PerMonitorV2，不做任何缩放）
python capture_ui.py
python capture_ui.py --dark
python capture_ui.py --crop 24,58,660,340 --out docs/ui-detail.png
```

`verify.py` 覆盖源码完整性、Graphite token、清晰度四条硬约束、四角接线、ICO 八尺寸结构与进程真实启动等。进程级验证走 `--verify` 隔离模式：独立互斥体、不启动角落检测、不建托盘，因此旧版常驻时也能安全运行。手动试：`dist\HotCornersWin.exe --verify`。

## 文档

| 文档 | 内容 |
| --- | --- |
| [设计说明](docs/设计说明.md) | Graphite 视觉规范、v3 → v3.1 清晰度修复、四角识别色与主题、保留的行为逻辑、版本关系 |
| [开发与验证](docs/开发与验证.md) | 构建细节、验证脚本覆盖范围、截图抓取、升级与回退、已知限制、仓库来源 |

## 注意事项

- 未做代码签名，SmartScreen 会提示「未知发布者」；安装向导不在本仓库内。
- 运行中途切换系统深浅色不会实时跟随，需重启程序。
- DWM 圆角需要 Windows 11；Windows 10 上窗口为直角，内容与配色不受影响。
- 自包含单文件约 68 MB 是零运行时依赖的代价，冷启动比框架依赖版慢约 1 秒。

详见 [开发与验证](docs/开发与验证.md#已知限制)。

## 许可证

尚未选定开源许可证，当前**不包含 LICENSE 文件**。如需使用或分发，请先与仓库所有者确认。
