# 触发角 HotCornersWin v3.1 · Graphite

> **仓库说明**：本仓库自 2026-12-23 起在 GitHub 独立维护，源码原位于个人工作区的 `.tools\hot-corners\HotCornersWinV3\`（随「工具类」一次性归档，无独立提交历史）。下表与正文中的 `.tools\...`、`..\HotCornersWinSetup\` 等均为原工作区内的相对路径，用于说明 v1/v2/v3 的版本关系，本仓库只包含 v3.1 自身源码、验证脚本与截图。

按画布上的新样式原型落地的可运行版本。**功能、信息架构、行为逻辑与 v2 完全一致，只替换了视觉层**——托盘常驻、四角检测、锁屏 / 回桌面、开机自启动、配置格式一行没改。

技术栈仍是 **C# / .NET 8 / WPF**，产物是自包含单文件 exe（约 68 MB），目标机器不需要装 .NET 或 Python。

| 版本 | 目录 | 视觉 |
| --- | --- | --- |
| v1 | `.tools\hot-corners\HotCornersWin\` | Python / tkinter，系统蓝 Win11 风 |
| v2 | `.tools\hot-corners\HotCornersWinV2\` | WPF + Fluent 2，系统蓝 `#0F6CBD` + Mica |
| **v3.1** | **`.tools\hot-corners\HotCornersWinV3\`** | **Graphite，中性冷灰 + 白卡发丝描边 + 四角识别色** |

三个目录互不覆盖。

![主界面](docs/ui-main.png)

---

## Graphite 视觉规范

**核心主张：界面保持无彩中性，彩色只承担「哪个角」的信息。** 下拉色点、屏幕预览块、角标文字三处同色对应；主操作统一近黑，不与四角色抢视觉。

| 角 | 识别色 | 角标文字色（浅色 / 深色） |
| --- | --- | --- |
| 左上 | 蓝 `#3B82F6` | `#1D4ED8` / `#9CC2FB` |
| 右上 | 紫 `#8B5CF6` | `#6D28D9` / `#C4B0FC` |
| 左下 | 绿 `#10B981` | `#047857` / `#7FE3C0` |
| 右下 | 琥珀 `#F59E0B` | `#B45309` / `#FCD68A` |

**三层中性面 + 1px 发丝描边**：窗口 `#F2F4F7` → 卡片 `#FFFFFF` → 控件 `#F7F8FA`，描边 `#E3E7EC`。**全站零阴影**——原因见下节。

| 项目 | v3（Soft Halo） | v3.1（Graphite） |
| --- | --- | --- |
| 底色 | 奶油 `#FFFDFA` | 中性冷灰 `#F2F4F7` |
| 卡片 | 奶油 `#F7F0E7` + 弥散阴影 | 纯白 `#FFFFFF` + 1px 描边，无阴影 |
| 主按钮 | 暖墨 `#2E2A26` | 近黑 `#111418` |
| 开关 | 48×28 深墨绿 | 44×24 系统蓝 `#2F6FEB` |
| 窗口 | 分层窗口 + 自绘 24px 圆角 | WindowChrome 原生窗口 + DWM 圆角与外框色 |
| 布局 | 单列 820×1000 | 双栏 1040×900（左：角落动作 + 预览；右：启动与行为 + 参数） |
| 预览 | 静态色块 | 四角实时显示该角当前动作 |

**热区状态表达**：颜色是固定的位置标识，不随启用状态变色；未启用的角只把热区块透明度降到 0.42。

**深浅双主题**：`ThemeManager.cs` 在启动时按 `AppsUseLightTheme` 生成两套 brush，界面统一 `DynamicResource` 引用。深色版是石墨 `#14171B` / 卡片 `#1D2229`，四角识别色提亮。自检时可用 `--verify --dark` 强制深色核对对比度。

---

## 清晰度：为什么 v3 看起来发虚，v3.1 怎么修的

v3 同时踩了三个坑，任意一个都会让 12px 中文变糊：

| 坑 | 后果 | v3.1 的做法 |
| --- | --- | --- |
| `AllowsTransparency="True"` 分层窗口 | ClearType 被系统关闭，文字退回灰度抗锯齿；同时关掉硬件加速 | 改 `WindowStyle="None"` + `WindowChrome`，圆角交给 DWM（`DWMWCP_ROUND`） |
| 卡片 `Effect="DropShadowEffect"` | 子内容先渲染进中间位图，阴影容器里的文字拿不到 ClearType | 零阴影，改用 1px 发丝描边分层 |
| 缺 `UseLayoutRounding` / 像素吸附 | 1px 描边与文字落在半像素，边缘发灰 | 窗口级 `UseLayoutRounding` + `SnapsToDevicePixels` |
| 图标只有 32×32 | 任务栏 / 资源管理器把 32px 拉到 256px，明显模糊 | ICO 输出 16/20/24/32/48/64/128/256 八个尺寸，4× 超采样抗锯齿 |

另外显式声明 `TextOptions.TextFormattingMode="Display"`（像素对齐字形度量）与 `TextRenderingMode="ClearType"`，`app.manifest` 保持 PerMonitorV2。

字体仍是 `Segoe UI Variable Text` → `Segoe UI` → `Microsoft YaHei UI` 回退链；字号下限从 11 提到 12，正文 13，区块标题 15，页头 24。

---

## 保留的行为逻辑（未改动）

- 锁屏 `LockWorkStation()`、回桌面 `SendInput` 模拟 Win+D
- 四角检测：`GetCursorPos` + `EnumDisplayMonitors`，热区尺寸 / 生效延迟 / 触发冷却 / 轮询间隔可调
- 防误触：拖拽忽略、全屏应用暂停、一次进入只触发一次
- 自启动：`HKCU\...\Run`，不需要管理员权限
- 托盘菜单：打开设置 / 暂停触发角 / 开机自启动 / 退出
- 配置：`%APPDATA%\HotCornersWin\config.json`，`SnakeCaseLower` 字段，**与 v1/v2 完全兼容**，四角设置和生效延迟直接沿用
- 日志独立为 `%APPDATA%\HotCornersWin\hotcorners-v3.log`

> ⚠️ **v2 与 v3 共用同一个单实例互斥体**（`Local\HotCornersWin.SingleInstance.v2`），这是刻意设计：同时常驻会让同一次鼠标移动触发两遍动作。**运行 v3 前请先退出 v2 / v1 的托盘程序**，否则 v3 会直接把已有窗口带到前台并退出。

下拉框保留 `PART_Popup` 标准结构保证键盘与无障碍可用，外观换成自绘圆角面板。

---

## 构建、验证与截图

```bat
:: 制作机器：需要 .NET 8 SDK；build.bat 优先用 ..\dotnet-sdk\local\dotnet.exe，不存在时回退到 PATH 中的 dotnet
build.bat

:: 验证（不依赖 .NET）
python verify.py
python verify.py --with-ui

:: 抓原生像素截图（PerMonitorV2，不做任何缩放）
python capture_ui.py
python capture_ui.py --dark
python capture_ui.py --crop 24,58,660,340 --out docs/ui-detail.png
```

产物 `dist\HotCornersWin.exe`，双击即可绿色运行，不写系统目录、不需要管理员权限。

`verify.py` 覆盖：PE 校验、源码完整性、Graphite token（并断言奶油色已不存在）、**清晰度四条硬约束**（非分层 / ClearType / 布局取整 / 零阴影）、四角接线与预览文案联动、预览渐变与 DWM 外框、ICO 八尺寸结构、配置兼容、进程真实启动 4 秒、设置窗口 1040×900 居中。

进程级验证走 `--verify` 隔离模式：换用独立互斥体、不启动角落检测、不建托盘，只验证 XAML / 主题 / 窗口渲染，因此**即使 v2 正在常驻也能真跑，不会抢鼠标、不会误触锁屏、也不会多出一个托盘图标**。手动试这个模式：`dist\HotCornersWin.exe --verify`。所有进程按 PID 精确启停，不会误杀同名 v1/v2。

## 升级与回退

- 从 v2 / v3 升级：退出旧托盘 → 直接运行新 exe。配置、四角设置、生效延迟自动沿用。
- 若在设置里勾选并保存「开机自启动」，注册表 `Run` 值会被指向当前 exe；想回退旧版时在旧版里重新保存一次即可。
- 不想要 v3.1：退出托盘，删掉整个 `HotCornersWinV3\` 目录；配置和日志保留在 `%APPDATA%\HotCornersWin`，不影响 v1/v2。
- 用安装包装的版本（`Setup_HotCornersWin_v3.1.exe`）：走「设置 → 应用 → 已安装的应用」卸载，对应命令是 `HotCornersWin.exe --uninstall`，也可以直接手动执行。

## 已知限制

- 未做代码签名（SmartScreen 会提示「未知发布者」）。独立安装向导在 `..\HotCornersWinSetup\`，产物 `Setup_HotCornersWin_v3.1.exe`。
- 运行中途改系统深浅色不会实时跟随，需重启程序（可加 `SystemEvents.UserPreferenceChanged` 监听）。
- 自包含单文件约 68 MB 是零运行时依赖的代价；冷启动要解压运行时，比依赖框架版慢约 1 秒。
- DWM 圆角需要 Windows 11；Windows 10 上窗口是直角（内容与配色不受影响）。
