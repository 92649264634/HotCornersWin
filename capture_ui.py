# -*- coding: utf-8 -*-
"""抓取设置窗口的原生像素，用于人工核对清晰度。

    python capture_ui.py                  # 启动 -> 截图 -> 关闭
    python capture_ui.py --keep           # 截图后保留进程
    python capture_ui.py --crop 0,0,660,430 --out detail.png

先 PrintWindow(PW_RENDERFULLCONTENT) 直接取窗口位图；失败则临时置顶后
从屏幕 DC BitBlt。全程按 PerMonitorV2 取像素，不做任何缩放。
"""
from __future__ import annotations

import ctypes
import struct
import subprocess
import sys
import time
import zlib
from pathlib import Path

ROOT = Path(__file__).parent
EXE = ROOT / "dist" / "HotCornersWin.exe"
TITLE = "触发角设置 · HotCornersWin v3"

user32 = ctypes.WinDLL("user32", use_last_error=True)
gdi32 = ctypes.WinDLL("gdi32", use_last_error=True)

user32.FindWindowW.argtypes = [ctypes.c_wchar_p, ctypes.c_wchar_p]
user32.FindWindowW.restype = ctypes.c_void_p
user32.GetWindowRect.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
user32.GetDC.restype = ctypes.c_void_p
user32.GetWindowDC.argtypes = [ctypes.c_void_p]
user32.GetWindowDC.restype = ctypes.c_void_p
user32.ReleaseDC.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
user32.PrintWindow.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_uint]
user32.PrintWindow.restype = ctypes.c_int
user32.SetWindowPos.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_int,
                                ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_uint]

gdi32.CreateCompatibleDC.argtypes = [ctypes.c_void_p]
gdi32.CreateCompatibleDC.restype = ctypes.c_void_p
gdi32.CreateCompatibleBitmap.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_int]
gdi32.CreateCompatibleBitmap.restype = ctypes.c_void_p
gdi32.SelectObject.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
gdi32.SelectObject.restype = ctypes.c_void_p
gdi32.BitBlt.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_int,
                         ctypes.c_int, ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_uint]
gdi32.DeleteObject.argtypes = [ctypes.c_void_p]
gdi32.DeleteDC.argtypes = [ctypes.c_void_p]


class BITMAPINFOHEADER(ctypes.Structure):
    _fields_ = [("biSize", ctypes.c_uint32), ("biWidth", ctypes.c_int32),
                ("biHeight", ctypes.c_int32), ("biPlanes", ctypes.c_uint16),
                ("biBitCount", ctypes.c_uint16), ("biCompression", ctypes.c_uint32),
                ("biSizeImage", ctypes.c_uint32), ("biXPelsPerMeter", ctypes.c_int32),
                ("biYPelsPerMeter", ctypes.c_int32), ("biClrUsed", ctypes.c_uint32),
                ("biClrImportant", ctypes.c_uint32)]


def make_png(width: int, height: int, rgba: bytes) -> bytes:
    raw = bytearray()
    stride = width * 4
    for y in range(height):
        raw.append(0)
        raw += rgba[y * stride:(y + 1) * stride]

    def chunk(tag: bytes, data: bytes) -> bytes:
        return (struct.pack(">I", len(data)) + tag + data
                + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))

    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(raw), 6))
            + chunk(b"IEND", b""))


def grab(handle, width: int, height: int) -> bytes:
    """返回 RGBA 字节（自上而下）。"""
    screen_dc = user32.GetDC(None)
    memory_dc = gdi32.CreateCompatibleDC(screen_dc)
    bitmap = gdi32.CreateCompatibleBitmap(screen_dc, width, height)
    old = gdi32.SelectObject(memory_dc, bitmap)

    printed = user32.PrintWindow(ctypes.c_void_p(handle), memory_dc, 2)
    if not printed:
        user32.SetWindowPos(ctypes.c_void_p(handle), ctypes.c_void_p(-1), 0, 0, 0, 0, 0x0003)
        time.sleep(0.35)
        gdi32.BitBlt(memory_dc, 0, 0, width, height, screen_dc, 0, 0, 0x00CC0020)

    info = BITMAPINFOHEADER()
    info.biSize = ctypes.sizeof(BITMAPINFOHEADER)
    info.biWidth = width
    info.biHeight = -height          # 负数 = 自上而下
    info.biPlanes = 1
    info.biBitCount = 32
    info.biCompression = 0           # BI_RGB
    buffer = ctypes.create_string_buffer(width * height * 4)
    gdi32.GetDIBits.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_uint,
                                ctypes.c_uint, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_uint]
    gdi32.GetDIBits(memory_dc, bitmap, 0, height, buffer, ctypes.byref(info), 0)

    data = bytearray(buffer.raw)
    data[3::4] = b"\xff" * (width * height)   # 位图没有 alpha，统一置为不透明
    data[0::4], data[2::4] = data[2::4], data[0::4]  # BGRA -> RGBA

    gdi32.SelectObject(memory_dc, old)
    gdi32.DeleteObject(bitmap)
    gdi32.DeleteDC(memory_dc)
    user32.ReleaseDC(None, screen_dc)
    return bytes(data)


def crop(rgba: bytes, width: int, height: int, box) -> tuple[int, int, bytes]:
    left, top, right, bottom = box
    right = min(right, width)
    bottom = min(bottom, height)
    out = bytearray()
    for y in range(top, bottom):
        out += rgba[(y * width + left) * 4:(y * width + right) * 4]
    return right - left, bottom - top, bytes(out)


def main() -> int:
    if not EXE.is_file():
        print("先构建 dist/HotCornersWin.exe")
        return 1

    try:
        ctypes.windll.shcore.SetProcessDpiAwareness(2)
    except Exception:
        pass

    process = subprocess.Popen([str(EXE), "--verify", "--settings"]
                               + (["--dark"] if "--dark" in sys.argv else []))
    handle = 0
    try:
        deadline = time.monotonic() + 25
        while time.monotonic() < deadline:
            handle = user32.FindWindowW(None, TITLE)
            if handle:
                break
            time.sleep(0.2)
        if not handle:
            print("窗口未创建")
            return 1
        time.sleep(1.5)

        rect = (ctypes.c_long * 4)()
        user32.GetWindowRect(ctypes.c_void_p(handle), ctypes.cast(rect, ctypes.c_void_p))
        left, top, right, bottom = rect
        width, height = right - left, bottom - top
        rgba = grab(handle, width, height)

        out = ROOT / "docs" / ("ui-main-dark.png" if "--dark" in sys.argv else "ui-main.png")
        out.parent.mkdir(exist_ok=True)
        out.write_bytes(make_png(width, height, rgba))
        print(f"window {width}x{height} -> {out}")

        args = sys.argv
        if "--crop" in args:
            box = tuple(int(v) for v in args[args.index("--crop") + 1].split(","))
            target = args[args.index("--out") + 1] if "--out" in args else "docs/ui-detail.png"
            cw, ch, pixels = crop(rgba, width, height, box)
            path = ROOT / target
            path.write_bytes(make_png(cw, ch, pixels))
            print(f"crop {cw}x{ch} -> {path}")
        return 0
    finally:
        if "--keep" not in sys.argv and process.poll() is None:
            process.terminate()
            try:
                process.wait(timeout=8)
            except subprocess.TimeoutExpired:
                process.kill()


if __name__ == "__main__":
    sys.exit(main())
