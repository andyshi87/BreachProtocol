"""把 MW67 枪械原始贴图整理成 Unity URP Lit 可用的三张图。

MCX 与 Benelli M4 的 MRA 贴图按金属度、粗糙度、环境遮蔽三个通道打包。
Unity 的金属度贴图需要把光滑度放进 Alpha，并把遮蔽放到绿色通道，因此
这里生成独立的 _MRA.png，不改动原始贴图。
"""

from __future__ import annotations

import json
from pathlib import Path

from PIL import Image


PROJECT = Path(__file__).resolve().parents[2]
RAW_DIR = PROJECT / "ArtSource" / "MW67Candidates" / "Weapons" / "raw_textures"
OUTPUT_DIR = PROJECT / "Assets" / "Resources" / "Art" / "Textures" / "MW67" / "Weapons"
RECORD_PATH = PROJECT / "ArtSource" / "MW67Candidates" / "Weapons" / "texture_records.json"
TARGET_SIZE = 1024

MAPPING = {
    "MCX": {
        "base": "T_BS_Military_Weapon_MCX_01_C_HD.png",
        "normal": "T_BS_Military_Weapon_MCX_01_N_HD.png",
        "mra": "T_BS_Military_Weapon_MCX_01_MRA_HD.png",
    },
    "Benelli": {
        "base": "T_SM_BS_Military_Weapon_BenelliM4Std_01_C_HD.png",
        "normal": "T_SM_BS_Military_Weapon_BenelliM4Std_01_N_HD.png",
        "mra": "T_SM_BS_Military_Weapon_BenelliM4Std_01_MRA_HD.png",
    },
    "Deagle": {
        "base": "T_BS_Military_Weapon_Deagle_01_C_HD.tga",
        "normal": "T_BS_Military_Weapon_Deagle_01_N_HD.tga",
        "mra": None,
    },
    "Uzi": {
        "base": "T_BS_Military_Weapon_UziSkin_01_C_HD.tga",
        "normal": "T_BS_Military_Weapon_UziSkin_01_N_HD.tga",
        "mra": None,
    },
}


def load_rgb(path: Path) -> Image.Image:
    if not path.exists():
        raise RuntimeError("找不到枪械贴图：" + str(path))
    image = Image.open(path)
    if image.size != (TARGET_SIZE, TARGET_SIZE):
        image = image.resize((TARGET_SIZE, TARGET_SIZE), Image.Resampling.LANCZOS)
    return image.convert("RGB")


def save_rgb(image: Image.Image, path: Path) -> None:
    image.save(path, format="PNG", optimize=True)


def make_unity_mra(source: Image.Image) -> Image.Image:
    red, green, blue = source.split()
    # R 保留金属度，G 换成 URP 遮蔽通道读取的环境遮蔽，B 置空；
    # Alpha 使用 1 - 粗糙度，作为 URP 金属度贴图的光滑度。
    smoothness = green.point(lambda value: 255 - value)
    black = Image.new("L", source.size, 0)
    return Image.merge("RGBA", (red, blue, black, smoothness))


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    records = []
    for name, paths in MAPPING.items():
        base = load_rgb(RAW_DIR / paths["base"])
        normal = load_rgb(RAW_DIR / paths["normal"])
        base_path = OUTPUT_DIR / (name + ".png")
        normal_path = OUTPUT_DIR / (name + "_Normal.png")
        save_rgb(base, base_path)
        save_rgb(normal, normal_path)
        record = {
            "name": name,
            "base": str(base_path),
            "normal": str(normal_path),
            "size": list(base.size),
        }
        if paths["mra"]:
            source_mra = Image.open(RAW_DIR / paths["mra"])
            if source_mra.size != (TARGET_SIZE, TARGET_SIZE):
                source_mra = source_mra.resize(
                    (TARGET_SIZE, TARGET_SIZE), Image.Resampling.LANCZOS
                )
            packed = make_unity_mra(source_mra.convert("RGB"))
            mra_path = OUTPUT_DIR / (name + "_MRA.png")
            packed.save(mra_path, format="PNG", optimize=True)
            record["mra"] = str(mra_path)
        records.append(record)
        print(
            "TEXTURE",
            name,
            base_path.stat().st_size,
            normal_path.stat().st_size,
            (OUTPUT_DIR / (name + "_MRA.png")).stat().st_size if paths["mra"] else 0,
            flush=True,
        )
    RECORD_PATH.write_text(
        json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print("TEXTURE_RECORD", RECORD_PATH, flush=True)


if __name__ == "__main__":
    main()
