#!/usr/bin/env python3
"""Install the author's free Warhorse Lite archive into ignored local assets."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import struct
import zipfile


def install(archive, project):
    project = project.resolve()
    if not (project / 'Assets/Frontier').is_dir():
        raise ValueError('Expected the Frontier Unity project directory')
    root = project / 'Assets/LocalArt/Horses178'
    source = root / 'Source/Warhorse_Lite'
    textures = root / 'Textures'
    source.mkdir(parents=True, exist_ok=True)
    textures.mkdir(exist_ok=True)
    with zipfile.ZipFile(archive) as package:
        prefix = 'Warhorse_Lite/'
        for name in ['Warhorse_Lite.fbx', 'README.md', 'LICENSE.txt']:
            (source / name).write_bytes(package.read(prefix + name))
        glb = package.read(prefix + 'Warhorse_Lite.glb')
        magic, version, length = struct.unpack_from('<4sII', glb)
        if magic != b'glTF' or version != 2 or length != len(glb):
            raise ValueError('Expected the original GLB 2.0 asset')
        json_length, chunk_type = struct.unpack_from('<II', glb, 12)
        if chunk_type != 0x4E4F534A:
            raise ValueError('Missing GLB JSON chunk')
        document = json.loads(glb[20:20 + json_length])
        binary_start = 20 + json_length + 8
        names = {'Warhorse_BaseColor': '.png', 'Warhorse_Normal': '.png', 'Warhorse_MetalRough': '.jpg'}
        for image in document['images']:
            name = image['name']
            if name not in names:
                continue
            view = document['bufferViews'][image['bufferView']]
            start = binary_start + view.get('byteOffset', 0)
            (textures / (name + names[name])).write_bytes(glb[start:start + view['byteLength']])
    stored_archive = root / 'Warhorse_Lite_v1.0.0.zip'
    if archive.resolve() != stored_archive.resolve():
        shutil.copyfile(archive, stored_archive)
    files = [source / name for name in ['Warhorse_Lite.fbx', 'README.md', 'LICENSE.txt']]
    files += sorted(textures.glob('*'))
    receipt = {
        'source': 'https://literock-studios.itch.io/warhorse-lite',
        'credit': 'Warhorse by Literock Studios',
        'archive_sha256': hashlib.sha256(stored_archive.read_bytes()).hexdigest(),
        'files': {str(path.relative_to(root)): hashlib.sha256(path.read_bytes()).hexdigest()
                  for path in files if path.is_file() and path.suffix != '.meta'},
    }
    (root / 'installation.json').write_text(json.dumps(receipt, indent=2) + '\n')
    print('Installed original model, license and textures in', root)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', type=Path)
    parser.add_argument('--project', type=Path, default=Path(__file__).resolve().parents[3])
    arguments = parser.parse_args()
    install(arguments.archive, arguments.project)
