"""Copy unchanged author maps, initialize stable Unity metadata/materials.
ImportConifers144.Run is the authoritative Unity importer/readback step.
"""
from pathlib import Path
import uuid,re,shutil,json,hashlib
ROOT=Path(__file__).resolve().parents[2];SOURCE=ROOT/'Builds/AssetResearch144/Pine/Source/textures';DEST=ROOT/'Assets/Frontier/Resources/Environment144';REF=ROOT/'Assets/Frontier/Resources/Environment142'
def guid(p):
 meta=Path(str(p)+'.meta')
 if meta.exists():return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
 return uuid.uuid5(uuid.NAMESPACE_URL,'frontier/Environment144/'+p.name).hex
def meta(p,template):
 if Path(str(p)+'.meta').exists():return
 content=re.sub(r'^guid: .*','guid: '+guid(p),template,flags=re.M);Path(str(p)+'.meta').write_text(content)
records=[]
for prefix,src in [('Needle','twigs'),('Wood','branches')]:
 for kind,suffix in [('Albedo','diff'),('Normal','nor_gl'),('Roughness','rough')]+([('Coverage','alpha')] if prefix=='Needle' else []):
  source=SOURCE/f'fir_sapling_medium_{src}_{suffix}_1k.png';dest=DEST/(prefix+kind+'.png');shutil.copyfile(source,dest)
  template=(REF/('Branch'+('Roughness' if kind=='Coverage' else kind)+'.png.meta')).read_text()
  template=re.sub(r'  isReadable: \d+', '  isReadable: '+('1' if prefix=='Needle' and kind in ('Albedo','Coverage') else '0'),template)
  if prefix=='Needle':
   template=re.sub(r'    wrap([UVW]): \d+',r'    wrap\1: 1',template)
   if kind=='Albedo':template=re.sub(r'  alphaIsTransparency: \d+','  alphaIsTransparency: 1',template)
  meta(dest,template)
  records.append({'runtime':str(dest.relative_to(ROOT)),'source':str(source.relative_to(ROOT)),'bytes':dest.stat().st_size,'sha256':hashlib.sha256(dest.read_bytes()).hexdigest(),'originalPixelsUnchanged':True})
meta(DEST/'FirSapling144.fbx',(REF/'TreeSmall02_142.fbx.meta').read_text())
shader_guid=guid(DEST/'Conifer144.shader')
for name,prefix,leaf in [('Needles','Needle',True),('Wood','Wood',False)]:
 mat=DEST/(name+'.mat');template=(REF/'Leaves.mat').read_text();template=template[:template.index('    m_TexEnvs:')]
 template=template.replace('m_Name: Leaves','m_Name: '+name);template=re.sub(r'm_Shader: .*','m_Shader: {fileID: 4800000, guid: '+shader_guid+', type: 3}',template)
 template=template.replace('m_DoubleSidedGI: 1','m_DoubleSidedGI: '+str(int(leaf))).replace('m_CustomRenderQueue: 2450','m_CustomRenderQueue: '+str(2450 if leaf else 2000))
 template+='    m_TexEnvs:\n'
 for prop,kind in [('_BaseMap','Albedo'),('_BumpMap','Normal'),('_RoughnessMap','Roughness'),('_CoverageMap','Coverage')]:
  ref='{fileID: 2800000, guid: '+guid(DEST/(prefix+kind+'.png'))+', type: 3}' if kind!='Coverage' or leaf else '{fileID: 0}'
  template+=f'    - {prop}:\n        m_Texture: {ref}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n'
 template+='    m_Ints: []\n    m_Floats:\n'
 floats={'_BumpScale':1,'_Cull':0 if leaf else 2,'_Cutoff':.35 if leaf else 0,'_Hue':.5,'_IOR':1.45,'_Roughness':.8,'_Saturation':1,'_SpecularLevel':.02238806 if leaf else .02338308,'_Translucency':.25 if leaf else 0,'_UseRoughnessMap':1,'_UseCoverageMap':int(leaf),'_Value':1}
 for prop,value in floats.items():template+=f'    - {prop}: {value}\n'
 template+='    m_Colors: []\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n';mat.write_text(template)
 meta(mat,'fileFormatVersion: 2\nguid: ignored\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
(ROOT/'Builds/AssetResearch144/Pine/runtime-map-bindings.json').write_text(json.dumps(records,indent=2)+'\n')
print('CONIFER144_SOURCE_MAPS_INSTALLED',sum(r['bytes'] for r in records))
