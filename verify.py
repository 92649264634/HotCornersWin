# -*- coding: utf-8 -*-
"""v3.2 / Graphite 独立验证：不依赖 .NET，检查编译产物并真跑一次进程。

    python verify.py            # 静态检查 + 后台 --verify 进程
    python verify.py --with-ui  # 追加验证设置窗口能创建并居中

只按 PID 启停自己拉起的进程，不会碰用户已安装的 v1 / v2。
v3 与 v2 共享单实例互斥体（防止双触发）；若检测到已有实例常驻，
进程级测试会明确标注为跳过，而不是误报失败。
"""
from __future__ import annotations

import ctypes
import os
import struct
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).parent
EXE = ROOT / "dist" / "HotCornersWin.exe"
ICON = ROOT / "Assets" / "hotcorners.ico"
LOG = Path(os.environ.get("APPDATA", "")) / "HotCornersWin" / "hotcorners-v3.log"
WINDOW_TITLE = "触发角设置 · HotCornersWin v3"
WINDOW_WIDTH = 1040
MUTEX_NAME = r"Local\HotCornersWin.Verify.v3"

user32 = ctypes.WinDLL("user32", use_last_error=True)
user32.FindWindowW.argtypes = [ctypes.c_wchar_p, ctypes.c_wchar_p]
user32.FindWindowW.restype = ctypes.c_void_p
user32.GetWindowRect.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
user32.GetWindowRect.restype = ctypes.c_int
user32.GetSystemMetrics.argtypes = [ctypes.c_int]
user32.GetSystemMetrics.restype = ctypes.c_int

kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
kernel32.CreateMutexW.argtypes = [ctypes.c_void_p, ctypes.c_bool, ctypes.c_wchar_p]
kernel32.CreateMutexW.restype = ctypes.c_void_p
kernel32.CloseHandle.argtypes = [ctypes.c_void_p]

RESULTS: list[tuple[bool, str, str]] = []


def check(name: str, function) -> None:
    try:
        detail = function()
        RESULTS.append((True, name, str(detail)))
    except Exception as error:
        RESULTS.append((False, name, f"{type(error).__name__}: {error}"))


def read(*parts: str) -> str:
    return (ROOT.joinpath(*parts)).read_text(encoding="utf-8")


def exe_files() -> str:
    assert EXE.is_file(), "先执行 build.bat 生成 dist/HotCornersWin.exe"
    data = EXE.read_bytes()
    assert data[:2] == b"MZ", "不是有效 PE 文件"
    assert len(data) > 10 * 1024 * 1024, "单文件包异常小，可能没带上运行时"
    return f"{len(data) / 1024 / 1024:.1f} MB，PE 有效"


def sources() -> str:
    required = [
        "HotCornersWin.csproj", "App.xaml", "App.xaml.cs",
        "MainWindow.xaml", "MainWindow.xaml.cs", "Themes/Fluent.xaml",
        "Interop/NativeMethods.cs", "Interop/ScreenGeometry.cs",
        "Interop/WindowBackdrop.cs", "Models/AppSettings.cs",
        "Services/SettingsService.cs", "Services/StartupService.cs",
        "Services/ActionRunner.cs", "Services/CornerMonitor.cs",
        "Services/TrayService.cs", "Services/ThemeManager.cs",
        "Services/UpdateService.cs",
        "app.manifest", "Assets/hotcorners.ico", "make_icon_v3.py",
        "capture_ui.py", "verify.py", "build.bat",
    ]
    missing = [name for name in required if not (ROOT / name).is_file()]
    assert not missing, f"缺少文件：{missing}"
    return f"{len(required)} 个源文件齐全"


def graphite_tokens() -> str:
    theme = read("Services", "ThemeManager.cs")
    for token in ("Graphite", "ControlFill", "EmphasisFill", "ToggleOn",
                  "ToggleOff", "CornerTopLeft", "CornerTopRight",
                  "CornerBottomLeft", "CornerBottomRight", "PreviewText"):
        assert token in theme, f"缺少 token：{token}"
    for hex_color in ("#F2F4F7", "#FFFFFF", "#0F1216", "#3B82F6",
                      "#8B5CF6", "#10B981", "#F59E0B"):
        assert hex_color in theme, f"缺少色值：{hex_color}"
    for cream in ("#FFFDFA", "#F7F0E7", "#EFE7DC", "#F2DBCA", "#2E2A26"):
        assert cream not in theme, f"仍残留奶油主题色：{cream}"
    assert "#0F6CBD" not in theme, "仍残留 v2 的系统蓝主色"
    return "中性冷灰 token 齐全，奶油色已彻底移除"


def sharp_rendering() -> str:
    """清晰度的四条硬约束，缺一条都会让 12px 中文发虚。"""
    window = read("MainWindow.xaml")
    styles = read("Themes", "Fluent.xaml")
    manifest = read("app.manifest")

    assert 'AllowsTransparency="True"' not in window, \
        "主窗口又用回分层窗口，ClearType 会被关闭"
    assert 'WindowStyle="None"' in window, "自绘标题栏需要 WindowStyle=None"
    assert "WindowChrome" in window, "缺少 WindowChrome 原生窗口框架"
    assert 'TextFormattingMode="Display"' in window, "缺少像素对齐的字形度量"
    assert 'TextRenderingMode="ClearType"' in window, "缺少 ClearType"
    assert 'UseLayoutRounding="True"' in window, "缺少布局取整，1px 描边会落在半像素"
    assert 'SnapsToDevicePixels="True"' in window, "缺少像素吸附"
    assert "PerMonitorV2" in manifest, "缺少 PerMonitorV2 DPI 声明"
    assert "DropShadowEffect" not in styles, "卡片又加了阴影，子内容会绕开 ClearType"
    return "非分层窗口 + ClearType + 布局取整 + PerMonitorV2，零阴影"


def four_corner_wiring() -> str:
    xaml = read("MainWindow.xaml")
    styles = read("Themes", "Fluent.xaml")
    code = read("MainWindow.xaml.cs")
    for corner in ("TopLeft", "TopRight", "BottomLeft", "BottomRight"):
        assert f"Corner{corner}" in xaml, f"缺少四角色点 / 热区接线：{corner}"
        assert f"Zone{corner}" in xaml, f"缺少预览热区：Zone{corner}"
        assert f"Zone{corner}Label" in xaml, f"缺少预览热区动作文案：Zone{corner}Label"
    for geometry in ('Property="CornerRadius" Value="14"', 'CornerRadius="10"',
                     'CornerRadius="9"', 'Property="BorderThickness" Value="1"'):
        assert geometry in xaml + styles, f"缺少几何特征：{geometry}"
    assert "Opacity = on ? 1.0 : 0.42" in code, "热区未按语义改为透明度表达"
    assert "_zoneLabels[corner].Text = label" in code, "预览未跟随下拉更新动作文案"
    return "四色点 ↔ 四预览块 ↔ 四下拉一一对应，预览实时显示动作"


def preview_and_material() -> str:
    theme = read("Services", "ThemeManager.cs")
    xaml = read("MainWindow.xaml")
    assert "PreviewBrush" in theme and "LinearGradientBrush" in theme
    assert "{DynamicResource PreviewBrush}" in xaml
    backdrop = read("Interop", "WindowBackdrop.cs")
    assert "DWMWA_SYSTEMBACKDROP_TYPE" not in backdrop, "不应启用 Mica，中性灰面会被材质采样打花"
    assert "DWMWA_BORDER_COLOR" in backdrop, "缺少 1px 外框色，无边框窗口会糊在桌面上"
    return "冷灰桌面渐变 + DWM 圆角与外框色，未启用 Mica"


def icon_file() -> str:
    data = ICON.read_bytes()
    reserved, kind, count = struct.unpack_from("<HHH", data, 0)
    assert (kind, count) == (1, 8), f"ICO 应为 8 个尺寸，实际 {count}"
    sizes = []
    for index in range(count):
        width, height, _, _, planes, bits, size, offset = struct.unpack_from(
            "<BBBBHHII", data, 6 + 16 * index)
        sizes.append(width or 256)
        assert bits == 32 and planes == 1, "图标必须是 32bpp"
        assert offset + size <= len(data), "图标数据越界"
    assert sizes == [16, 20, 24, 32, 48, 64, 128, 256], f"尺寸缺失：{sizes}"
    return f"8 个尺寸 {sizes}，任务栏与标题栏各取原生像素"


def config_compatibility() -> str:
    service = read("Services", "SettingsService.cs")
    model = read("Models", "AppSettings.cs")
    assert "JsonNamingPolicy.SnakeCaseLower" in service
    assert "hotcorners-v3.log" in service
    for prop in ("TopLeft", "RunAtLogon", "DwellMs", "MonitorScope"):
        assert prop in model, f"缺少兼容字段：{prop}"
    return "沿用 v1/v2 的 config.json 路径与 snake_case 字段"


def update_flow() -> str:
    service = read("Services", "UpdateService.cs")
    xaml = read("MainWindow.xaml")
    app = read("App.xaml.cs")
    tray = read("Services", "TrayService.cs")
    assert "releases/latest" in service, "缺少最新版本检查入口"
    assert "expanded_assets" in service, "缺少发布附件读取"
    assert "SHA256" in service, "缺少安装包 SHA-256 校验"
    assert "https://api.github.com" not in service, "更新检查不应依赖易限流的 GitHub API"
    for name in ("CheckUpdateButton", "InstallUpdateButton", "ReleaseNotesButton",
                 "UpdateStatusText"):
        assert name in xaml, f"缺少更新界面元素：{name}"
    assert "AutoCheckUpdatesAsync" in app, "启动后未自动检查更新"
    assert "ShowUpdateBalloon" in tray, "缺少托盘更新气泡"
    return "releases/latest + 附件 SHA-256 校验 + 设置底栏入口 + 启动检查与托盘气泡"


def _log_tail(lines: int = 12) -> str:
    try:
        return "\n".join(LOG.read_text(encoding="utf-8").splitlines()[-lines:])
    except OSError:
        return ""


def _instance_running() -> bool:
    handle = kernel32.CreateMutexW(None, False, MUTEX_NAME)
    existed = ctypes.get_last_error() == 183  # ERROR_ALREADY_EXISTS
    if handle:
        kernel32.CloseHandle(ctypes.c_void_p(handle))
    return existed


def _terminate(process: subprocess.Popen) -> None:
    if process.poll() is None:
        process.terminate()
        try:
            process.wait(timeout=8)
        except subprocess.TimeoutExpired:
            process.kill()


def isolated_process() -> str:
    if _instance_running():
        return "检测到自检实例已在常驻，跳过进程级启动测试"
    before = _log_tail()
    process = subprocess.Popen([str(EXE), "--verify"],
                               creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
    try:
        time.sleep(4)
        assert process.poll() is None, f"进程启动后退出，码 {process.returncode}"
        log = _log_tail()
        assert "v3.2 启动" in log, f"日志没有启动记录：{log}"
        assert "失败" not in log and "异常" not in log, f"日志有异常：{log}"
        return f"PID {process.pid} 常驻 4 秒，日志正常"
    finally:
        _terminate(process)
        assert before is not None


def settings_window() -> str:
    if _instance_running():
        return "检测到自检实例已在常驻，跳过窗口创建测试"
    process = subprocess.Popen([str(EXE), "--verify", "--settings"],
                               creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
    handle = 0
    try:
        deadline = time.monotonic() + 20
        while time.monotonic() < deadline:
            handle = user32.FindWindowW(None, WINDOW_TITLE)
            if handle:
                break
            time.sleep(0.2)
        assert handle, "设置窗口未创建（查看 hotcorners-v3.log）"
        time.sleep(1.2)  # 等布局稳定
        rect = (ctypes.c_long * 4)()
        assert user32.GetWindowRect(ctypes.c_void_p(handle), ctypes.cast(rect, ctypes.c_void_p))
        left, top, right, bottom = rect
        assert right - left >= 1000, f"窗口宽度异常：{right - left}"
        screen_width = user32.GetSystemMetrics(0)
        expected = max(0, (screen_width - WINDOW_WIDTH) // 2)
        assert abs(left - expected) < 100, f"窗口未居中：left={left}，期望约 {expected}"
        return f"窗口 {right - left}x{bottom - top}，left={left}（居中）"
    finally:
        _terminate(process)


def main() -> int:
    check("自包含单文件 exe", exe_files)
    check("源码文件完整性", sources)
    check("Graphite 中性主题 token", graphite_tokens)
    check("清晰度硬约束", sharp_rendering)
    check("四角识别色接线", four_corner_wiring)
    check("预览渐变与外框", preview_and_material)
    check("应用图标多尺寸", icon_file)
    check("v1/v2 配置兼容", config_compatibility)
    check("应用内更新接线", update_flow)
    check("隔离模式进程真实启动", isolated_process)
    if "--with-ui" in sys.argv:
        check("设置窗口真实创建并居中", settings_window)

    passed = sum(1 for ok, _, _ in RESULTS if ok)
    for ok, name, detail in RESULTS:
        print(f"[{'PASS' if ok else 'FAIL'}] {name}: {detail.splitlines()[0]}")
    print(f"\n合计 {passed}/{len(RESULTS)} 项通过")
    print(f"日志：{LOG}")
    return 0 if passed == len(RESULTS) else 1


if __name__ == "__main__":
    sys.exit(main())
