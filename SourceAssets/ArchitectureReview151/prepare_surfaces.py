"""Prepare French building PBR maps from Poly Haven's CC0 1K files."""

import hashlib
import io
import json
import uuid
from pathlib import Path
from urllib.request import Request, urlopen

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/Frontier/Resources/Architecture151"
WORK = ROOT / "Builds/AssetResearch151"
DOWNLOADS = WORK / "SourceDownloads"
SIZE = 512
LUMINANCE = np.array([.2126, .7152, .0722], dtype=np.float32)
# Map names, source asset, median sRGB luminance, contrast and crop.
# Crops match the rows at the repeat boundary and omit the slate ridge.
SURFACES = {
    "Plaster": ("painted_plaster_wall", .86, 1.40, None),
    "Slate": ("roof_slates_03", .83, 1.75, (0, 78, 1024, 1009)),
    "Wood": ("weathered_planks", .83, .90, None),
    "Stone": ("stone_tile_wall", .82, 1.65, (0, 48, 1024, 905)),
}
CHANNELS = ("Diffuse", "nor_gl", "AO", "Rough")


def fetch(url):
    request = Request(url, headers={"User-Agent": "Frontier Reckoning art asset acquisition"})
    with urlopen(request, timeout=30) as stream:
        return stream.read()


def blend_repeat_edges(data, border=6):
    for axis in (0, 1):
        rows = np.swapaxes(data, 0, axis)
        midpoint = (rows[0] + rows[-1]) * .5
        rows[0] = rows[-1] = midpoint
        for offset in range(1, border):
            strength = .5 * (1 - offset / border) ** 2
            first = rows[offset].copy()
            last = rows[-1 - offset].copy()
            rows[offset] = first + (last - first) * strength
            rows[-1 - offset] = last + (first - last) * strength
    return data


def source_maps(asset, crop):
    api = DOWNLOADS / f"{asset}.json"
    if not api.exists():
        api.write_bytes(fetch(f"https://api.polyhaven.com/files/{asset}"))
    entries = json.loads(api.read_text())
    files = []
    images = []
    for channel in CHANNELS:
        entry = entries[channel]["1k"]["jpg"]
        path = DOWNLOADS / entry["url"].rsplit("/", 1)[1]
        data = path.read_bytes() if path.exists() else fetch(entry["url"])
        digest = hashlib.md5(data).hexdigest()
        if len(data) != entry["size"] or digest != entry["md5"]:
            raise ValueError(f"Size or MD5 differs from Poly Haven API for {path.name}")
        if not path.exists():
            path.write_bytes(data)
        mode = "RGB" if channel in ("Diffuse", "nor_gl") else "L"
        with Image.open(io.BytesIO(data)) as image:
            if image.size != (1024, 1024):
                raise ValueError(f"Expected a 1K source for {path.name}")
            image = image.convert(mode)
            if crop is not None:
                image = image.crop(crop)
            resized = image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
            images.append(blend_repeat_edges(np.asarray(resized, dtype=np.float32) / 255))
        files.append({
            "channel": channel, "url": entry["url"], "bytes": len(data),
            "md5": digest, "sha256": hashlib.sha256(data).hexdigest(),
        })
    return files, images


def write_texture(name, data, template):
    path = OUTPUT / f"{name}.png"
    pixels = np.rint(np.clip(data, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(pixels).save(path, optimize=True)
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "frontier-reckoning/Architecture151/" + path.name).hex
    lines = [line.rstrip() for line in template.splitlines()]
    for index, line in enumerate(lines):
        if line.startswith("guid:"):
            lines[index] = f"guid: {guid}"
        elif line.startswith("    sRGBTexture:"):
            lines[index] = f"    sRGBTexture: {int(name.endswith('Albedo'))}"
        elif line.startswith("  textureType:"):
            lines[index] = f"  textureType: {int(name.endswith('Normal'))}"
        elif line.lstrip().startswith("maxTextureSize:"):
            lines[index] = line.replace("1024", str(SIZE))
        elif line.startswith("    textureCompression:"):
            lines[index] = "    textureCompression: 2"
    path.with_suffix(".png.meta").write_text("\n".join(lines) + "\n")
    data = path.read_bytes()
    return {"file": path.name, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    DOWNLOADS.mkdir(parents=True, exist_ok=True)
    folder_guid = uuid.uuid5(uuid.NAMESPACE_URL, "frontier-reckoning/Architecture151").hex
    OUTPUT.with_suffix(".meta").write_text(
        f"fileFormatVersion: 2\nguid: {folder_guid}\nfolderAsset: yes\n"
        "DefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n"
    )
    template = (OUTPUT.parent / "Environment144/WoodNormal.png.meta").read_text()
    manifest = {}
    for surface, (asset, median, contrast, crop) in SURFACES.items():
        sources, (color, normal, ao, rough) = source_maps(asset, crop)
        luminance = color @ LUMINANCE
        tinted = (median + (luminance - np.median(luminance)) * contrast)[..., None]
        albedo = tinted + (color - luminance[..., None]) * .50
        # Preserve fine mortar and tile joints after mip reduction and tint.
        if surface in ("Slate", "Stone"):
            joint_shade = .26 if surface == "Slate" else .32
            albedo *= (1 - joint_shade * (1 - ao))[..., None]
        vector = normal * 2 - 1
        vector /= np.maximum(np.linalg.norm(vector, axis=-1, keepdims=True), 1e-5)
        normal = vector * .5 + .5
        zeros = np.zeros_like(ao)
        mask = np.stack((zeros, ao, zeros, 1 - rough), axis=-1)
        runtime = []
        for role, pixels in (("Albedo", albedo), ("Normal", normal), ("Mask", mask)):
            runtime.append(write_texture(surface + role, pixels, template))
        manifest[surface] = {"sourceCrop": crop, "sources": sources, "runtime": runtime}
    (WORK / "texture-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    total = sum(file["bytes"] for surface in manifest.values() for file in surface["runtime"])
    print(f"Prepared {len(manifest) * 3} textures at {SIZE} × {SIZE}, {total:,} bytes")


if __name__ == "__main__":
    main()
