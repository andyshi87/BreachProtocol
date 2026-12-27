#!/usr/bin/env python3
"""按清单调用 Agnes 图像接口，并把原图、提示词和接口返回归档到 ArtSource/Agnes。"""

from __future__ import annotations

import argparse
import json
import os
import sys
from datetime import datetime, timezone
from pathlib import Path

import requests


ROOT = Path(__file__).resolve().parents[2]


def load_manifest(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8-sig"))


def api_key() -> str:
    for name in ("AGNES_API_KEY", "AGNES_API_TOKEN", "APIHUB_AGNES_API_KEY"):
        value = os.environ.get(name, "").strip()
        if value:
            return value
    raise SystemExit("缺少 AGNES_API_KEY、AGNES_API_TOKEN 或 APIHUB_AGNES_API_KEY，未发起请求。")


def select_items(manifest: dict, only: set[str]) -> list[dict]:
    items = manifest["items"]
    if not only:
        return items
    selected = [item for item in items if item["id"] in only]
    missing = sorted(only - {item["id"] for item in selected})
    if missing:
        raise SystemExit("清单中找不到这些编号：" + "、".join(missing))
    return selected


def main() -> int:
    parser = argparse.ArgumentParser(description="Agnes 图像生成与归档")
    parser.add_argument("--manifest", default=str(ROOT / "Tools/art/agnes_prompts.json"))
    parser.add_argument("--only", default="", help="只处理这些条目，英文逗号分隔")
    parser.add_argument("--force", action="store_true", help="原图已存在时仍重新生成，会产生新费用")
    parser.add_argument("--base-url", default="")
    parser.add_argument("--model", default="")
    args = parser.parse_args()

    manifest = load_manifest(Path(args.manifest))
    only = {part.strip() for part in args.only.split(",") if part.strip()}
    items = select_items(manifest, only)
    base_url = (args.base_url or os.environ.get("AGNES_BASE_URL") or manifest["base_url"]).rstrip("/")
    model = args.model or manifest["model"]
    archive_root = ROOT / manifest["archive_root"]
    raw_dir = archive_root / "raw"
    record_dir = archive_root / "records"
    raw_dir.mkdir(parents=True, exist_ok=True)
    record_dir.mkdir(parents=True, exist_ok=True)
    pending = [
        item for item in items
        if args.force or not (raw_dir / item["raw_output"]).exists()
        or (raw_dir / item["raw_output"]).stat().st_size == 0
    ]
    if not pending:
        print(f"清单内 {len(items)} 项原图都已存在，未发起付费生成。需要重做时加 --force。", flush=True)
        return 0
    key = api_key()

    session = requests.Session()
    session.headers.update({"Authorization": "Bearer " + key, "Content-Type": "application/json"})
    failures = 0
    for index, item in enumerate(items, 1):
        raw_path = raw_dir / item["raw_output"]
        if raw_path.exists() and raw_path.stat().st_size > 0 and not args.force:
            print(f"[{index}/{len(items)}] 跳过 {item['id']}，原图已存在", flush=True)
            continue

        prompt = item["prompt"]
        negative = item.get("negative_prompt", "").strip()
        if negative:
            prompt = prompt + "\n\n" + negative
        payload = {
            "model": model,
            "prompt": prompt,
            "size": item["size"],
            "ratio": item["ratio"],
            "extra_body": {"response_format": "url"},
        }
        print(f"[{index}/{len(items)}] 生成 {item['id']}（{item['ratio']}，{item['size']}）", flush=True)
        try:
            response = session.post(base_url + "/v1/images/generations", json=payload, timeout=(15, 150))
            if response.status_code >= 400:
                failures += 1
                detail = response.text.replace(key, "[隐藏]")[:500]
                print(f"  HTTP {response.status_code}：{detail}", flush=True)
                continue
            data = response.json()
            urls = data.get("urls") or []
            if not urls:
                for entry in data.get("data", []):
                    if isinstance(entry, dict) and entry.get("url"):
                        urls.append(entry["url"])
            if not urls:
                failures += 1
                print("  返回内容中没有图像地址：" + json.dumps(data, ensure_ascii=False)[:400], flush=True)
                continue
            image_response = session.get(urls[0], timeout=120)
            image_response.raise_for_status()
            raw_path.write_bytes(image_response.content)
            record = {
                "id": item["id"],
                "generated_at": datetime.now(timezone.utc).isoformat(),
                "base_url": base_url,
                "model": model,
                "size": item["size"],
                "ratio": item["ratio"],
                "prompt_used": prompt,
                "urls": urls,
                "raw_file": str(raw_path.relative_to(ROOT)).replace("\\", "/"),
                "response": data,
            }
            (record_dir / (item["id"] + ".json")).write_text(
                json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8"
            )
            print(f"  已保存 {raw_path.name}，{len(image_response.content)} 字节", flush=True)
        except requests.RequestException as error:
            failures += 1
            print("  请求失败：" + str(error).replace(key, "[隐藏]"), flush=True)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
