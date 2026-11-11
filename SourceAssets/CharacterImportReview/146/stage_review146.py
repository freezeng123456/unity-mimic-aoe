"""Stage only the new derived review assets in the existing warm Unity project."""
import hashlib
import json
import shutil
from pathlib import Path

from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[3]
RESEARCH = ROOT / 'Builds/AssetResearch146'
PROJECT = ROOT / 'Builds/Tests/native-smoke-134-assets-nfm06274/project'
DEST = PROJECT / 'Assets/Review146'


def main():
    assert (PROJECT / 'ProjectSettings/ProjectVersion.txt').is_file()
    assert (PROJECT / 'Library').is_dir()
    entries = []

    def copy(source, relative):
        source = Path(source)
        target = DEST / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        digest = hashlib.sha256(source.read_bytes()).hexdigest()
        if not target.exists() or hashlib.sha256(target.read_bytes()).hexdigest() != digest:
            shutil.copy2(source, target)
        assert hashlib.sha256(target.read_bytes()).hexdigest() == digest
        entries.append({'source': str(source.relative_to(ROOT)),
                        'target': str(target.relative_to(PROJECT)),
                        'bytes': target.stat().st_size, 'sha256': digest})

    copy(RESEARCH / 'Character/Janissary146.fbx', 'Character/Janissary146.fbx')
    for name in ('Albedo', 'Normal', 'MetalSmooth'):
        filename = 'Janissary146_' + name + '.png'
        copy(RESEARCH / 'Character/Textures' / filename, 'Character/Textures/' + filename)
    copy(RESEARCH / 'Miquelet/Miquelet146.fbx', 'Weapon/Miquelet146.fbx')
    for name in ('MiqueletAlbedo.png', 'MiqueletNormal.png', 'MiqueletMetallicSmoothness.png'):
        copy(RESEARCH / 'Miquelet' / name, 'Weapon/Textures/' + name)
    hat = ROOT / 'Builds/AssetResearch145/JanissaryHat/Prepared'
    for name in ('Bork145Albedo.png', 'Bork145Normal.png'):
        copy(hat / name, 'Character/Textures/' + name)

    # URP expects smoothness in alpha rather than a separate roughness texture.
    generated = RESEARCH / 'Character/Textures'
    rough = Image.open(hat / 'Bork145Roughness.png').convert('L')
    zero = Image.new('L', rough.size, 0)
    Image.merge('RGBA', (zero, zero, zero, ImageOps.invert(rough))).save(generated / 'Bork146MetalSmooth.png')
    Image.new('RGBA', (1, 1), (255, 255, 255, 255)).save(generated / 'White146.png')
    for name in ('Bork146MetalSmooth.png', 'White146.png'):
        copy(generated / name, 'Character/Textures/' + name)
    for source in sorted((ROOT / 'SourceAssets/CharacterImportReview/146/unity').glob('*.cs')):
        copy(source, 'Editor/' + source.name)
    (RESEARCH / 'staging.json').write_text(json.dumps({'project': str(PROJECT), 'files': entries}, indent=2) + '\n')
    print(json.dumps({'stagedFiles': len(entries), 'bytes': sum(x['bytes'] for x in entries)}))


if __name__ == '__main__':
    main()
