"""Stage the revised character while retaining the accepted 146 review unchanged."""
import argparse
import hashlib
import importlib.util
import json
import shutil
from pathlib import Path

from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[3]
RESEARCH = ROOT / 'Builds/AssetResearch147'
PREVIOUS = ROOT / 'SourceAssets/CharacterImportReview/146'
PROJECT = ROOT / 'Builds/Tests/native-smoke-134-assets-nfm06274/project'
DEST = PROJECT / 'Assets/Review147'


def stage():
    assert (PROJECT / 'Library').is_dir(), 'Reuse the existing warm project'
    entries = []

    def copy(source, relative):
        target = DEST / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(source.read_bytes()).hexdigest()
        if not target.exists() or hashlib.sha256(target.read_bytes()).hexdigest() != digest:
            shutil.copy2(source, target)
        assert hashlib.sha256(target.read_bytes()).hexdigest() == digest
        entries.append({'source': str(source.relative_to(ROOT)), 'target': str(target.relative_to(PROJECT)),
                        'bytes': target.stat().st_size, 'sha256': digest})

    character = RESEARCH / 'Character'
    copy(character / 'Janissary146.fbx', 'Character/Janissary147.fbx')
    for name in ('Janissary146_Albedo.png', 'Janissary146_Normal.png', 'Janissary146_MetalSmooth.png'):
        copy(character / 'Textures' / name, 'Character/Textures/' + name)
    weapon = ROOT / 'Builds/AssetResearch146/Miquelet'
    copy(weapon / 'Miquelet146.fbx', 'Weapon/Miquelet146.fbx')
    for name in ('MiqueletAlbedo.png', 'MiqueletNormal.png', 'MiqueletMetallicSmoothness.png'):
        copy(weapon / name, 'Weapon/Textures/' + name)
    hat = ROOT / 'Builds/AssetResearch145/JanissaryHat/Prepared'
    for name in ('Bork145Albedo.png', 'Bork145Normal.png'):
        copy(hat / name, 'Character/Textures/' + name)
    rough = Image.open(hat / 'Bork145Roughness.png').convert('L')
    zero = Image.new('L', rough.size, 0)
    Image.merge('RGBA', (zero, zero, zero, ImageOps.invert(rough))).save(character / 'Textures/Bork146MetalSmooth.png')
    Image.new('RGBA', (1, 1), (255, 255, 255, 255)).save(character / 'Textures/White146.png')
    for name in ('Bork146MetalSmooth.png', 'White146.png'):
        copy(character / 'Textures' / name, 'Character/Textures/' + name)

    # Reuse the tested importer/pose verifier, changing only the isolated review
    # namespace, asset location and invocation environment variable.
    for source in sorted((PREVIOUS / 'unity').glob('*.cs')):
        text = source.read_text()
        revised = text.replace('Review146', 'Review147').replace('Janissary146', 'Janissary147')
        revised = revised.replace('JANISSARY146', 'JANISSARY147').replace('janissary146', 'janissary147')
        target = DEST / 'Editor' / source.name.replace('146', '147')
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(revised)
        entries.append({'source': str(source.relative_to(ROOT)), 'target': str(target.relative_to(PROJECT)),
                        'sourceSha256': hashlib.sha256(source.read_bytes()).hexdigest(),
                        'sha256': hashlib.sha256(target.read_bytes()).hexdigest(), 'bytes': target.stat().st_size})
    native = ROOT / 'SourceAssets/CharacterImportReview/147/native'
    for source in sorted(native.glob('*.cs')):
        relative = 'Editor/' if source.name.startswith('Build') else 'Native/'
        copy(source, relative + source.name)
    copy(ROOT / 'SourceAssets/CharacterImportReview/147/InstallJanissary147.cs', 'Editor/InstallJanissary147.cs')
    copy(ROOT / 'SourceAssets/CharacterImportReview/147/PrepareNative147.cs', 'Editor/PrepareNative147.cs')
    (RESEARCH / 'staging.json').write_text(json.dumps({'files': entries}, indent=2) + '\n')
    print(json.dumps({'stagedFiles': len(entries), 'bytes': sum(x['bytes'] for x in entries)}))


def manifest():
    # The revised geometry retains its original object/material/UV interfaces.
    spec = importlib.util.spec_from_file_location('bindings146', PREVIOUS / 'write_review_manifest146.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.OUT = RESEARCH / 'UnityAudit'
    module.ASSETS = 'Assets/Review147/'
    path = module.OUT / 'intake.json'
    intake = json.loads(path.read_text())
    assert intake['schema'] == 'janissary147-intake-v1'
    compatible = module.OUT / 'intake147-original.json'
    shutil.copy2(path, compatible)
    try:
        intake['schema'] = 'janissary146-intake-v1'
        path.write_text(json.dumps(intake, indent=2) + '\n')
        module.main()
    finally:
        shutil.copy2(compatible, path)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['stage', 'manifest'])
    args = parser.parse_args()
    stage() if args.action == 'stage' else manifest()
