#!/usr/bin/env python3
"""生成本地原创场景贴片。全部图形由几何符号、色块和磨损遮罩绘制，不调用外部素材。"""

from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets" / "Resources" / "Art" / "Decals"
SOURCE = ROOT / "ArtSource" / "Decals"

SCALE = 2
INK = (221, 216, 202, 255)
INK_DIM = (166, 164, 154, 225)
SAND = (184, 153, 104, 235)
ORANGE = (232, 94, 28, 255)
ORANGE_DIM = (139, 58, 24, 225)
TEAL = (70, 158, 139, 255)
TEAL_DIM = (35, 85, 80, 225)
DARK = (24, 31, 36, 238)


def new_canvas(width: int, height: int):
    image = Image.new("RGBA", (width * SCALE, height * SCALE), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def scaled_box(box):
    return tuple(int(value * SCALE) for value in box)


def rect(draw, box, fill=None, outline=None, width=1, radius=0):
    target = scaled_box(box)
    if radius:
        draw.rounded_rectangle(target, radius=radius * SCALE, fill=fill, outline=outline,
                               width=max(1, width * SCALE))
    else:
        draw.rectangle(target, fill=fill, outline=outline, width=max(1, width * SCALE))


def line(draw, points, fill, width=1, joint="curve"):
    scaled = [(int(x * SCALE), int(y * SCALE)) for x, y in points]
    draw.line(scaled, fill=fill, width=max(1, int(width * SCALE)), joint=joint)


def polygon(draw, points, fill):
    draw.polygon([(int(x * SCALE), int(y * SCALE)) for x, y in points], fill=fill)


def ellipse(draw, box, fill=None, outline=None, width=1):
    target = scaled_box(box)
    draw.ellipse(target, fill=fill, outline=outline, width=max(1, width * SCALE))


def arc(draw, box, start, end, fill, width=1):
    target = scaled_box(box)
    draw.arc(target, start=start, end=end, fill=fill, width=max(1, width * SCALE))


def diamond(draw, cx, cy, radius, fill=None, outline=None, width=1):
    points = [(cx, cy - radius), (cx + radius, cy), (cx, cy + radius), (cx - radius, cy)]
    if fill:
        polygon(draw, points, fill)
    if outline:
        line(draw, points + [points[0]], outline, width)


def hexagon_points(cx, cy, radius, rotation=30.0):
    return [
        (cx + math.cos(math.radians(rotation + i * 60)) * radius,
         cy + math.sin(math.radians(rotation + i * 60)) * radius)
        for i in range(6)
    ]


def corner_brackets(draw, box, color, length=36, width=5, inset=12):
    left, top, right, bottom = box
    left += inset
    top += inset
    right -= inset
    bottom -= inset
    for x_sign, x in ((1, left), (-1, right)):
        for y_sign, y in ((1, top), (-1, bottom)):
            line(draw, [(x + x_sign * length, y), (x, y), (x, y + y_sign * length)],
                 color, width, joint="curve")


def wear_alpha(image: Image.Image, seed: int, base: float = 0.985):
    width, height = image.size
    noise = Image.effect_noise((width, height), 52).convert("L")
    # 大部分区域保持完整，只有高亮噪点形成细小掉漆和擦痕。
    chips = noise.point(lambda value: 255 if value > 157 else 0)
    chips = chips.filter(ImageFilter.GaussianBlur(0.35))
    alpha = image.getchannel("A")
    worn = ImageChops.multiply(alpha, chips)
    mix = Image.blend(alpha, worn, 0.22 * (1.0 - base + 0.55))
    result = image.copy()
    result.putalpha(mix)
    return result


def save_decal(image: Image.Image, name: str, width: int, height: int, description: str):
    image = image.resize((width, height), Image.Resampling.LANCZOS)
    image = wear_alpha(image, sum(ord(ch) for ch in name), base=0.985)
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE.mkdir(parents=True, exist_ok=True)
    path = OUT / (name + ".png")
    image.save(path, optimize=True)
    print(f"DECAL {name}: {width}x{height} -> {path}")
    return {
        "file": f"Assets/Resources/Art/Decals/{name}.png",
        "size": [width, height],
        "source": "本地程序化原创绘制，无外部图片、无文字、无官方素材",
        "description": description,
    }


def make_maintenance():
    width, height = 1024, 512
    image, draw = new_canvas(width, height)
    # 左侧六角检修徽记：双层边框、中心轴承和四条诊断刻度。
    outer = hexagon_points(196, 256, 142)
    inner = hexagon_points(196, 256, 112)
    polygon(draw, outer, DARK)
    line(draw, outer + [outer[0]], INK, 9)
    line(draw, inner + [inner[0]], TEAL, 6)
    ellipse(draw, (156, 216, 236, 296), fill=INK)
    ellipse(draw, (176, 236, 216, 276), fill=DARK)
    for index in range(6):
        angle = math.radians(index * 60 + 30)
        x1 = 196 + math.cos(angle) * 118
        y1 = 256 + math.sin(angle) * 118
        x2 = 196 + math.cos(angle) * 80
        y2 = 256 + math.sin(angle) * 80
        line(draw, [(x1, y1), (x2, y2)], INK_DIM, 7)
    line(draw, [(132, 256), (260, 256)], ORANGE, 8)
    line(draw, [(196, 192), (196, 320)], ORANGE, 8)
    diamond(draw, 196, 256, 22, fill=TEAL)
    # 右侧诊断面板与状态条。
    rect(draw, (378, 118, 946, 394), fill=(18, 25, 29, 165), outline=INK, width=4, radius=28)
    rect(draw, (398, 138, 926, 184), fill=TEAL, radius=10)
    rect(draw, (398, 138, 590, 184), fill=INK, radius=10)
    for row in range(4):
        y = 220 + row * 40
        rect(draw, (404, y, 644, y + 14), fill=INK_DIM, radius=6)
        dot_color = ORANGE if row == 1 else TEAL
        ellipse(draw, (668, y - 3, 688, y + 17), fill=dot_color)
        rect(draw, (712, y, 904 - row * 28, y + 14), fill=INK, radius=6)
    # 顶部和底部的定位刻度。
    for x in range(378, 947, 34):
        line(draw, [(x, 62), (x, 88)], INK_DIM, 3)
        line(draw, [(x, 424), (x, 450)], INK_DIM, 3)
    corner_brackets(draw, (18, 18, 1006, 494), ORANGE_DIM, length=42, width=5, inset=0)
    return image


def make_reactor_warning():
    width, height = 1024, 512
    image, draw = new_canvas(width, height)
    rect(draw, (34, 62, 990, 450), fill=(18, 23, 25, 168), outline=ORANGE, width=6, radius=26)
    # 三角警告牌内部绘制能量闪电，不采用任何受保护标志。
    triangle = [(228, 104), (370, 388), (86, 388)]
    polygon(draw, triangle, DARK)
    line(draw, triangle + [triangle[0]], ORANGE, 12)
    polygon(draw, [(232, 166), (180, 270), (230, 270), (200, 350), (286, 238),
                   (236, 238), (270, 166)], INK)
    # 右侧等宽警示条和能量剂量刻度。
    for index in range(6):
        x = 432 + index * 82
        polygon(draw, [(x, 126), (x + 50, 126), (x + 18, 208), (x - 32, 208)],
                ORANGE if index % 2 == 0 else INK_DIM)
    line(draw, [(420, 260), (930, 260)], INK, 5)
    for index in range(9):
        x = 430 + index * 58
        color = ORANGE if index >= 6 else TEAL
        rect(draw, (x, 288, x + 32, 384), fill=color, radius=4)
        rect(draw, (x + 8, 298, x + 24, 318), fill=DARK, radius=2)
    for index in range(9):
        x = 430 + index * 58
        line(draw, [(x, 404), (x + 32, 404)], INK_DIM, 6)
    corner_brackets(draw, (54, 82, 970, 430), INK_DIM, length=30, width=4, inset=0)
    return image


def make_route_arrow():
    width, height = 1024, 1024
    image, draw = new_canvas(width, height)
    # 大号通道箭头：三层嵌套箭头，给地面提供远距离可读方向。
    def arrow(cx, tip_y, base_y, half_width, head_depth, color):
        polygon(draw, [
            (cx, tip_y),
            (cx + half_width, tip_y + head_depth),
            (cx + half_width * 0.48, tip_y + head_depth),
            (cx + half_width * 0.48, base_y),
            (cx - half_width * 0.48, base_y),
            (cx - half_width * 0.48, tip_y + head_depth),
            (cx - half_width, tip_y + head_depth),
        ], color)

    arrow(512, 112, 782, 330, 250, (14, 20, 22, 160))
    arrow(512, 150, 746, 264, 210, INK)
    arrow(512, 208, 704, 166, 144, ORANGE)
    arrow(512, 278, 648, 82, 76, (14, 20, 22, 220))
    # 箭头下方的分段引导条与刻度。
    for index in range(4):
        y = 814 + index * 38
        rect(draw, (286, y, 738, y + 16), fill=INK if index % 2 == 0 else TEAL_DIM, radius=5)
    for y in range(90, 932, 72):
        line(draw, [(78, y), (142, y)], INK_DIM, 6)
        line(draw, [(882, y), (946, y)], INK_DIM, 6)
    for x in (118, 512, 906):
        ellipse(draw, (x - 15, 914, x + 15, 944), fill=ORANGE if x == 512 else TEAL)
    return image


def make_cargo_mark():
    width, height = 1024, 1024
    image, draw = new_canvas(width, height)
    # 货箱识别章：外方框、层叠货箱、斜向绑带与四角定位标记。
    rect(draw, (112, 112, 912, 912), fill=(16, 22, 26, 164), outline=INK, width=12, radius=34)
    rect(draw, (154, 154, 870, 870), outline=TEAL, width=6, radius=20)
    for row, count in ((0, 2), (1, 3), (2, 2)):
        width_box = 150
        gap = 26
        total = count * width_box + (count - 1) * gap
        start_x = 512 - total // 2
        y = 246 + row * 174
        for index in range(count):
            x = start_x + index * (width_box + gap)
            color = ORANGE if (row + index) % 3 == 0 else INK
            rect(draw, (x, y, x + width_box, y + 132), outline=color, width=10, radius=8)
            line(draw, [(x + 22, y + 34), (x + width_box - 22, y + 34)], color, 7)
            line(draw, [(x + 22, y + 98), (x + width_box - 22, y + 98)], INK_DIM, 5)
    for offset in (72, 0):
        line(draw, [(190 + offset, 800), (404 + offset, 194)], ORANGE_DIM, 9)
        line(draw, [(620 + offset, 800), (834 + offset, 194)], ORANGE_DIM, 9)
    corner_brackets(draw, (70, 70, 954, 954), ORANGE, length=86, width=12, inset=0)
    for cx, cy in ((512, 96), (512, 928), (96, 512), (928, 512)):
        diamond(draw, cx, cy, 24, fill=TEAL, outline=DARK, width=4)
    return image


def make_access_chevrons():
    width, height = 1024, 256
    image, draw = new_canvas(width, height)
    rect(draw, (18, 22, 1006, 234), fill=(15, 21, 24, 156), outline=INK_DIM, width=4, radius=18)
    for index in range(7):
        x = 92 + index * 126
        color = ORANGE if index in (0, 6) else INK
        line(draw, [(x, 66), (x + 48, 128), (x, 190)], color, 16, joint="curve")
        line(draw, [(x + 34, 66), (x + 82, 128), (x + 34, 190)],
             TEAL if index not in (0, 6) else ORANGE_DIM, 8, joint="curve")
    for x in range(48, 991, 64):
        line(draw, [(x, 212), (x, 226)], INK_DIM, 3)
    return image


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    SOURCE.mkdir(parents=True, exist_ok=True)
    items = [
        (make_maintenance(), "decal_maintenance", 1024, 512, "检修徽记与诊断面板，用于墙面和设备侧板"),
        (make_reactor_warning(), "decal_reactor_warning", 1024, 512, "能量设备警示贴片，用于反应堆与危险区域墙面"),
        (make_route_arrow(), "decal_route_arrow", 1024, 1024, "地面推进方向箭头，用于主通道与侧翼通道"),
        (make_cargo_mark(), "decal_cargo_mark", 1024, 1024, "货箱识别章，用于货运区地面和储物位置"),
        (make_access_chevrons(), "decal_access_chevrons", 1024, 256, "连续导向条，用于门区与墙面横向标识"),
    ]
    manifest = {
        "tool": "Python 3 + Pillow，固定几何图形与程序化噪点磨损",
        "license": "项目内原创生成，可随项目修改与分发",
        "assets": [],
    }
    for image, name, width, height, description in items:
        manifest["assets"].append(save_decal(image, name, width, height, description))
    (SOURCE / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")

    # 生成等比例联系表，便于人工检查透明底、边缘和配色。
    sheet = Image.new("RGBA", (1600, 1040), (23, 28, 31, 255))
    cursor_x, cursor_y = 30, 30
    for item, (_, name, _, _, _) in zip(manifest["assets"], items):
        decal = Image.open(ROOT / item["file"]).convert("RGBA")
        decal.thumbnail((740, 300), Image.Resampling.LANCZOS)
        if cursor_x + decal.width + 30 > sheet.width:
            cursor_x = 30
            cursor_y += 330
        sheet.alpha_composite(decal, (cursor_x, cursor_y))
        cursor_x += decal.width + 40
    sheet.convert("RGB").save(SOURCE / "decal_contact_sheet.jpg", quality=92)
    print(f"CONTACT {SOURCE / 'decal_contact_sheet.jpg'}")


if __name__ == "__main__":
    main()
