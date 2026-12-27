#!/usr/bin/env python3
"""生成不依赖外部素材的氛围用贴图：浮尘粒子、光束和地面积水遮罩。"""

from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Resources" / "Art" / "Fx"


def smoothstep(edge0: float, edge1: float, value: np.ndarray) -> np.ndarray:
    t = np.clip((value - edge0) / max(edge1 - edge0, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def save_rgba(name: str, rgb: np.ndarray, alpha: np.ndarray) -> None:
    OUTPUT.mkdir(parents=True, exist_ok=True)
    rgba = np.dstack([np.clip(rgb, 0, 255), np.clip(alpha, 0, 255)]).astype(np.uint8)
    image = Image.fromarray(rgba, "RGBA")
    image.save(OUTPUT / name, optimize=True)
    print(f"{name}: {image.width}×{image.height}")


def make_soft_particle() -> None:
    size = 64
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (x + 0.5) / size
    v = (y + 0.5) / size
    nx = (x + 0.5) / size * 2.0 - 1.0
    ny = (y + 0.5) / size * 2.0 - 1.0
    radius = np.sqrt(nx * nx + ny * ny)
    alpha = np.clip(1.0 - radius, 0.0, 1.0) ** 2.1
    alpha = smoothstep(0.0, 1.0, alpha) * 220.0
    rgb = np.full((size, size, 3), 255.0, dtype=np.float32)
    save_rgba("SoftParticle.png", rgb, alpha)


def make_light_shaft() -> None:
    width, height = 128, 256
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    u = (x + 0.5) / width
    v = (y + 0.5) / height
    horizontal = smoothstep(0.02, 0.34, u) * smoothstep(0.02, 0.34, 1.0 - u)
    vertical = np.clip(1.0 - v, 0.0, 1.0) ** 1.25
    streaks = 0.88 + 0.12 * np.sin(u * 24.0 + 0.7) * np.sin(u * 11.0 - 0.4)
    alpha = horizontal * vertical * streaks * 190.0
    rgb = np.empty((height, width, 3), dtype=np.float32)
    rgb[..., 0] = 214.0
    rgb[..., 1] = 236.0
    rgb[..., 2] = 255.0
    save_rgba("LightShaft.png", rgb, alpha)


def make_puddle_mask() -> None:
    size = 512
    rng = np.random.default_rng(20261223)
    coarse = rng.random((16, 16), dtype=np.float32)
    coarse_image = Image.fromarray((coarse * 255).astype(np.uint8), "L").resize(
        (size, size), Image.Resampling.BICUBIC
    )
    coarse = np.asarray(coarse_image, dtype=np.float32) / 255.0
    fine = rng.random((64, 64), dtype=np.float32)
    fine_image = Image.fromarray((fine * 255).astype(np.uint8), "L").resize(
        (size, size), Image.Resampling.BICUBIC
    )
    fine = np.asarray(fine_image, dtype=np.float32) / 255.0

    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    u = (x + 0.5) / size
    v = (y + 0.5) / size
    nx = (x + 0.5) / size * 2.0 - 1.0
    ny = (y + 0.5) / size * 2.0 - 1.0
    ellipse = 1.0 - np.sqrt((nx * 1.08) ** 2 + (ny * 0.72) ** 2)
    field = ellipse * 0.90 + coarse * 0.24 + fine * 0.06
    mask = smoothstep(0.12, 0.54, field)
    edge_x = smoothstep(0.02, 0.24, u) * smoothstep(0.02, 0.24, 1.0 - u)
    edge_y = smoothstep(0.02, 0.24, v) * smoothstep(0.02, 0.24, 1.0 - v)
    mask *= edge_x * edge_y
    mask = np.asarray(
        Image.fromarray((mask * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(4.0)),
        dtype=np.float32,
    ) / 255.0
    alpha = np.clip(mask * 185.0, 0.0, 185.0)

    shade = 96.0 + coarse * 34.0 + fine * 16.0
    rgb = np.dstack([shade * 0.78, shade * 0.90, shade * 1.02])
    save_rgba("PuddleMask.png", rgb, alpha)


def main() -> None:
    make_soft_particle()
    make_light_shaft()
    make_puddle_mask()


if __name__ == "__main__":
    main()
