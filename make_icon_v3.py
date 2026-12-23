# -*- coding: utf-8 -*-
"""生成 V3.1「Graphite」应用图标：深石墨圆角底 + 四角识别色块。

输出多尺寸 ICO（16/20/24/32/48/64/128/256），小尺寸手工超采样抗锯齿，
大尺寸用 PNG 压缩 —— 任务栏 / 资源管理器 / 标题栏都能取到原生像素，
不再把 32px 硬拉大到 256 造成模糊；同时导出 256×256 PNG 供 README 图标。

纯标准库实现（struct + zlib），不依赖 PIL。
    python make_icon_v3.py
"""
from __future__ import annotations

import struct
import zlib
from pathlib import Path

SIZES = (16, 20, 24, 32, 48, 64, 128, 256)
BG = (0x16, 0x19, 0x1B)          # 石墨 #16191B
TILE = ((0x3B, 0x82, 0xF6),       # 左上 蓝
        (0x8B, 0x5C, 0xF6),       # 右上 紫
        (0x10, 0xB9, 0x81),       # 左下 绿
        (0xF5, 0x9E, 0x0B))       # 右下 琥珀
SS = 4                             # 超采样倍数


def _inside_rounded(x: float, y: float, size: float, radius: float) -> bool:
    cx = min(max(x, radius), size - radius)
    cy = min(max(y, radius), size - radius)
    return (x - cx) ** 2 + (y - cy) ** 2 <= radius * radius


def _in_rounded_square(x: float, y: float, left: float, top: float,
                       right: float, bottom: float, radius: float) -> bool:
    if x < left or x > right or y < top or y > bottom:
        return False
    cx = min(max(x, left + radius), right - radius)
    cy = min(max(y, top + radius), bottom - radius)
    return (x - cx) ** 2 + (y - cy) ** 2 <= radius * radius


def _tile_hit(x: float, y: float, size: float) -> int | None:
    """四角方块的命中索引；返回 None 表示落在底色上。"""
    inset = size * 0.11
    gap = size * 0.05
    side = (size - inset * 2 - gap) / 2
    radius = side * 0.24

    boxes = (
        (inset, inset, inset + side, inset + side),
        (size - inset - side, inset, size - inset, inset + side),
        (inset, size - inset - side, inset + side, size - inset),
        (size - inset - side, size - inset - side, size - inset, size - inset),
    )
    for index, (left, top, right, bottom) in enumerate(boxes):
        if _in_rounded_square(x, y, left, top, right, bottom, radius):
            return index
    return None


def render(size: int) -> list[list[tuple[int, int, int, int]]]:
    """超采样后下采样，返回 RGBA 行数组（自上而下）。"""
    radius = size * 0.22
    big = size * SS
    rows = []
    for y in range(size):
        row = []
        for x in range(size):
            acc = [0.0, 0.0, 0.0, 0.0]
            for sy in range(SS):
                for sx in range(SS):
                    px = x * SS + sx + 0.5
                    py = y * SS + sy + 0.5
                    if not _inside_rounded(px, py, big, radius * SS):
                        continue
                    index = _tile_hit(px, py, big)
                    color = BG if index is None else TILE[index]
                    acc[0] += color[0]
                    acc[1] += color[1]
                    acc[2] += color[2]
                    acc[3] += 255
            total = SS * SS
            alpha = acc[3] / total
            if alpha < 1:
                row.append((0, 0, 0, 0))
                continue
            cover = acc[3] / 255
            row.append((round(acc[0] / cover), round(acc[1] / cover),
                        round(acc[2] / cover), round(alpha)))
        rows.append(row)
    return rows


def to_bmp(rows) -> bytes:
    size = len(rows)
    xor = bytearray()
    for y in range(size - 1, -1, -1):
        for r, g, b, a in rows[y]:
            xor += bytes((b, g, r, a))
    mask_row = ((size + 31) // 32) * 4
    and_mask = bytes(mask_row * size)
    header = struct.pack(
        "<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0,
        len(xor) + len(and_mask), 0, 0, 0, 0,
    )
    return header + bytes(xor) + and_mask


def to_png(rows) -> bytes:
    size = len(rows)
    raw = bytearray()
    for row in rows:
        raw.append(0)
        for r, g, b, a in row:
            raw += bytes((r, g, b, a))

    def chunk(tag: bytes, data: bytes) -> bytes:
        return (struct.pack(">I", len(data)) + tag + data
                + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))

    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(raw), 9))
            + chunk(b"IEND", b""))


def main() -> None:
    target = Path(__file__).with_name("Assets") / "hotcorners.ico"
    target.parent.mkdir(parents=True, exist_ok=True)

    images = []
    for size in SIZES:
        rows = render(size)
        images.append((size, to_png(rows) if size >= 128 else to_bmp(rows)))

    offset = 6 + 16 * len(images)
    directory = struct.pack("<HHH", 0, 1, len(images))
    entries, blobs = b"", b""
    for size, data in images:
        dimension = 0 if size >= 256 else size
        entries += struct.pack("<BBBBHHII", dimension, dimension, 0, 0, 1, 32,
                               len(data), offset)
        blobs += data
        offset += len(data)

    ico = directory + entries + blobs
    target.write_bytes(ico)
    print(f"ICO {len(images)} sizes {SIZES} total={len(ico)} bytes")

    preview = target.with_suffix(".png")
    preview.write_bytes(to_png(render(256)))
    print(f"PNG 256x256 total={preview.stat().st_size} bytes")
    print("OK:", target, preview)


if __name__ == "__main__":
    main()
