"""Make explicit review bindings from Unity's measured FBX intake."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Builds/AssetResearch146/UnityAudit'
ASSETS = 'Assets/Review146/'


def texture(prop, path, *, normal=False, linear=False):
    return {'property': prop, 'assetPath': ASSETS + path,
            'normalMap': normal, 'linear': linear}


def material(key, folder, albedo, normal=None, packed=None, *, color=(1, 1, 1, 1), metallic=0, smoothness=.2):
    textures = [texture('_BaseMap', folder + albedo)]
    keywords = []
    if normal:
        textures.append(texture('_BumpMap', folder + normal, normal=True))
        keywords.append('_NORMALMAP')
    if packed:
        textures.append(texture('_MetallicGlossMap', folder + packed, linear=True))
        keywords.append('_METALLICSPECGLOSSMAP')
        metallic, smoothness = 1, 1
    floats = {'_BumpScale': .55, '_Metallic': metallic, '_Smoothness': smoothness,
              '_SmoothnessTextureChannel': 0, '_Surface': 0, '_Cull': 2, '_AlphaClip': 0}
    return {'key': key, 'shader': 'Universal Render Pipeline/Lit', 'textures': textures,
            'floats': [{'property': k, 'value': v} for k, v in floats.items()],
            'colors': [{'property': '_BaseColor', 'value': dict(zip(('r', 'g', 'b', 'a'), color))}],
            'keywords': keywords}


def main():
    intake = json.loads((OUT / 'intake.json').read_text())
    assert intake['schema'] == 'janissary146-intake-v1'
    slots = []
    for model in intake['models']:
        for renderer in model['renderers']:
            for source in renderer['slots']:
                slot = {k: source[k] for k in ('model', 'rendererPath', 'slot', 'sourceMaterialName')}
                name = source['sourceMaterialName'].lower()
                if model['model'] == 'weapon':
                    assert name in ('miquelet146_walnut', 'miquelet146_iron', 'miquelet146_flint'), name
                    binding = material(source['sourceMaterialName'], 'Weapon/Textures/', 'MiqueletAlbedo.png',
                                       'MiqueletNormal.png', 'MiqueletMetallicSmoothness.png')
                elif name == 'janissary146 clothingatlas':
                    binding = material('Clothing146', 'Character/Textures/', 'Janissary146_Albedo.png',
                                       'Janissary146_Normal.png', 'Janissary146_MetalSmooth.png')
                elif 'felt' in name:
                    binding = material('Felt146', 'Character/Textures/', 'Bork145Albedo.png',
                                       'Bork145Normal.png', 'Bork146MetalSmooth.png')
                elif 'brass' in name:
                    binding = material('Brass146', 'Character/Textures/', 'White146.png',
                                       color=(.42, .25, .07, 1), metallic=.8, smoothness=.62)
                else:
                    existing = {'head_10': 'Head_10', 'hands_10': 'Hands_10', 'eyeball1_10': 'Eyeball1_10'}
                    assert name in existing, 'Unmapped character material: ' + name
                    binding = {'existingMaterial': 'Assets/Review141/Materials/' + existing[name] + '.mat'}
                slots.append(dict(slot, **binding))
    weapon_model = next(m for m in intake['models'] if m['model'] == 'weapon')
    assert not weapon_model['missingMarkerNames'], weapon_model['missingMarkerNames']
    paths = {m['name']: m['path'] for m in weapon_model['markers']}
    weapon = {'deriveFromMarkers': True, 'markerTolerance': .002}
    for field, name, point in [('grip', 'GripRight', (0, 0, 0)),
                               ('support', 'SupportLeft', (0, .012, .28)),
                               ('muzzle', 'Muzzle', (0, .055, 1.18)),
                               ('butt', 'Butt', (0, -.075, -.32))]:
        weapon[field + 'Marker'] = paths[name]
        weapon[field] = dict(zip(('x', 'y', 'z'), point))
    result = {'outputDirectory': str(OUT), 'stripConstantDonorMeshCurves': True,
              'weapon': weapon, 'materials': slots}
    target = OUT / 'manifest.json'
    target.write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps({'manifest': str(target), 'materialSlots': len(slots)}))


if __name__ == '__main__':
    main()
