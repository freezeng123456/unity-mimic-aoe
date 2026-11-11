"""Reuse the warm Unity project and the accepted 146 importer for French early infantry."""
import argparse
import hashlib
import importlib.util
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / 'SourceAssets/CharacterImportReview/148'
RESEARCH = ROOT / 'Builds/AssetResearch148'
PROJECT = ROOT / 'Builds/Tests/native-smoke-134-assets-nfm06274/project'
DEST = PROJECT / 'Assets/Review148'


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
        entries.append({'source': str(source.relative_to(ROOT)), 'target': str(target.relative_to(PROJECT)), 'bytes': target.stat().st_size, 'sha256': digest})
    copy(RESEARCH / 'Character/FrenchEarly148.fbx', 'Character/FrenchEarly148.fbx')
    for name in ('FrenchEarly148_Albedo.png', 'FrenchEarly148_Normal.png', 'FrenchEarly148_MetalSmooth.png'):
        copy(RESEARCH / 'Character/Textures' / name, 'Character/Textures/' + name)
    for suffix in ('BaseColor', 'Normal', 'MetallicSmoothness'):
        name = 'FrenchTricorn148_' + suffix + '_1K.png'
        copy(RESEARCH / 'Hat/textures' / name, 'Character/Textures/' + name)
    copy(RESEARCH / 'Musket/FrenchMusket148.fbx', 'Weapon/FrenchMusket148.fbx')
    for suffix in ('Albedo', 'Normal', 'MetalSmooth'):
        name = 'FrenchMusket148' + suffix + '.png'
        copy(RESEARCH / 'Musket' / name, 'Weapon/Textures/' + name)
    for source in sorted((ROOT / 'SourceAssets/CharacterImportReview/146/unity').glob('*.cs')):
        text = source.read_text().replace('Review146', 'Review148').replace('Janissary146', 'FrenchEarly148')
        text = text.replace('JANISSARY146', 'FRENCH_EARLY148').replace('janissary146', 'french-early148')
        text = text.replace('Miquelet146', 'FrenchMusket148').replace('Miquelet axis correction', 'French musket axis correction')
        path = DEST / 'Editor' / source.name.replace('Janissary146', 'FrenchEarly148')
        path.parent.mkdir(parents=True, exist_ok=True); path.write_text(text)
        entries.append({'source': str(source.relative_to(ROOT)), 'target': str(path.relative_to(PROJECT)), 'bytes': path.stat().st_size, 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})
    for source in sorted((SOURCE / 'native').glob('*.cs')):
        copy(source, ('Editor/' if source.name.startswith('Build') else 'Native/') + source.name)
    for name in ('InstallFrenchEarly148.cs', 'PrepareNative148.cs'):
        copy(SOURCE / name, 'Editor/' + name)
    (RESEARCH / 'staging.json').write_text(json.dumps({'files': entries}, indent=2) + '\n')
    print(json.dumps({'stagedFiles': len(entries), 'bytes': sum(e['bytes'] for e in entries)}))


def manifest():
    spec = importlib.util.spec_from_file_location('bindings146', ROOT / 'SourceAssets/CharacterImportReview/146/write_review_manifest146.py')
    helpers = importlib.util.module_from_spec(spec); spec.loader.exec_module(helpers)
    helpers.ASSETS = 'Assets/Review148/'
    audit = RESEARCH / 'UnityAudit'
    intake = json.loads((audit / 'intake.json').read_text())
    assert intake['schema'] == 'french-early148-intake-v1'
    slots = []
    for model in intake['models']:
        for renderer in model['renderers']:
            for source in renderer['slots']:
                slot = {k: source[k] for k in ('model', 'rendererPath', 'slot', 'sourceMaterialName')}
                name = source['sourceMaterialName']
                if model['model'] == 'weapon':
                    assert name in ('FrenchMusket148_DarkWood', 'FrenchMusket148_Iron', 'FrenchMusket148_Flint'), name
                    binding = helpers.material(name, 'Weapon/Textures/', 'FrenchMusket148Albedo.png', 'FrenchMusket148Normal.png', 'FrenchMusket148MetalSmooth.png')
                elif name == 'FrenchEarly148 ClothingAtlas':
                    binding = helpers.material('Clothing148', 'Character/Textures/', 'FrenchEarly148_Albedo.png', 'FrenchEarly148_Normal.png', 'FrenchEarly148_MetalSmooth.png')
                elif name == 'FrenchTricorn148_FeltAndBinding':
                    binding = helpers.material('Tricorn148', 'Character/Textures/', 'FrenchTricorn148_BaseColor_1K.png', 'FrenchTricorn148_Normal_1K.png', 'FrenchTricorn148_MetallicSmoothness_1K.png')
                else:
                    assert name in ('Head_10', 'Hands_10', 'Eyeball1_10'), name
                    binding = {'existingMaterial': 'Assets/Review141/Materials/' + name + '.mat'}
                slots.append(dict(slot, **binding))
    weapon_model = next(m for m in intake['models'] if m['model'] == 'weapon')
    assert not weapon_model['missingMarkerNames']
    paths = {m['name']: m['path'] for m in weapon_model['markers']}
    weapon = {'deriveFromMarkers': True, 'markerTolerance': .002}
    for field, name, point in [('grip','GripRight',(0,0,0)), ('support','SupportLeft',(0,.010,.280)), ('muzzle','Muzzle',(0,.055,1.240)), ('butt','Butt',(0,-.069,-.350))]:
        weapon[field + 'Marker'] = paths[name]; weapon[field] = dict(zip(('x','y','z'), point))
    result = {'outputDirectory': str(audit), 'stripConstantDonorMeshCurves': True, 'weapon': weapon, 'materials': slots}
    (audit / 'manifest.json').write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({'materialSlots': len(slots), 'manifest': str(audit / 'manifest.json')}))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(); parser.add_argument('action', choices=['stage','manifest'])
    stage() if parser.parse_args().action == 'stage' else manifest()
