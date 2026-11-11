"""Stage worker art in the existing warm review project; never copy Library."""
import argparse, hashlib, importlib.util, json, shutil
from pathlib import Path

ROOT=Path(__file__).resolve().parents[3]
SOURCE=ROOT/'SourceAssets/CharacterImportReview/149'
OUT=ROOT/'Builds/AssetResearch149'
PROJECT=ROOT/'Builds/Tests/native-smoke-134-assets-nfm06274/project'
DEST=PROJECT/'Assets/Review149'
WEAPON='Assets/Review148/Weapon/FrenchMusket148.fbx'

def stage():
    assert (PROJECT/'Library').is_dir(), 'Existing warm project is required'
    records=[]
    def copy(src,relative):
        target=DEST/relative;target.parent.mkdir(parents=True,exist_ok=True)
        digest=hashlib.sha256(src.read_bytes()).hexdigest()
        if not target.exists() or hashlib.sha256(target.read_bytes()).hexdigest()!=digest:shutil.copy2(src,target)
        assert hashlib.sha256(target.read_bytes()).hexdigest()==digest
        records.append({'source':str(src.relative_to(ROOT)),'target':str(target.relative_to(PROJECT)),'sha256':digest,'bytes':src.stat().st_size})
    copy(OUT/'Character/Coureur149.fbx','Character/Coureur149.fbx')
    for name in ['Albedo','Normal','MetalSmooth']:
        copy(OUT/'Character/Textures'/('Coureur149_'+name+'.png'),'Character/Textures/Coureur149_'+name+'.png')
        copy(OUT/'Tools'/('WorkerTools149_'+name+'.png'),'Tools/Textures/WorkerTools149_'+name+'.png')
    copy(OUT/'Tools/WorkerTools149.fbx','Tools/WorkerTools149.fbx')
    assert (PROJECT/WEAPON).is_file(),'Reuse the accepted French musket'
    for p in (ROOT/'SourceAssets/CharacterImportReview/146/unity').glob('*.cs'):
        text=p.read_text().replace('Review146','Review149').replace('Janissary146','Coureur149')
        text=text.replace('JANISSARY146','COUREUR149').replace('janissary146','coureur149')
        text=text.replace('Miquelet146','FrenchMusket148').replace('Miquelet axis correction','French musket axis correction')
        text=text.replace('Assets/Review149/Weapon/FrenchMusket148.fbx',WEAPON)
        text=text.replace('Root + "/Weapon/FrenchMusket148.fbx"','"'+WEAPON+'"')
        target=DEST/'Editor'/p.name.replace('Janissary146','Coureur149')
        target.parent.mkdir(parents=True,exist_ok=True);target.write_text(text)
    for p in SOURCE.glob('*.cs'):copy(p,'Editor/'+p.name)
    for p in (SOURCE/'native').glob('*.cs'):copy(p,('Editor/' if p.name.startswith('Build') else 'Native/')+p.name)
    (OUT/'art-staging.json').write_text(json.dumps(records,indent=2)+'\n')
    print('Worker art staged',len(records),'files')

def manifest():
    spec=importlib.util.spec_from_file_location('bindings146',ROOT/'SourceAssets/CharacterImportReview/146/write_review_manifest146.py')
    helpers=importlib.util.module_from_spec(spec);spec.loader.exec_module(helpers);helpers.ASSETS='Assets/Review149/'
    audit=OUT/'UnityAudit';intake=json.loads((audit/'intake.json').read_text())
    assert intake['schema']=='coureur149-intake-v1'
    slots=[]
    for model in intake['models']:
        for renderer in model['renderers']:
            for source in renderer['slots']:
                name=source['sourceMaterialName'];slot={k:source[k] for k in ['model','rendererPath','slot','sourceMaterialName']}
                if model['model']=='weapon':
                    assert name in ['FrenchMusket148_DarkWood','FrenchMusket148_Iron','FrenchMusket148_Flint']
                    binding={'existingMaterial':'Assets/Review148/Materials/'+name+'.mat'}
                elif name=='Coureur149 ClothingAtlas':
                    binding=helpers.material('Clothing149','Character/Textures/','Coureur149_Albedo.png','Coureur149_Normal.png','Coureur149_MetalSmooth.png')
                else:
                    assert name in ['Head_10','Hands_10','Eyeball1_10'],name
                    binding={'existingMaterial':'Assets/Review141/Materials/'+name+'.mat'}
                slots.append(dict(slot,**binding))
    model=next(m for m in intake['models'] if m['model']=='weapon');assert not model['missingMarkerNames']
    paths={m['name']:m['path'] for m in model['markers']}
    weapon={'deriveFromMarkers':True,'markerTolerance':.002}
    for field,name,point in [('grip','GripRight',(0,0,0)),('support','SupportLeft',(0,.010,.280)),('muzzle','Muzzle',(0,.055,1.240)),('butt','Butt',(0,-.069,-.350))]:
        weapon[field+'Marker']=paths[name];weapon[field]=dict(zip(('x','y','z'),point))
    value={'outputDirectory':str(audit),'stripConstantDonorMeshCurves':True,'weapon':weapon,'materials':slots}
    (audit/'manifest.json').write_text(json.dumps(value,indent=2)+'\n');print('Measured material bindings',len(slots))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=['stage','manifest'])
    stage() if parser.parse_args().action=='stage' else manifest()
