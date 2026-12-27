#!/usr/bin/env python3
"""把 Agnes 原图归档到游戏资源目录，并把表面贴图处理为无缝 1024 纹理。"""

from __future__ import annotations

import argparse
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[2]


def load_manifest(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8-sig"))


def select_items(manifest: dict, only: set[str]) -> list[dict]:
    items = manifest["items"]
    if not only:
        return items
    selected = [item for item in items if item["id"] in only]
    missing = sorted(only - {item["id"] for item in selected})
    if missing:
        raise SystemExit("清单中找不到这些编号：" + "、".join(missing))
    return selected


def make_tileable(source: Image.Image) -> Image.Image:
    width, height = source.size
    margin_x = int(width * 0.06)
    margin_y = int(height * 0.06)
    cropped = source.convert("RGB").crop((margin_x, margin_y, width - margin_x, height - margin_y))
    base = np.asarray(cropped.resize((512, 512), Image.Resampling.LANCZOS), dtype=np.float32)
    top = np.concatenate([base, np.fliplr(base)], axis=1)
    bottom = np.concatenate([np.flipud(base), np.flipud(np.fliplr(base))], axis=1)
    tile = np.concatenate([top, bottom], axis=0)
    return Image.fromarray(np.clip(tile, 0, 255).astype(np.uint8), "RGB")


def edge_error(image: Image.Image) -> tuple[float, float]:
    pixels = np.asarray(image.convert("RGB"), dtype=np.float32)
    left_right = float(np.abs(pixels[:, 0] - pixels[:, -1]).mean())
    top_bottom = float(np.abs(pixels[0] - pixels[-1]).mean())
    return left_right, top_bottom


def main() -> int:
    parser = argparse.ArgumentParser(description="整理 Agnes 原图为 Unity 资源")
    parser.add_argument("--manifest", default=str(ROOT / "Tools/art/agnes_prompts.json"))
    parser.add_argument("--only", default="", help="只处理这些条目，英文逗号分隔")
    parser.add_argument("--check", action="store_true", help="只检查输出文件是否存在")
    args = parser.parse_args()

    manifest = load_manifest(Path(args.manifest))
    only = {part.strip() for part in args.only.split(",") if part.strip()}
    items = select_items(manifest, only)
    archive_raw = ROOT / manifest["archive_root"] / "raw"
    failures = 0
    for index, item in enumerate(items, 1):
        raw_path = archive_raw / item["raw_output"]
        target = ROOT / item["resource_path"]
        if not raw_path.exists():
            failures += 1
            print(f"[{index}/{len(items)}] 缺少原图 {raw_path}", flush=True)
            continue
        if args.check:
            if not target.exists():
                failures += 1
                print(f"[{index}/{len(items)}] 缺少输出 {target}", flush=True)
            continue
        target.parent.mkdir(parents=True, exist_ok=True)
        if item.get("tileable"):
            source = Image.open(raw_path)
            result = make_tileable(source)
            result.save(target, optimize=True)
            left_right, top_bottom = edge_error(result)
            print(
                f"[{index}/{len(items)}] {item['id']} -> {target.name}，"
                f"{result.width}×{result.height}，接缝误差 {left_right:.3f}/{top_bottom:.3f}",
                flush=True,
            )
        else:
            shutil.copy2(raw_path, target)
            with Image.open(target) as image:
                print(
                    f"[{index}/{len(items)}] {item['id']} -> {target.name}，{image.width}×{image.height}",
                    flush=True,
                )
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
