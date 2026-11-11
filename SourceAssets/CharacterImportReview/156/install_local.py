"""Install a reviewed worker and the matching local catalog."""
import argparse
import hashlib
import json
import re
import shutil
import tempfile
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[3]
OTTOMAN_ASSETS = Path("Assets/LocalArt/Ottoman/Review156")
CATALOG = Path("Assets/LocalArt/British/Review137/Resources/UnitVisuals/SkinnedUnits.asset")


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while block := stream.read(1024 * 1024):
            digest.update(block)
    return digest.hexdigest()


def meta(path):
    return path.with_name(path.name + ".meta")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def install(warm, receipt_path):
    require(warm.is_relative_to(PROJECT / "Builds") and not (PROJECT / "Temp/UnityLockfile").exists(),
            "Use a separate review project and close the main Unity Editor")
    review = json.loads(receipt_path.read_text())
    require(review["status"] == "PASS", "Review receipt did not pass")
    new_assets = Path(review.get("assetRoot", str(OTTOMAN_ASSETS)))
    require(new_assets.parts[:2] == ("Assets", "LocalArt") and len(new_assets.parts) == 4
            and ".." not in new_assets.parts, f"Unexpected destination {new_assets}")
    source_catalog = warm / review["catalogPath"]
    catalog = PROJECT / CATALOG
    require(sha(source_catalog) == review["catalogAfterSha256"]
            and sha(catalog) == review["catalogBeforeSha256"]
            and sha(meta(source_catalog)) == sha(meta(catalog)), "Catalog revision differs")
    index = {}
    for path in (PROJECT / "Assets").rglob("*.meta"):
        match = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(), re.MULTILINE)
        if match:
            index.setdefault(match[1], []).append(path.with_suffix(""))

    files = []
    reused = 0
    for item in review["dependencies"]:
        relative = Path(item["path"])
        require(not relative.is_absolute() and ".." not in relative.parts and relative.parts[0] == "Assets",
                f"Unexpected source path {relative}")
        source = warm / relative
        require(sha(source) == item["sha256"] and sha(meta(source)) == item["metaSha256"],
                f"Review asset changed {relative}")
        if relative.is_relative_to(new_assets):
            require(item["guid"] not in index, f"GUID already in use {relative}")
            files.append((source, relative, item))
        else:
            matches = index.get(item["guid"], [])
            require(len(matches) == 1 and sha(matches[0]) == item["sha256"]
                    and sha(meta(matches[0])) == item["metaSha256"], f"Shared dependency differs {relative}")
            reused += 1

    install_root = PROJECT / new_assets
    require(files and not install_root.exists(), "Expected a fresh local destination")
    install_root.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=install_root.parent) as tmp:
        staging = Path(tmp) / new_assets.name
        for source, relative, item in files:
            dest = staging / relative.relative_to(new_assets)
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, dest)
            shutil.copyfile(meta(source), meta(dest))
            require(sha(dest) == item["sha256"] and sha(meta(dest)) == item["metaSha256"],
                    f"Copy verification failed {relative}")
        staged_catalog = Path(tmp) / CATALOG.name
        shutil.copyfile(source_catalog, staged_catalog)
        require(sha(staged_catalog) == review["catalogAfterSha256"]
                and sha(catalog) == review["catalogBeforeSha256"], "Catalog changed during staging")
        staging.rename(install_root)
        try:
            staged_catalog.replace(catalog)
        except OSError:
            shutil.rmtree(install_root)
            raise
    print(json.dumps({"status": "PASS", "newAssets": len(files), "reusedAssets": reused,
                      "catalogSha256": sha(catalog)}, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("warm_project", type=Path)
    parser.add_argument("prepare_receipt", type=Path)
    args = parser.parse_args()
    install(args.warm_project.resolve(), args.prepare_receipt.resolve())
