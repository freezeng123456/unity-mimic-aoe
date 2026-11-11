import bpy,numpy as np,json,hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];OUT=ROOT/'Builds/AssetResearch145/BarbarossaRepair';SRC=ROOT/'Builds/AssetResearch144/Barbarossa/original/source/model.glb'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(SRC));o=next(o for o in bpy.data.objects if o.type=='MESH');m=o.data
v=np.empty(len(m.vertices)*3,dtype=np.float64);m.vertices.foreach_get('co',v);v=v.reshape(-1,3);mx=np.asarray(o.matrix_world);v=v@mx[:3,:3].T+mx[:3,3]
f=np.empty(len(m.polygons)*3,dtype=np.int32);m.loops.foreach_get('vertex_index',f);f=f.reshape(-1,3);c=v[f].mean(axis=1)
uv=np.empty(len(m.loops)*2,dtype=np.float32);m.uv_layers.active.data.foreach_get('uv',uv);uv=uv.reshape(-1,3,2).mean(axis=1)
im=bpy.data.images['Image_0'];pix=np.empty(len(im.pixels),dtype=np.float32);im.pixels.foreach_get(pix);pix=pix.reshape(im.size[1],im.size[0],4)
colors=pix[np.clip((uv[:,1]*im.size[1]).astype(int),0,im.size[1]-1),np.clip((uv[:,0]*im.size[0]).astype(int),0,im.size[0]-1),:3]
r=[]
for p in ((.1,-.15,.235),(.14,-.15,.26),(.2,-.1,.28),(.24,-.08,.3),(.34,-.02,.34),(.35,.08,.4),(.25,.02,.55),(.15,-.13,.1),(.1,-.14,.2),(.16,-.22,.27),(.22,-.16,.3),(.33,-.06,.37),(.36,.05,.43),(.27,.03,.58)):
 ix=np.linalg.norm(c-np.array(p),axis=1).argmin();r.append({'query':p,'point':c[ix].tolist(),'color':colors[ix].tolist()})
roi=(c[:,0]>.06)&(c[:,0]<.26)&(c[:,1]<-.075)&(c[:,2]>.15)&(c[:,2]<.34)
for threshold in (.15,.25,.35,.45):
 skin=roi&(colors[:,0]>threshold)&(colors[:,1]>colors[:,0]*.48)&(colors[:,1]<colors[:,0]*.88)&(colors[:,2]>colors[:,1]*.45)
 ps=c[skin];r.append({'skinThreshold':threshold,'faces':len(ps),'bounds':[ps.min(0).tolist(),ps.max(0).tolist()] if len(ps) else None})
(OUT/'contact-region-probes.json').write_text(json.dumps(r,indent=2));print(json.dumps(r,indent=2))

roi=(c[:,0]>.07)&(c[:,0]<.245)&(c[:,1]<-.13)&(c[:,2]>.19)&(c[:,2]<.315)
sk=roi&(colors[:,0]>.45)&(colors[:,1]>colors[:,0]*.60)&(colors[:,1]<colors[:,0]*.90)
print('LOCAL_SKIN',len(c[sk]),c[sk].min(0),c[sk].max(0),np.median(c[sk],axis=0))
