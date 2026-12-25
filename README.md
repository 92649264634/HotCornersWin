<div align="center">
  <img src="Assets/hotcorners.png" width="112" alt="HotCornersWin" />
  <h1>HotCornersWin</h1>
  <p><strong>把屏幕四角变成快捷开关：鼠标滑进角落，就能锁定屏幕、显示桌面或切换任务视图。</strong></p>
  <p>
    <img src="https://img.shields.io/badge/platform-Windows%2011-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Platform" />
    <img src="https://img.shields.io/badge/.NET-8-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt=".NET 8" />
    <img src="https://img.shields.io/badge/WPF-C%23-512BD4?style=flat-square" alt="WPF" />
    <img src="https://img.shields.io/badge/version-3.2%20Graphite-2ec4b6?style=flat-square" alt="Version" />
  </p>
</div>

---

HotCornersWin 是一个常驻系统托盘的 Windows 触发角工具：鼠标停在屏幕四角热区即执行指定动作——锁定屏幕、显示桌面、任务视图、最小化所有窗口、通知中心或屏幕保护。四角独立配置，支持多显示器范围、全屏应用自动暂停、延迟触发与冷却等防误触参数；配置与 v1 / v2 完全兼容，目标机器不需要 .NET 或 Python。

当前 **v3.2「Graphite」** 在 v3.1 的视觉层（中性冷灰三层界面 + 1px 发丝描边 + 全站零阴影，彩色只承担「哪个角」的信息）基础上新增应用内更新：启动自动检查 GitHub 最新正式版，下载安装包并校验后启动安装向导。

![主界面 · Graphite 浅色](docs/ui-main.png)

## ✨ 功能特性

### 四角触发

- **热区检测**：`DispatcherTimer` 轮询 `GetCursorPos`（默认 75 ms，可设 20–1000 ms），判断鼠标是否落入四角热区
- **热区尺寸**：默认 12 px，可设 2–80 px
- **生效延迟**：进入热区后停留 `DwellMs` 才执行，默认 150 ms；填 0 立即触发，容易误触
- **触发冷却**：动作执行后 `CooldownMs` 内不再响应，默认 500 ms（可设 0–10000 ms）
- **单次触发**：一次进入只触发一次，离开热区后重新进入才允许再次触发
- **热区范围**：仅主显示器 / 每块屏幕 / 整块虚拟屏幕，默认仅主显示器
- **防误触**：默认开启「忽略拖拽」（拖拽期间重置悬停）与「全屏应用暂停」（前台窗口铺满显示器时暂停，排除桌面与任务栏窗口）

### 角落动作

- **内置动作**：不启用、锁定屏幕（`LockWorkStation`）、显示桌面（`SendInput` 模拟 Win+D）、任务视图（Win+Tab）、启动屏幕保护（`WM_SYSCOMMAND` / `SC_SCREENSAVE`）、最小化所有窗口（Win+M）、通知中心（Win+A）
- **四角独立**：左上 / 右上 / 左下 / 右下分别选择动作，默认左上锁屏、左下显示桌面，其余不启用
- **屏幕预览**：设置窗口左侧预览块实时显示每个角当前动作；颜色是固定的位置标识，未启用的角只把透明度降到 0.42

### 托盘与自启动

- **托盘常驻**：双击托盘图标打开设置；右键菜单含打开设置 / 暂停触发角 / 开机自启动 / 退出
- **开机自启动**：写 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `HotCornersWin` 值，不需要管理员权限
- **启动行为**：默认开机自启、启动静默到托盘、关闭按钮最小化到托盘（Alt+F4 / 外部 `WM_CLOSE` 同样遵守），三项均可在设置中关闭
- **单实例**：与 v2 共用互斥体 `Local\HotCornersWin.SingleInstance.v2`；重复启动会把已有设置窗口带到前台并退出

### 应用内更新

- **自动检查**：启动约 3 秒后后台检查 GitHub 最新正式版，发现新版本写日志并弹托盘气泡（点击气泡打开设置）；`--verify` 自检模式不检查
- **手动检查**：设置窗口底部常驻「检查更新」；发现新版本后显示「下载并安装」与「更新说明」
- **下载校验**：下载 `Setup_HotCornersWin_*.exe` 到 `%APPDATA%\HotCornersWin\updates`，与发布附件的 SHA-256 摘要比对，校验失败自动丢弃
- **安装方式**：校验通过后确认，程序退出并启动 Inno 安装向导（沿用上次安装范围与目录，配置保留）
- **轻量取舍**：只走 github.com 的 `releases/latest` 跳转与 `expanded_assets` 页面，不调用易被限流的 GitHub API；仅最新正式版，不含 beta 通道、代理线路与后台自动下载

### 主题与外观

- **Graphite 三层中性面**：窗口 `#F2F4F7` → 卡片 `#FFFFFF` → 控件 `#F7F8FA`，1px 发丝描边 `#E3E7EC`，全站零阴影
- **四角识别色**：左上蓝 `#3B82F6`、右上紫 `#8B5CF6`、左下绿 `#10B981`、右下琥珀 `#F59E0B`；下拉色点、预览块、角标文字三处同色对应
- **深浅双主题**：启动时按 `AppsUseLightTheme` 生成两套 brush（深色底 `#14171B` / 卡片 `#1D2229`），界面统一 `DynamicResource` 引用
- **清晰度修复**：非分层窗口（`WindowChrome` + DWM 圆角）、`TextFormattingMode=Display` + ClearType、`UseLayoutRounding` / `SnapsToDevicePixels`、零阴影、ICO 八尺寸 4× 超采样；细节见 [设计说明](docs/设计说明.md)

### 配置与兼容

- **配置文件**：`%APPDATA%\HotCornersWin\config.json`，`SnakeCaseLower` 字段，与 v1 / v2 完全兼容（四角设置与生效延迟直接沿用）
- **日志**：`%APPDATA%\HotCornersWin\hotcorners-v3.log`
- **保存即生效**：保存时钳制越界数值并回填界面，写盘后立即应用到托盘与检测线程；「恢复默认」仅回填界面，需再点「保存设置」

## 🖱️ 操作方式

| 操作 | 说明 |
|---|---|
| 鼠标进入屏幕角落 | 停留生效延迟后执行该角动作；受单次触发与冷却约束 |
| 托盘图标双击 | 打开设置窗口 |
| 托盘右键菜单 | 打开设置 / 暂停触发角 / 开机自启动 / 退出 |
| 设置窗口左侧 | 角落动作四个下拉 + 屏幕预览 + 已启用计数与摘要 |
| 设置窗口右侧 | 启动与行为开关、防误触参数（热区 / 延迟 / 冷却 / 轮询 / 范围 / 忽略拖拽 / 全屏暂停） |
| 设置窗口底部「检查更新」 | 手动检查 GitHub 最新正式版；发现新版本后下载安装包、校验 SHA-256 并启动安装向导 |
| 「保存设置」/「恢复默认」 | 保存写入配置并即时生效；恢复默认只回填默认值 |

## 🧱 架构

```mermaid
flowchart TB
  subgraph UI["WPF 界面（XAML + code-behind）"]
    MW["MainWindow 设置窗口"]
    UW["UninstallWindow 卸载确认"]
    TH["Themes/Fluent.xaml 语义画刷"]
  end

  subgraph APP["应用与宿主"]
    A["App 启动 / 单实例 / 参数分发"]
    CM["CornerMonitor 轮询与防误触状态机"]
    AR["ActionRunner 动作执行"]
    TM["ThemeManager 深浅主题 token"]
    SS["SettingsService 配置与日志"]
    ST["StartupService 开机自启动"]
    TR["TrayService 托盘菜单"]
    US["UninstallService 卸载清理"]
    UP["UpdateService 检查 / 下载 / 校验"]
  end

  subgraph IO["Windows 互操作"]
    NM["NativeMethods P/Invoke"]
    SG["ScreenGeometry 显示器几何与全屏判定"]
    WB["WindowBackdrop DWM 圆角与外框"]
  end

  MW --> A
  MW --> SS
  MW --> TM
  CM --> AR --> NM
  CM --> SG
  A --> SS
  A --> TM
  A --> CM
  A --> TR
  A --> ST
  A --> WB
  A --> UP
  MW --> UP
  TM --> TH
  UW --> US
```

- **数据亲和**：配置与日志全部落在 `%APPDATA%\HotCornersWin`，不写系统目录、不需要管理员权限
- **参数分发**：`--verify` 隔离自检（独立互斥体、不检测角落、不建托盘）/ `--dark`（自检强制深色）/ `--settings`（直接唤起设置）/ `--uninstall`（先于互斥体处理，保证常驻时也能卸载）
- **应用内更新**：`UpdateService` 读取 `releases/latest` 跳转与 `expanded_assets` 附件页（不依赖 GitHub API），下载到 `%APPDATA%\HotCornersWin\updates` 并校验 SHA-256；确认后退出程序、由 Inno 安装向导完成覆盖安装
- **防误触状态机**：`CornerMonitor` 以 `DispatcherTimer` 驱动，维护当前角落、进入时间、上次触发时间与单次触发标记
- **平台收敛**：Win32 调用集中在 `Interop/`，界面与服务不直接调 P/Invoke
- **主题集中**：Graphite 色值全部在 `ThemeManager.cs` 的语义 token 中，`verify.py` 可直接断言关键色与禁用色

## 🚀 快速开始

### 环境要求

- 构建：[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（仅制作机器需要）
- 安装包：[Inno Setup 7.1+](https://jrsoftware.org/isinfo.php)（仅打包安装包需要，使用其官方简体中文语言文件）
- 运行：Windows 11（DWM 圆角；Windows 10 上窗口为直角，其余不受影响）；目标机器不需要 .NET 或 Python
- 自检与截图：[Python 3](https://www.python.org/downloads/)（`verify.py` / `capture_ui.py` 仅用标准库）

### 构建

```bat
build.bat                                        :: 自包含单文件，输出 dist\HotCornersWin.exe（约 68 MB）
```

`build.bat` 会优先使用上级目录下的 `dotnet-sdk\local\dotnet.exe`，不存在时回退 PATH 中的 `dotnet`。产物双击即可绿色运行。

> ⚠️ 运行 v3.2 前请先退出 v1 / v2 的托盘程序：v2 与 v3 共用同一单实例互斥体，同时常驻会让同一次鼠标移动触发两遍动作。

### 安装包（Inno Setup）

```bat
installer\build-setup.bat                        :: 先构建主程序，再编译安装包（需要 Inno Setup 7.1+）
```

产物 `dist\Setup_HotCornersWin_v3.2.exe`：启动时可选安装范围——「仅为我安装」（默认，免管理员权限，装到 `%LOCALAPPDATA%\Programs\HotCornersWin`）或「为所有用户安装」（需要管理员权限，默认装到 `Program Files\HotCornersWin`）；安装目录可在向导中修改；开始菜单快捷方式必选，桌面快捷方式与开机自启动可选；卸载信息由安装器登记到对应范围的「应用和功能」。

### 验证

```bat
python verify.py                                 :: 静态检查 + 隔离模式进程真实启动
python verify.py --with-ui                       :: 追加验证设置窗口创建并居中（1040×900）
```

`verify.py` 覆盖自包含单文件 PE、源码完整性、Graphite token（并断言奶油色已移除）、清晰度四条硬约束、四角识别色接线、预览渐变与 DWM 外框、ICO 八尺寸、v1/v2 配置兼容、应用内更新接线、隔离模式启动与设置窗口居中。进程级验证走 `--verify` 隔离模式：独立互斥体、不检测角落、不建托盘，旧版常驻时也能安全运行；所有子进程按 PID 精确启停。

### 截图

```bat
python capture_ui.py                             :: 原生像素截图（PerMonitorV2，不缩放）
python capture_ui.py --dark                      :: 强制深色主题
python capture_ui.py --crop 24,58,660,340 --out docs/ui-detail.png
```

截图通过 `PrintWindow(PW_RENDERFULLCONTENT)` 取窗口位图，失败时回退到临时置顶后的屏幕 `BitBlt`。

### 启动参数

| 参数 | 作用 |
|---|---|
| （无） | 正常常驻：启动托盘与角落检测；`StartMinimized` 为真时隐藏设置窗口 |
| `--settings` | 启动后直接打开设置窗口 |
| `--verify` | 自检隔离模式：独立互斥体、不检测角落、不建托盘，仅渲染窗口 |
| `--verify --dark` | 自检同时强制深色主题，核对深色对比度 |
| `--uninstall` | 打开卸载确认窗口（早于单实例互斥体处理） |

## 📁 项目结构

```
.
├─ App.xaml / App.xaml.cs              启动、单实例互斥体、--verify / --dark / --settings / --uninstall 分发、启动后自动检查更新
├─ MainWindow.xaml / MainWindow.xaml.cs 设置窗口：角落动作、屏幕预览、启动与行为、防误触参数、底栏更新入口
├─ UninstallWindow.xaml / .cs          卸载确认窗口
├─ app.manifest                        PerMonitorV2 DPI 感知
├─ HotCornersWin.csproj                net8.0-windows / WPF / WinForms NotifyIcon
├─ Assets/
│  ├─ hotcorners.ico                   八尺寸应用图标（16–256，4× 超采样）
│  └─ hotcorners.png                   256px 图标导出（README 用）
├─ Themes/Fluent.xaml                  语义画刷与控件模板（DynamicResource）
├─ Models/AppSettings.cs               AppSettings / CornerSettings / StartupSettings / BehaviorSettings / Actions
├─ Services/
│  ├─ CornerMonitor.cs                 四角轮询与防误触状态机（延迟 / 触发 / 冷却 / 全屏暂停 / 拖拽忽略 / 显示器范围）
│  ├─ ActionRunner.cs                  动作执行（锁屏 / Win+D / 任务视图 / 屏保 / 最小化全部 / 通知中心）
│  ├─ SettingsService.cs               config.json 读写与日志
│  ├─ StartupService.cs                开机自启动（HKCU Run）
│  ├─ TrayService.cs                   托盘图标、菜单与更新气泡
│  ├─ ThemeManager.cs                  Graphite 深浅双主题 token
│  ├─ UpdateService.cs                 应用内更新：GitHub 最新正式版检查、下载与 SHA-256 校验
│  └─ UninstallService.cs              卸载清理（快捷方式 / 自启项 / 注册表 / 配置）
├─ Interop/
│  ├─ NativeMethods.cs                 P/Invoke 声明与 Win32 常量
│  ├─ ScreenGeometry.cs                显示器几何与全屏判定
│  └─ WindowBackdrop.cs                DWM 圆角、外框色与深色标题栏
├─ build.bat                           自包含单文件构建
├─ verify.py                           自检（源码 / token / 渲染 / 进程 / 配置）
├─ capture_ui.py                       原生像素截图（PrintWindow → BitBlt 回退）
├─ make_icon_v3.py                     生成八尺寸 ICO 与 256px PNG
├─ installer/
│  ├─ HotCornersWin.iss                 Inno Setup 安装脚本（安装范围 / 目录可选 / 快捷方式 / 自启动 / 卸载登记）
│  ├─ build-setup.bat                   调用 build.bat 后编译安装包
│  └─ Assets/installer.ico              安装包图标
├─ .github/
│  ├─ workflows/release.yml            Windows 构建 / 自检 / Inno 打包，推送 v* tag 创建 Release
│  ├─ release-notes/v3.1.0.md          v3.1.0 发布说明
│  └─ release-notes/v3.2.0.md          v3.2.0 发布说明（应用内更新）
└─ docs/
   ├─ 设计说明.md                      Graphite 规范、清晰度修复、行为逻辑、版本关系
   ├─ 开发与验证.md                    构建 / 验证 / 截图、升级回退、已知限制
   └─ ui-*.png                        浅色 / 深色 / 细节截图
```

## 📦 发布与分发

- 版本号以 `HotCornersWin.csproj` 为准（当前 `3.2.0`）；安装包由 `installer\HotCornersWin.iss`（Inno Setup 7.1+）构建，`installer\build-setup.bat` 产出 `dist\Setup_HotCornersWin_v3.2.exe`
- 安装包启动时可选择「仅为我安装」（默认，免管理员权限，`%LOCALAPPDATA%\Programs\HotCornersWin`）或「为所有用户安装」（需要管理员权限，默认 `Program Files\HotCornersWin`）；安装目录可在向导中修改；卸载项由 Inno 安装器登记到对应范围的「应用和功能」，卸载移除程序文件、快捷方式与开机启动项，`%APPDATA%\HotCornersWin` 的配置默认保留
- 主程序与安装包由 GitHub Actions 工作流 `.github/workflows/release.yml` 在 Windows 上构建（推送 `v*` tag 自动创建 Release，或手动触发只构建）；本地手工构建需要 Windows + .NET 8 SDK 与 Inno Setup 7.1+
- 已发布 [v3.2.0](https://github.com/92649264634/HotCornersWin/releases/tag/v3.2.0)：`Setup_HotCornersWin_v3.2.exe`（约 64 MB）、`HotCornersWin_3.2.0_portable.exe`（约 68 MB）与 `SHA256SUMS.txt`
- 上一版本 [v3.1.0](https://github.com/92649264634/HotCornersWin/releases/tag/v3.1.0)：`Setup_HotCornersWin_v3.1.exe`（约 64 MB）、`HotCornersWin_3.1.0_portable.exe`（约 68 MB）与 `SHA256SUMS.txt`
- 应用内更新读取 Release 的 `Setup_HotCornersWin_*.exe` 附件及其 SHA-256 摘要（`expanded_assets` 页面显示的 sha256 摘要）；后续发版保持该命名并附摘要即可被旧版检测到
- 绿色版直接运行 `dist\HotCornersWin.exe`；退出托盘后删除目录即可移除，配置保留在 `%APPDATA%\HotCornersWin`

> 产物未做代码签名，首次运行会触发 SmartScreen「未知发布者」提示；代码签名待后续接入。

## 📌 版本

| 版本 | 技术栈 | 说明 |
|---|---|---|
| v1 | Python / tkinter | 系统蓝 Win11 风格 |
| v2 | WPF + Fluent 2 | 系统蓝 `#0F6CBD` + Mica |
| v3.1 | WPF + Graphite | 中性冷灰 + 白卡发丝描边 + 四角识别色 |
| **v3.2（当前）** | **WPF + Graphite** | **同 v3.1 视觉；新增应用内更新** |

v3.1 是 v3「Soft Halo」奶油主题的视觉修正版：Graphite 替换全部奶油色，并修复 v3 的清晰度问题。v3.2 视觉与既有行为不变，新增应用内更新（启动自动检查、底栏手动检查、下载校验后启动安装向导）。

## 🗺 状态

v3.2「Graphite」：在 v3.1（界面、配置兼容、构建脚本、自检与安装包已发布 [v3.1.0](https://github.com/92649264634/HotCornersWin/releases/tag/v3.1.0)）基础上新增应用内更新，已由 GitHub Actions 在 Windows 上完成构建、自检与发布（`verify.py --with-ui` 通过，Inno Setup 7.1.1 编译通过，已发布 [v3.2.0](https://github.com/92649264634/HotCornersWin/releases/tag/v3.2.0)）。细节见 [设计说明](docs/设计说明.md) 与 [开发与验证](docs/开发与验证.md)。待完成项：

- 应用内更新端到端实机回归（v3.2.0 已发布，需从 v3.1.0 实机验证：自动检查、托盘气泡、下载校验、安装向导、覆盖升级）
- 代码签名（消除 SmartScreen 未知发布者提示）
- 运行中途跟随系统深浅色切换（监听 `SystemEvents.UserPreferenceChanged`）
- 安装包安装 / 卸载的人工交互回归（当前 CI 只覆盖编译与程序自检）
- 选定开源许可证（当前仓库无 LICENSE 文件）
