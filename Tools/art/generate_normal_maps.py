#!/usr/bin/env python3
"""从现有可平铺表面贴图生成切线空间法线贴图，供工业表面、护甲与枪械材质使用。"""

from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter


TEXTURES = {
    "FloorDetail": ("", 3.0),
    "WallDetail": ("", 3.8),
    "CargoDetail": ("", 3.2),
    "HazardStripes": ("", 2.2),
    "GrateDetail": ("", 4.8),
    "ArmorPlates": ("", 4.2),
    "GunmetalDetail": ("", 3.4),
    "BulkheadDetail": ("", 3.8),
    "DeckTread": ("", 4.6),
    "UndersuitWeave": ("", 2.6),
    "ReactorHousing": ("../Spare/Textures", 3.2),
    "CeilingTruss": ("../Spare/Textures", 3.8),
    "BunkerConcrete": ("../Spare/Textures", 3.0),
    "RoofPanel": ("../Spare/Textures", 3.4),
    "PipeJacket": ("../Spare/Textures", 2.8),
    "TrenchCover": ("../Spare/Textures", 4.2),
    "WallLouver": ("../Spare/Textures", 3.8),
    "SupportPier": ("../Spare/Textures", 3.0),
    "FloorSlab": ("../Spare/Textures", 3.2),
    "CoverArmor": ("../Spare/Textures", 3.6),
    "PlatformDeck": ("../Spare/Textures", 4.0),
    "ColumnCladding": ("../Spare/Textures", 3.4),
    "LowerWallPanel": ("../Spare/Textures", 3.2),
    "BridgeGirder": ("../Spare/Textures", 3.4),
    "FoundryShell": ("../Spare/Textures", 3.6),
    "TrenchLiner": ("../Spare/Textures", 3.2),
    "AegisArmor": ("../Spare/Textures", 3.6),
    "EclipseArmor": ("../Spare/Textures", 3.8),
    "BridgeDeckGrip": ("../Spare/Textures", 4.2),
    "FoundryBasinTile": ("../Spare/Textures", 3.8),
    "TrenchGrateDeck": ("../Spare/Textures", 4.4),
    "AegisRingInlay": ("../Spare/Textures", 3.4),
    "EclipseObsidianTile": ("../Spare/Textures", 3.8),
}


def height_from_image(image: Image.Image) -> np.ndarray:
    rgb = np.asarray(image.convert("RGB"), dtype=np.float32) / 255.0
    luma = rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722
    peak = rgb.max(axis=2)
    # 同时利用亮度和高光骨架，让接缝、铆钉和格栅在法线里有更清晰的起伏。
    return np.clip(luma * 0.68 + peak * 0.32, 0.0, 1.0)


def generate_normal(source: Path, destination: Path, strength: float) -> None:
    image = Image.open(source)
    height_image = Image.fromarray(np.uint8(np.clip(height_from_image(image), 0.0, 1.0) * 255.0), "L")
    height_image = height_image.filter(ImageFilter.GaussianBlur(radius=0.65))
    height = np.asarray(height_image, dtype=np.float32) / 255.0

    # 环绕取样保证四方连续，法线贴图和原始表面贴图可以共用同一套世界平铺。
    left = np.roll(height, 1, axis=1)
    right = np.roll(height, -1, axis=1)
    up = np.roll(height, 1, axis=0)
    down = np.roll(height, -1, axis=0)
    up_left = np.roll(np.roll(height, 1, axis=0), 1, axis=1)
    up_right = np.roll(np.roll(height, 1, axis=0), -1, axis=1)
    down_left = np.roll(np.roll(height, -1, axis=0), 1, axis=1)
    down_right = np.roll(np.roll(height, -1, axis=0), -1, axis=1)

    dx = ((right + up_right + down_right) - (left + up_left + down_left)) * 0.25
    dy = ((down + down_left + down_right) - (up + up_left + up_right)) * 0.25

    nx = -dx * strength * 16.0
    ny = dy * strength * 12.0
    nz = np.ones_like(nx)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= length
    ny /= length
    nz /= length

    normal = np.stack(
        (
            np.clip(nx * 0.5 + 0.5, 0.0, 1.0),
            np.clip(ny * 0.5 + 0.5, 0.0, 1.0),
            np.clip(nz * 0.5 + 0.5, 0.0, 1.0),
        ),
        axis=-1,
    )
    output = Image.fromarray(np.uint8(np.clip(normal, 0.0, 1.0) * 255.0 + 0.5), "RGB")
    destination.parent.mkdir(parents=True, exist_ok=True)
    output.save(destination, format="PNG", optimize=True)
    print(f"{source.name} -> {destination.name} ({output.width}x{output.height}, 强度 {strength:g})")


def main() -> int:
    script_dir = Path(__file__).resolve().parent
    project_root = script_dir.parent.parent
    parser = argparse.ArgumentParser(description="生成《破阵协议》表面贴图配套法线贴图")
    parser.add_argument("--input-dir", type=Path, default=project_root / "Assets" / "Resources" / "Art" / "Textures")
    parser.add_argument("--output-dir", type=Path, default=None)
    args = parser.parse_args()
    output_dir = args.output_dir or args.input_dir

    generated = 0
    for name, (relative_dir, strength) in TEXTURES.items():
        source = args.input_dir / relative_dir / f"{name}.png"
        if not source.exists():
            print(f"跳过缺失贴图：{source}")
            continue
        generate_normal(source, output_dir / relative_dir / f"{name}_Normal.png", strength)
        generated += 1
    print(f"共生成 {generated} 张法线贴图。")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
