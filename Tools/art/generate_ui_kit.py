#!/usr/bin/env python3
"""生成《破阵协议》的界面贴图套件，风格为深色工业底、冷色描边与橙色强调。"""

from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter


OUT_DIR = Path(__file__).resolve().parents[2] / "Assets" / "Resources" / "UI"
PREVIEW_PATH = Path(__file__).resolve().parents[2] / "TestResults" / "ui_kit_preview.png"
SCALE = 4


def canvas(width: int, height: int, color=(0, 0, 0, 0)) -> Image.Image:
    return Image.new("RGBA", (width * SCALE, height * SCALE), color)


def finish(image: Image.Image, name: str, width: int, height: int) -> None:
    result = image.resize((width, height), Image.Resampling.LANCZOS)
    result.save(OUT_DIR / f"{name}.png", "PNG", optimize=True)


def s(value: float) -> float:
    return value * SCALE


def chamfer_points(width: int, height: int, cut: float, cut_top_left=True, cut_bottom_right=True):
    w, h, c = s(width), s(height), s(cut)
    tl = c if cut_top_left else 0
    br = c if cut_bottom_right else 0
    return [
        (tl, 0),
        (w, 0),
        (w, h - br),
        (w - br, h),
        (0, h),
        (0, tl),
    ]


def draw_panel_fill(name: str, width: int, height: int, cut: float, top_alpha: int, bottom_alpha: int,
                    border_alpha: int = 120) -> None:
    image = canvas(width, height)
    points = chamfer_points(width, height, cut)
    mask = Image.new("L", image.size, 0)
    ImageDraw.Draw(mask).polygon(points, fill=255)
    gradient = Image.new("RGBA", image.size)
    pixels = gradient.load()
    for y in range(image.size[1]):
        t = y / max(1, image.size[1] - 1)
        alpha = int(top_alpha + (bottom_alpha - top_alpha) * t)
        for x in range(image.size[0]):
            pixels[x, y] = (255, 255, 255, alpha)
    image.paste(gradient, (0, 0), mask)
    draw = ImageDraw.Draw(image)
    draw.line(points + [points[0]], fill=(255, 255, 255, border_alpha), width=max(SCALE, int(s(1.5))), joint="curve")
    # 顶部高光细线与右下切角强调。
    draw.line([(s(cut), s(1.5)), (s(width), s(1.5))], fill=(255, 255, 255, min(255, border_alpha + 78)), width=SCALE)
    draw.line([(s(width - cut), s(height - 1.5)), (s(width - 1.5), s(height - cut))],
              fill=(255, 255, 255, min(255, border_alpha + 90)), width=SCALE)
    finish(image, name, width, height)


def draw_panel_outline(name: str, width: int, height: int, cut: float, alpha: int, width_px: float = 1.8) -> None:
    image = canvas(width, height)
    points = chamfer_points(width, height, cut)
    draw = ImageDraw.Draw(image)
    inset = s(1.2)
    inner = [
        (points[0][0] + inset, points[0][1] + inset),
        (points[1][0] - inset, points[1][1] + inset),
        (points[2][0] - inset, points[2][1] - inset),
        (points[3][0] - inset, points[3][1] - inset),
        (points[4][0] + inset, points[4][1] - inset),
        (points[5][0] + inset, points[5][1] - inset),
    ]
    draw.line(inner + [inner[0]], fill=(255, 255, 255, alpha), width=max(SCALE, int(s(width_px))), joint="curve")
    # 左上与右下两处切角加粗。
    draw.line([(inner[5][0], inner[5][1] + s(16)), (inner[5][0], inner[5][1]), (inner[5][0] + s(16), inner[5][1])],
              fill=(255, 255, 255, min(255, alpha + 70)), width=max(SCALE, int(s(3.2))))
    draw.line([(inner[2][0], inner[2][1] - s(16)), (inner[2][0], inner[2][1]), (inner[2][0] - s(16), inner[2][1])],
              fill=(255, 255, 255, min(255, alpha + 70)), width=max(SCALE, int(s(3.2))))
    finish(image, name, width, height)


def draw_brackets() -> None:
    w, h = 160, 160
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    arm = s(28)
    pad = s(14)
    thick = s(3.5)
    color = (255, 255, 255, 230)
    for cx, cy, dx, dy in [
        (pad, pad, 1, 1),
        (s(w) - pad, pad, -1, 1),
        (pad, s(h) - pad, 1, -1),
        (s(w) - pad, s(h) - pad, -1, -1),
    ]:
        draw.line([(cx + dx * arm, cy), (cx, cy), (cx, cy + dy * arm)], fill=color, width=int(thick), joint="curve")
        draw.ellipse([cx - thick * 0.6, cy - thick * 0.6, cx + thick * 0.6, cy + thick * 0.6], fill=color)
    finish(image, "bracket_frame", w, h)


def draw_pill(name: str, fill: bool, alpha: int = 255) -> None:
    w, h = 96, 40
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    box = [s(1.5), s(1.5), s(w - 1.5), s(h - 1.5)]
    if fill:
        draw.rounded_rectangle(box, radius=s(17), fill=(255, 255, 255, alpha))
        draw.rounded_rectangle([s(4), s(4), s(w - 4), s(h * 0.52)], radius=s(13),
                               fill=(255, 255, 255, min(255, alpha)), outline=None)
        # 用半透明重绘顶部，形成高光层。
        overlay = canvas(w, h)
        od = ImageDraw.Draw(overlay)
        od.rounded_rectangle([s(4), s(4), s(w - 4), s(h * 0.5)], radius=s(12), fill=(255, 255, 255, 40))
        image = Image.alpha_composite(image, overlay)
        draw = ImageDraw.Draw(image)
        draw.rounded_rectangle(box, radius=s(17), outline=(255, 255, 255, min(255, alpha)), width=max(SCALE, int(s(1.2))))
    else:
        draw.rounded_rectangle(box, radius=s(17), outline=(255, 255, 255, alpha), width=max(SCALE, int(s(2))))
    finish(image, name, w, h)


def draw_bar(name: str, filled: bool) -> None:
    w, h = 64, 24
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    box = [s(2), s(2), s(w - 2), s(h - 2)]
    if filled:
        draw.rounded_rectangle(box, radius=s(5), fill=(255, 255, 255, 225))
        overlay = canvas(w, h)
        od = ImageDraw.Draw(overlay)
        od.rounded_rectangle([s(3), s(3), s(w - 3), s(h * 0.5)], radius=s(4), fill=(255, 255, 255, 75))
        image = Image.alpha_composite(image, overlay)
    else:
        draw.rounded_rectangle(box, radius=s(5), fill=(255, 255, 255, 255))
        draw.rounded_rectangle([s(4), s(4), s(w - 4), s(h - 4)], radius=s(3), fill=(0, 0, 0, 95))
    finish(image, name, w, h)


def draw_segments() -> None:
    w, h = 512, 24
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    for x in range(16, w, 32):
        draw.rectangle([s(x), 0, s(x + 2), s(h)], fill=(0, 0, 0, 150))
    finish(image, "bar_segments", w, h)


def draw_frame_exports() -> None:
    draw_panel_fill("panel_fill", 160, 160, 18, 248, 222, 140)
    draw_panel_outline("panel_outline", 160, 160, 18, 185, 1.8)
    draw_panel_fill("card_fill", 128, 128, 14, 245, 212, 130)
    draw_panel_outline("card_outline", 128, 128, 14, 150, 1.5)
    draw_panel_fill("button_fill", 128, 64, 10, 255, 214, 135)
    draw_brackets()
    draw_pill("pill_fill", True, 232)
    draw_pill("pill_outline", False, 210)
    draw_bar("bar_track", False)
    draw_bar("bar_fill", True)
    draw_segments()


def draw_key_badge() -> None:
    w, h = 96, 96
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    outer = [(s(24), s(6)), (s(72), s(6)), (s(92), s(48)), (s(72), s(90)), (s(24), s(90)), (s(4), s(48))]
    inner = [(s(28), s(13)), (s(68), s(13)), (s(84), s(48)), (s(68), s(83)), (s(28), s(83)), (s(12), s(48))]
    draw.polygon(outer, fill=(255, 255, 255, 235))
    draw.polygon(inner, fill=(255, 255, 255, 255))
    draw.line(inner + [inner[0]], fill=(0, 0, 0, 70), width=max(SCALE, int(s(1.5))))
    draw.line([outer[5], outer[0], outer[1]], fill=(255, 255, 255, 255), width=max(SCALE, int(s(2.2))))
    finish(image, "key_badge", w, h)

    ring = canvas(w, h)
    rd = ImageDraw.Draw(ring)
    rd.line(outer + [outer[0]], fill=(255, 255, 255, 230), width=max(SCALE, int(s(3.2))), joint="curve")
    finish(ring, "key_badge_ring", w, h)


def draw_ring() -> None:
    w, h = 192, 192
    image = canvas(w, h)
    draw = ImageDraw.Draw(image)
    cx, cy = s(w / 2), s(h / 2)
    r = s(78)
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(255, 255, 255, 210), width=max(SCALE, int(s(3))))
    r2 = s(66)
    draw.ellipse([cx - r2, cy - r2, cx + r2, cy + r2], outline=(255, 255, 255, 70), width=SCALE)
    for i in range(12):
        a = math.radians(i * 30)
        r0 = s(74)
        r1 = s(82 if i % 3 == 0 else 78)
        draw.line(
            [(cx + math.cos(a) * r0, cy + math.sin(a) * r0), (cx + math.cos(a) * r1, cy + math.sin(a) * r1)],
            fill=(255, 255, 255, 230),
            width=SCALE,
        )
    finish(image, "ring_ticks", w, h)


def draw_radial_glow() -> None:
    w = 256
    image = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    pixels = image.load()
    c = (w - 1) / 2
    for y in range(w):
        for x in range(w):
            d = math.hypot(x - c, y - c) / c
            a = max(0.0, 1.0 - d)
            a = int(255 * (a ** 2.4))
            pixels[x, y] = (255, 255, 255, a)
    image.save(OUT_DIR / "glow_radial.png", "PNG", optimize=True)


def draw_gradient_overlays() -> None:
    w, h = 512, 512
    left = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    px = left.load()
    for x in range(w):
        t = x / (w - 1)
        alpha = int(255 * max(0.0, 1.0 - t) ** 1.45)
        for y in range(h):
            px[x, y] = (255, 255, 255, alpha)
    left.save(OUT_DIR / "gradient_left.png", "PNG", optimize=True)

    bottom = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    px = bottom.load()
    for y in range(h):
        t = y / (h - 1)
        alpha = int(230 * (t ** 1.8))
        for x in range(w):
            px[x, y] = (0, 0, 0, alpha)
    bottom.save(OUT_DIR / "gradient_bottom.png", "PNG", optimize=True)

    vignette = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = vignette.load()
    for y in range(h):
        for x in range(w):
            nx = (x / (w - 1)) * 2 - 1
            ny = (y / (h - 1)) * 2 - 1
            d = math.sqrt(nx * nx * 0.82 + ny * ny)
            a = int(215 * max(0.0, min(1.0, (d - 0.55) / 0.85)) ** 1.6)
            px[x, y] = (0, 0, 0, a)
    vignette.save(OUT_DIR / "vignette.png", "PNG", optimize=True)


def draw_patterns() -> None:
    # 扫描线以 960×540 存储，铺满 1080p 时保持细密。
    w, h = 960, 540
    scan = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = scan.load()
    for y in range(0, h, 3):
        for x in range(w):
            px[x, y] = (0, 0, 0, 70)
    scan.save(OUT_DIR / "scanlines.png", "PNG", optimize=True)

    grid = canvas(128, 128)
    draw = ImageDraw.Draw(grid)
    draw.line([(0, s(1)), (s(128), s(1))], fill=(255, 255, 255, 42), width=SCALE)
    draw.line([(s(1), 0), (s(1), s(128))], fill=(255, 255, 255, 42), width=SCALE)
    draw.line([(s(64), s(60)), (s(64), s(68))], fill=(255, 255, 255, 64), width=SCALE)
    draw.line([(s(60), s(64)), (s(68), s(64))], fill=(255, 255, 255, 64), width=SCALE)
    finish(grid, "grid_tile", 128, 128)


def draw_small_shapes() -> None:
    # 准星刻度
    tick = canvas(12, 40)
    d = ImageDraw.Draw(tick)
    d.rounded_rectangle([s(3), s(2), s(9), s(38)], radius=s(3), fill=(255, 255, 255, 245))
    finish(tick, "tick", 12, 40)

    dot = canvas(24, 24)
    d = ImageDraw.Draw(dot)
    d.ellipse([s(5), s(5), s(19), s(19)], fill=(255, 255, 255, 255))
    finish(dot, "dot", 24, 24)

    hit = canvas(96, 96)
    d = ImageDraw.Draw(hit)
    for sx in (-1, 1):
        for sy in (-1, 1):
            d.line([(s(48 + sx * 12), s(48 + sy * 12)), (s(48 + sx * 36), s(48 + sy * 36))],
                   fill=(255, 255, 255, 255), width=int(s(6)))
    finish(hit, "hitmarker", 96, 96)

    diamond = canvas(48, 48)
    d = ImageDraw.Draw(diamond)
    d.polygon([(s(24), s(3)), (s(45), s(24)), (s(24), s(45)), (s(3), s(24))], fill=(255, 255, 255, 255))
    d.polygon([(s(24), s(11)), (s(37), s(24)), (s(24), s(37)), (s(11), s(24))], fill=(0, 0, 0, 95))
    finish(diamond, "diamond", 48, 48)

    chev = canvas(48, 48)
    d = ImageDraw.Draw(chev)
    d.line([(s(16), s(9)), (s(32), s(24)), (s(16), s(39))], fill=(255, 255, 255, 255), width=int(s(5)),
           joint="curve")
    finish(chev, "chevron", 48, 48)

    arrow = canvas(128, 128)
    d = ImageDraw.Draw(arrow)
    poly = [(64, 10), (110, 72), (82, 64), (82, 116), (46, 116), (46, 64), (18, 72)]
    d.polygon([(s(x), s(y)) for x, y in poly], fill=(255, 255, 255, 255))
    finish(arrow, "arrow_damage", 128, 128)


def draw_logo() -> None:
    w = 256
    image = canvas(w, w)
    d = ImageDraw.Draw(image)
    cx = cy = s(w / 2)
    r = s(104)
    hexagon = [(cx + math.cos(math.radians(60 * i - 30)) * r, cy + math.sin(math.radians(60 * i - 30)) * r)
               for i in range(6)]
    d.line(hexagon + [hexagon[0]], fill=(255, 255, 255, 240), width=int(s(9)), joint="curve")
    r_in = s(78)
    hex_inner = [(cx + math.cos(math.radians(60 * i - 30)) * r_in, cy + math.sin(math.radians(60 * i - 30)) * r_in)
                 for i in range(6)]
    d.line(hex_inner + [hex_inner[0]], fill=(255, 255, 255, 95), width=int(s(2)), joint="curve")
    # 中央的双刃标志，呼应“破阵”。
    d.polygon([(s(82), s(70)), (s(132), s(128)), (s(82), s(186)), (s(104), s(128))],
              fill=(255, 255, 255, 248))
    d.polygon([(s(174), s(70)), (s(124), s(128)), (s(174), s(186)), (s(152), s(128))],
              fill=(255, 255, 255, 248))
    d.line([(cx, s(52)), (cx, s(204))], fill=(255, 255, 255, 255), width=int(s(5)))
    finish(image, "logo_mark", w, w)


def icon(name: str, draw_fn) -> None:
    w = 128
    image = canvas(w, w)
    d = ScaledPen(ImageDraw.Draw(image))
    white = (255, 255, 255, 255)
    soft = (255, 255, 255, 165)
    lw = 8
    draw_fn(d, white, soft, lw)
    finish(image, f"icon_{name}", w, w)


class ScaledPen:
    """把 128 坐标系里的绘图参数统一放大到超采样画布，避免图标缩成一团。"""

    def __init__(self, draw: ImageDraw.ImageDraw):
        self._draw = draw

    @staticmethod
    def _xy(value):
        if isinstance(value, (list, tuple)):
            if value and isinstance(value[0], (list, tuple)):
                return [ScaledPen._xy(item) for item in value]
            return [float(item) * SCALE for item in value]
        return value

    @staticmethod
    def _width(value):
        return max(1, int(round(value * SCALE))) if value is not None else None

    def line(self, xy, fill=None, width=1, joint=None):
        kwargs = {"fill": fill, "width": self._width(width)}
        if joint is not None:
            kwargs["joint"] = joint
        return self._draw.line(self._xy(xy), **kwargs)

    def polygon(self, xy, fill=None, outline=None, width=1):
        kwargs = {"fill": fill}
        if outline is not None:
            kwargs["outline"] = outline
            kwargs["width"] = self._width(width)
        return self._draw.polygon(self._xy(xy), **kwargs)

    def ellipse(self, xy, fill=None, outline=None, width=1):
        kwargs = {"fill": fill}
        if outline is not None:
            kwargs["outline"] = outline
            kwargs["width"] = self._width(width)
        return self._draw.ellipse(self._xy(xy), **kwargs)

    def rectangle(self, xy, fill=None, outline=None, width=1):
        kwargs = {"fill": fill}
        if outline is not None:
            kwargs["outline"] = outline
            kwargs["width"] = self._width(width)
        return self._draw.rectangle(self._xy(xy), **kwargs)

    def rounded_rectangle(self, xy, radius=0, fill=None, outline=None, width=1):
        kwargs = {"radius": radius * SCALE, "fill": fill}
        if outline is not None:
            kwargs["outline"] = outline
            kwargs["width"] = self._width(width)
        return self._draw.rounded_rectangle(self._xy(xy), **kwargs)

    def arc(self, xy, start, end, fill=None, width=1):
        return self._draw.arc(self._xy(xy), start, end, fill=fill, width=self._width(width))

    def pieslice(self, xy, start, end, fill=None, outline=None, width=1):
        kwargs = {"fill": fill}
        if outline is not None:
            kwargs["outline"] = outline
            kwargs["width"] = self._width(width)
        return self._draw.pieslice(self._xy(xy), start, end, **kwargs)


def draw_icons(only: set[str] | None = None) -> None:
    def assault(d, white, soft, lw):
        d.line([(24, 98), (52, 52), (44, 86), (94, 28)], fill=white, width=lw, joint="curve")
        d.line([(58, 98), (96, 66)], fill=soft, width=lw // 2)

    def recon(d, white, soft, lw):
        d.arc([16, 38, 112, 112], 200, 340, fill=white, width=lw)
        d.arc([16, 16, 112, 90], 20, 160, fill=white, width=lw)
        d.ellipse([46, 48, 82, 84], outline=white, width=lw)
        d.ellipse([58, 60, 70, 72], fill=white)

    def tank(d, white, soft, lw):
        d.polygon([(64, 14), (104, 30), (98, 78), (64, 114), (30, 78), (24, 30)], outline=white, width=lw)
        d.line([(64, 32), (64, 92)], fill=soft, width=lw // 2)

    def support(d, white, soft, lw):
        d.ellipse([16, 16, 112, 112], outline=white, width=lw)
        d.rectangle([54, 34, 74, 94], fill=white)
        d.rectangle([34, 54, 94, 74], fill=white)

    def passive(d, white, soft, lw):
        pts = []
        for i in range(16):
            a = i * math.pi / 8 - math.pi / 2
            r = 50 if i % 2 == 0 else 22
            pts.append(((64 + math.cos(a) * r), (64 + math.sin(a) * r)))
        d.polygon(pts, outline=white, width=lw)
        d.ellipse([52, 52, 76, 76], fill=white)

    def flame(d, white, soft, lw):
        pts = [(64, 12), (88, 46), (98, 76), (82, 102), (64, 114), (42, 104), (28, 80), (38, 56), (52, 72), (58, 48)]
        d.polygon([((x), (y)) for x, y in pts], outline=white, width=lw)
        d.arc([44, 64, 84, 104], 30, 320, fill=soft, width=lw // 2)

    def dash(d, white, soft, lw):
        for offset in (0, 36):
            d.line([((20 + offset), (28)), ((56 + offset), (64)), ((20 + offset), (100))],
                   fill=white if offset == 0 else soft, width=lw, joint="curve")

    def overload(d, white, soft, lw):
        pts = [(74, 10), (32, 68), (60, 68), (48, 118), (98, 54), (68, 54)]
        d.polygon([((x), (y)) for x, y in pts], outline=white, width=lw)
        d.line([(64, 44), (58, 64)], fill=soft, width=lw // 2)

    def scan(d, white, soft, lw):
        d.ellipse([44, 44, 84, 84], outline=white, width=lw)
        d.ellipse([58, 58, 70, 70], fill=white)
        d.arc([24, 24, 104, 104], 200, 260, fill=white, width=lw)
        d.arc([24, 24, 104, 104], 290, 350, fill=soft, width=lw // 2)
        d.arc([8, 8, 120, 120], 210, 250, fill=soft, width=lw // 2)

    def shock(d, white, soft, lw):
        d.ellipse([44, 44, 84, 84], fill=white)
        for i in range(8):
            a = i * math.pi / 4
            r0, r1 = 26, 46 if i % 2 == 0 else 38
            d.line([((64 + math.cos(a) * r0), (64 + math.sin(a) * r0)),
                    ((64 + math.cos(a) * r1), (64 + math.sin(a) * r1))], fill=white, width=lw // 2)

    def vision(d, white, soft, lw):
        d.ellipse([22, 22, 106, 106], outline=white, width=lw)
        d.line([(64, 8), (64, 32)], fill=white, width=lw)
        d.line([(64, 96), (64, 120)], fill=white, width=lw)
        d.line([(8, 64), (32, 64)], fill=white, width=lw)
        d.line([(96, 64), (120, 64)], fill=white, width=lw)
        d.ellipse([52, 52, 76, 76], fill=soft)

    def shield(d, white, soft, lw):
        d.polygon([(64, 10), (108, 28), (102, 78), (64, 118), (26, 78), (20, 28)], outline=white, width=lw)
        d.line([(64, 28), (64, 96)], fill=soft, width=lw // 2)
        d.line([(42, 46), (86, 46)], fill=soft, width=lw // 2)

    def slam(d, white, soft, lw):
        d.ellipse([40, 68, 88, 112], outline=white, width=lw)
        d.ellipse([22, 52, 106, 124], outline=soft, width=lw // 2)
        d.line([(64, 8), (64, 48)], fill=white, width=lw)
        d.line([(44, 28), (64, 48), (84, 28)], fill=white, width=lw, joint="curve")

    def fortress(d, white, soft, lw):
        d.rectangle([30, 34, 98, 104], outline=white, width=lw)
        d.rectangle([24, 18, 44, 42], fill=white)
        d.rectangle([54, 18, 74, 42], fill=white)
        d.rectangle([84, 18, 104, 42], fill=white)
        d.line([(64, 54), (64, 90)], fill=soft, width=lw // 2)
        d.line([(48, 72), (80, 72)], fill=soft, width=lw // 2)

    def heal(d, white, soft, lw):
        d.ellipse([16, 16, 112, 112], outline=soft, width=lw // 2)
        d.rectangle([54, 32, 74, 96], fill=white)
        d.rectangle([32, 54, 96, 74], fill=white)
        d.arc([38, 38, 90, 90], 40, 130, fill=white, width=lw // 2)

    def beacon(d, white, soft, lw):
        d.line([(64, 54), (64, 114)], fill=white, width=lw)
        d.line([(40, 114), (88, 114)], fill=white, width=lw)
        d.ellipse([52, 36, 76, 60], fill=white)
        d.arc([30, 14, 98, 76], 205, 335, fill=white, width=lw)
        d.arc([12, 0, 116, 86], 210, 330, fill=soft, width=lw // 2)

    def life(d, white, soft, lw):
        d.polygon([(64, 110), (22, 68), (26, 38), (48, 28), (64, 46), (80, 28), (102, 38), (106, 68)],
                  outline=white, width=lw)
        d.rectangle([56, 44, 72, 84], fill=soft)
        d.rectangle([44, 56, 84, 72], fill=soft)

    def clock(d, white, soft, lw):
        d.ellipse([16, 16, 112, 112], outline=white, width=lw)
        d.line([(64, 34), (64, 64), (86, 78)], fill=white, width=lw, joint="curve")

    def kills(d, white, soft, lw):
        d.ellipse([52, 46, 76, 74], fill=white)
        d.pieslice([34, 12, 94, 88], 190, 350, fill=white)
        d.rectangle([40, 88, 88, 108], fill=white)
        d.ellipse([48, 62, 58, 76], fill=(0, 0, 0, 160))
        d.ellipse([70, 62, 80, 76], fill=(0, 0, 0, 160))

    def accuracy(d, white, soft, lw):
        d.ellipse([18, 18, 110, 110], outline=white, width=lw)
        d.ellipse([42, 42, 86, 86], outline=soft, width=lw // 2)
        d.line([(64, 8), (64, 120)], fill=white, width=lw // 2)
        d.line([(8, 64), (120, 64)], fill=white, width=lw // 2)

    def damage(d, white, soft, lw):
        pts = []
        for i in range(16):
            a = i * math.pi / 8
            r = 52 if i % 2 == 0 else 26
            pts.append(((64 + math.cos(a) * r), (64 + math.sin(a) * r)))
        d.polygon(pts, fill=white)
        d.ellipse([52, 52, 76, 76], fill=(0, 0, 0, 130))

    def wave(d, white, soft, lw):
        for i, x in enumerate((26, 52, 78, 104)):
            h = 34 + i * 16
            d.rounded_rectangle([(x - 7), (112 - h), (x + 7), (112)], radius=(4),
                                fill=white if i >= 2 else soft)

    def rifle(d, white, soft, lw):
        d.polygon([((10), (52)), ((96), (40)), ((112), (48)), ((94), (58)), ((58), (62)),
                   ((52), (78)), ((42), (78)), ((46), (62)), ((10), (64))], fill=white)
        d.polygon([((54), (60)), ((70), (60)), ((66), (90)), ((54), (90))], fill=soft)
        d.rectangle([(28), (64), (48), (74)], fill=soft)

    def pistol(d, white, soft, lw):
        d.polygon([((26), (38)), ((104), (38)), ((104), (58)), ((72), (58)),
                   ((64), (96)), ((42), (96)), ((46), (58)), ((26), (58))], fill=white)
        d.ellipse([(82), (62), (96), (76)], outline=soft, width=lw // 2)

    def shotgun(d, white, soft, lw):
        d.polygon([((8), (46)), ((116), (42)), ((120), (50)), ((108), (56)),
                   ((58), (58)), ((52), (74)), ((36), (74)), ((40), (58)), ((8), (60))], fill=white)
        d.rounded_rectangle([(48), (62), (90), (76)], radius=(5), fill=soft)
        d.rounded_rectangle([(30), (78), (50), (104)], radius=(5), fill=white)
        d.line([((12), (66)), ((108), (62))], fill=soft, width=lw // 2)
        for x in (60, 70, 80):
            d.rounded_rectangle([(x - 3), (28), (x + 3), (44)], radius=(3), fill=soft)

    def rail(d, white, soft, lw):
        d.polygon([((6), (46)), ((38), (41)), ((42), (55)), ((16), (61))], fill=white)
        d.polygon([((36), (41)), ((72), (35)), ((82), (44)), ((78), (62)), ((42), (66))], fill=white)
        d.rectangle([(76), (41), (120), (47)], fill=white)
        d.rectangle([(76), (56), (120), (62)], fill=white)
        d.rectangle([(82), (48), (112), (55)], fill=soft)
        for x in (84, 94, 104, 114):
            d.rounded_rectangle([(x - 3), (35), (x + 3), (64)], radius=(3), fill=soft)
        d.rounded_rectangle([(46), (21), (76), (32)], radius=(4), fill=soft)
        d.polygon([((48), (64)), ((60), (64)), ((56), (94)), ((42), (90))], fill=white)
        d.line([((58), (66)), ((70), (85))], fill=soft, width=lw // 2)
        d.rectangle([(22), (42), (34), (49)], fill=soft)

    def sniper(d, white, soft, lw):
        d.polygon([((8), (44)), ((36), (38)), ((40), (51)), ((18), (59))], fill=white)
        d.polygon([((34), (40)), ((76), (35)), ((86), (45)), ((80), (60)), ((40), (63))], fill=white)
        d.rectangle([(80), (43), (122), (49)], fill=white)
        d.rectangle([(80), (56), (114), (61)], fill=white)
        d.rectangle([(114), (41), (123), (50)], fill=soft)
        d.rectangle([(112), (54), (123), (63)], fill=soft)
        d.rounded_rectangle([(42), (18), (82), (29)], radius=(5), fill=white)
        d.rectangle([(48), (29), (76), (34)], fill=soft)
        d.ellipse([(78), (16), (88), (30)], fill=soft)
        d.polygon([((48), (61)), ((61), (61)), ((56), (95)), ((42), (91))], fill=white)
        d.line([((52), (67)), ((67), (84))], fill=soft, width=lw // 2)
        d.line([((62), (66)), ((74), (85))], fill=soft, width=lw // 2)
        d.rectangle([(84), (64), (94), (83)], fill=soft)
        d.line([((72), (40)), ((78), (36))], fill=soft, width=lw // 2)

    def frag(d, white, soft, lw):
        d.ellipse([(34), (44), (88), (104)], fill=white)
        d.rounded_rectangle([(46), (30), (76), (49)], radius=(7), fill=soft)
        d.rectangle([(48), (26), (80), (35)], fill=white)
        d.line([((80), (29)), ((96), (36)), ((101), (50))], fill=soft, width=lw, joint="curve")
        d.ellipse([(94), (56), (120), (82)], outline=white, width=lw)
        d.ellipse([(55), (58), (67), (70)], fill=soft)
        d.rectangle([(72), (58), (86), (70)], fill=soft)
        d.rectangle([(55), (78), (67), (90)], fill=soft)
        d.rectangle([(72), (78), (86), (90)], fill=soft)

    def ammo(d, white, soft, lw):
        for i, x in enumerate((34, 64, 94)):
            d.rounded_rectangle([(x - 9), (42), (x + 9), (108)], radius=(5), fill=white if i != 1 else soft)
            d.pieslice([(x - 9), (20), (x + 9), (52)], 180, 360, fill=white)

    def lan(d, white, soft, lw):
        d.ellipse([54, 78, 74, 98], fill=white)
        d.arc([34, 52, 94, 112], 215, 325, fill=white, width=lw)
        d.arc([16, 28, 112, 124], 220, 320, fill=soft, width=lw // 2)

    def settings(d, white, soft, lw):
        for y, x in ((36, 80), (64, 48), (92, 86)):
            d.line([((20), (y)), ((108), (y))], fill=soft, width=lw // 2)
            d.ellipse([(x - 10), (y - 10), (x + 10), (y + 10)], fill=white)

    def play(d, white, soft, lw):
        d.polygon([((36), (22)), ((104), (64)), ((36), (106))], fill=white)

    def restart(d, white, soft, lw):
        d.arc([22, 22, 106, 106], 40, 330, fill=white, width=lw)
        d.polygon([((92), (18)), ((114), (46)), ((78), (44))], fill=white)

    def exit_icon(d, white, soft, lw):
        d.line([((56), (20)), ((24), (20)), ((24), (108)), ((56), (108))], fill=soft, width=lw, joint="curve")
        d.line([((50), (64)), ((112), (64))], fill=white, width=lw)
        d.line([((88), (40)), ((112), (64)), ((88), (88))], fill=white, width=lw, joint="curve")

    def home(d, white, soft, lw):
        d.line([((16), (60)), ((64), (18)), ((112), (60))], fill=white, width=lw, joint="curve")
        d.line([((28), (56)), ((28), (106)), ((100), (106)), ((100), (56))], fill=white, width=lw, joint="curve")
        d.rectangle([(54), (74), (74), (106)], fill=soft)

    for name, fn in [
        ("assault", assault), ("recon", recon), ("tank", tank), ("support", support),
        ("passive", passive), ("flame", flame), ("dash", dash), ("overload", overload),
        ("scan", scan), ("shock", shock), ("vision", vision), ("shield", shield),
        ("slam", slam), ("fortress", fortress), ("heal", heal), ("beacon", beacon),
        ("life", life), ("clock", clock), ("kills", kills), ("accuracy", accuracy),
        ("damage", damage), ("wave", wave), ("rifle", rifle), ("pistol", pistol), ("shotgun", shotgun),
        ("rail", rail), ("sniper", sniper), ("frag", frag),
        ("ammo", ammo), ("lan", lan), ("settings", settings), ("play", play),
        ("restart", restart), ("exit", exit_icon), ("home", home),
    ]:
        if only and name not in only:
            continue
        icon(name, fn)


def draw_sniper_scope() -> None:
    width, height = 1024, 576
    image = Image.new("RGBA", (width * 2, height * 2), (0, 0, 0, 246))
    draw = ImageDraw.Draw(image)
    center = (width, height)
    for radius, alpha, stroke in (
        (530, 30, 20),
        (522, 120, 16),
        (514, 255, 8),
    ):
        bbox = [center[0] - radius, center[1] - radius,
                center[0] + radius, center[1] + radius]
        draw.ellipse(bbox, fill=(0, 0, 0, alpha), outline=(0, 0, 0, 255), width=stroke)
    draw.ellipse([center[0] - 513, center[1] - 513,
                  center[0] + 513, center[1] + 513], fill=(0, 0, 0, 0))
    image = image.resize((width, height), Image.Resampling.LANCZOS)
    image.save(OUT_DIR / "scope_mask.png", "PNG", optimize=True)


def draw_preview() -> None:
    files = sorted(OUT_DIR.glob("*.png"))
    if not files:
        return
    cell = 150
    cols = 6
    rows = (len(files) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (10, 18, 29, 255))
    for index, path in enumerate(files):
        img = Image.open(path).convert("RGBA")
        img.thumbnail((cell - 20, cell - 30), Image.Resampling.LANCZOS)
        x = (index % cols) * cell + (cell - img.width) // 2
        y = (index // cols) * cell + 8
        sheet.alpha_composite(img, (x, y))
    PREVIEW_PATH.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW_PATH, "PNG", optimize=True)


def main() -> int:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    requested = set(__import__("sys").argv[1:])
    if requested and requested <= {"rail", "sniper", "frag", "scope"}:
        icon_names = requested & {"rail", "sniper", "frag"}
        if icon_names:
            draw_icons(icon_names)
        if "scope" in requested:
            draw_sniper_scope()
        for name in sorted(requested):
            file_name = "scope_mask.png" if name == "scope" else "icon_" + name + ".png"
            print(f"已生成界面贴图：{OUT_DIR / file_name}")
        return 0
    draw_frame_exports()
    draw_key_badge()
    draw_ring()
    draw_radial_glow()
    draw_gradient_overlays()
    draw_patterns()
    draw_small_shapes()
    draw_logo()
    draw_sniper_scope()
    draw_icons()
    draw_preview()
    print(f"已生成 {len(list(OUT_DIR.glob('*.png')))} 张界面贴图：{OUT_DIR}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
