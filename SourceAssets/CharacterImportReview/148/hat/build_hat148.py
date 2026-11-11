"""Original authoring of a c.1750 French tricorn; run Blender 5.2 -b -t 2 --python this.py."""
import bpy,math,json,hashlib,bmesh
import numpy as np
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[4]
OUT=ROOT/'Builds/AssetResearch148/Hat'; OUT.mkdir(parents=True,exist_ok=True)
TEX=OUT/'textures'; TEX.mkdir(exist_ok=True)
SRC=ROOT/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
source_hash=hashlib.sha256(SRC.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(SRC))
scene=bpy.context.scene
scene.render.threads_mode='FIXED'; scene.render.threads=2
head=bpy.data.objects['Head_1']; rig=bpy.data.objects['root']; head_bone=rig.matrix_world@rig.pose.bones['head'].matrix
for o in bpy.data.objects:
 if o.type=='MESH' and o.name not in ['Head_1','Eyeball1_1']: o.hide_render=True; o.hide_set(True)
# Dedicated collection: the asset is the sole mesh exported; reference head remains read-only.
asset=bpy.data.collections.new('FrenchTricorn148_Asset'); scene.collection.children.link(asset)
verts=[]; faces=[]; uvs=[]; labels=[]; N=72; BASE=1.852; CY=.0205

def add_ring(coords):
 ids=[]
 for c in coords: ids.append(len(verts)); verts.append(c)
 return ids

def quad(a,b,c,d,uv,label):
 faces.append((a,b,c,d)); uvs.append(uv); labels.append(label)

def strip(rings,rect,label,reverse=False):
 u0,u1,v0,v1=rect; count=len(rings)-1
 for j in range(count):
  for i in range(N):
   k=(i+1)%N; aa=u0+(u1-u0)*i/N; bb=u0+(u1-u0)*(i+1)/N; cc=v0+(v1-v0)*j/count; dd=v0+(v1-v0)*(j+1)/count
   seq=[rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]]; uv=[(aa,cc),(bb,cc),(bb,dd),(aa,dd)]
   if reverse: seq.reverse(); uv.reverse()
   faces.append(tuple(seq)); uvs.append(uv); labels.append(label)

def tri_cap(ring,z,rect,label,flip=False):
 c=len(verts); verts.append((.0008,CY,z)); u0,u1,v0,v1=rect
 for i in range(N):
  k=(i+1)%N; seq=[ring[i],ring[k],c]; uv=[(u0+(u1-u0)*i/N,v0),(u0+(u1-u0)*(i+1)/N,v0),((u0+u1)/2,v1)]
  if flip: seq.reverse(); uv.reverse()
  faces.append(seq); uvs.append(uv); labels.append(label)

def theta(i): return 2*math.pi*i/N

def brim(t,a,bottom=False):
 # A physical sweep of a wide felt brim: corners stay out, three sides curl up.
 peak=(.5-.5*math.cos(3*a))**.88
 beta=.10+2.55*peak+.055*math.sin(a+.4)*peak
 w=.108+.015*peak+.003*math.sin(2*a+.7)
 d=w*math.sin(beta*t)/beta
 dz=w*(1-math.cos(beta*t))/beta
 rx=.096+d; ry=.117+d
 wave=(.0015*math.sin(5*a+.5)+.0009*math.sin(11*a))*(t**1.7)
 # One modest front-right kink and uneven rim keep the folds handmade.
 dz+=wave+.0022*math.sin(a-.7)*t
 return (.0008+rx*math.sin(a),CY-ry*math.cos(a),BASE+dz-(.0032 if bottom else 0))

bt=[add_ring([brim(t,theta(i)) for i in range(N)]) for t in np.linspace(0,1,7)]
bb=[add_ring([brim(t,theta(i),True) for i in range(N)]) for t in np.linspace(0,1,7)]
strip(bt,(.025,.975,.405,.665),'brim_outer')
strip(bb,(.025,.975,.105,.365),'brim_under',True)
strip([bt[-1],bb[-1]],(.025,.975,.377,.391),'felt_cut_edge')
# Rounded shallow crown grows out of the same opening, with no cylinder intersection.
cr=[bt[0]]
for scale,z in [(1.005,1.870),(.965,1.897),(.82,1.925),(.52,1.941),(.20,1.947)]:
 cr.append(add_ring([(.0008+.096*scale*math.sin(theta(i)),CY-.117*scale*math.cos(theta(i)),z+.0013*math.sin(theta(i)+.7)*scale) for i in range(N)]))
strip(cr,(.025,.975,.705,.852),'crown',True)
tri_cap(cr[-1],1.948,(.025,.975,.854,.864),'crown_top',True)
# Continuous dark interior shell seals the crown; thickness remains visible from below.
inn=[bb[0]]
for scale,z in [(.90,1.867),(.65,1.895),(.28,1.912)]:
 inn.append(add_ring([(.0008+.096*scale*math.sin(theta(i)),CY-.117*scale*math.cos(theta(i)),z) for i in range(N)]))
strip(inn,(.025,.975,.89,.967),'lining')
tri_cap(inn[-1],1.918,(.025,.975,.970,.984),'lining_top')
# Pale gold binding follows the entire rolling outer edge as a narrow woven welt.
trimrings=[]
for i in range(N):
 a=theta(i); p=Vector(brim(1,a)); before=Vector(brim(1,theta(i-1))); after=Vector(brim(1,theta(i+1)))
 tangent=(after-before).normalized(); radial=Vector((math.sin(a),-math.cos(a),0))
 side=(radial-tangent*radial.dot(tangent)).normalized(); up=tangent.cross(side).normalized()
 # Five sides soften the binding without making it read as a metal pipe.
 trimrings.append(add_ring([tuple(p+side*(.0021*math.cos(2*math.pi*j/5))+up*(.0019*math.sin(2*math.pi*j/5))) for j in range(5)]))
for i in range(N):
 k=(i+1)%N
 for j in range(5):
  l=(j+1)%5
  quad(trimrings[i][j],trimrings[k][j],trimrings[k][l],trimrings[i][l],[(.025+.95*i/N,.016+.06*j/5),(.025+.95*(i+1)/N,.016+.06*j/5),(.025+.95*(i+1)/N,.016+.06*(j+1)/5),(.025+.95*i/N,.016+.06*(j+1)/5)],'gold_binding')
mesh=bpy.data.meshes.new('FrenchTricorn148_ContinuousFeltMesh'); mesh.from_pydata(verts,[],faces); mesh.update()
hat=bpy.data.objects.new('FrenchTricorn148',mesh); asset.objects.link(hat)
uv=mesh.uv_layers.new(name='HatUV148')
for poly,coords in zip(mesh.polygons,uvs):
 for li,co in zip(poly.loop_indices,coords): uv.data[li].uv=co
# Orient normals consistently without altering the source mesh or its transforms.
bm=bmesh.new(); bm.from_mesh(mesh); bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces)); bm.to_mesh(mesh); bm.free()
for p in mesh.polygons: p.use_smooth=True
mesh.set_sharp_from_angle(angle=math.radians(45))
hat['authoring']='Original procedural mesh; NYPL plates consulted as shape references only'
hat['binding']='World-space metres, identity transform; preserve world transform when attaching to root/head'
hat['uv_contract']='HatUV148, one 2K atlas. MetallicSmoothness R=metallic A=smoothness; G/B=0'
hat['reference_shape']='Flandre Fusilier en 1750; low felt crown, three genuinely swept upturned brim sectors'
# Original felt textures. All maps generated from deterministic mathematical noise, no image references.
S=2048; rng=np.random.default_rng(148)
x=np.arange(S,dtype=np.float32)[None,:]/S; y=np.arange(S,dtype=np.float32)[:,None]/S
n=rng.random((S,S),dtype=np.float32)-.5
soft=n.copy()
for k in [1,2,4,8,16]: soft=(soft+np.roll(soft,k,0)+np.roll(soft,-k,0)+np.roll(soft,k,1)+np.roll(soft,-k,1))/5
fuzz=(n*.45 + np.sin(x*S*.89+y*S*1.23)*.025 + soft*2)
base=np.zeros((S,S,4),dtype=np.float32); base[:,:,:3]=np.array([.055,.062,.058])[None,None,:]+fuzz[:,:,None]*.015; base[:,:,3]=1
# Low crown band dyed a little darker, never a separate cylinder.
band=(y>=.705)&(y<.733)
base[:,:,:3]=np.where(band[:,:,None],base[:,:,:3]*.67,base[:,:,:3])
lining=y>.875; base[:,:,:3]=np.where(lining[:,:,None],base[:,:,:3]*.59,base[:,:,:3])
gold=y<.089
braid=.5+.5*np.sin(x*S*.37+y*S*.81)*np.sin(x*S*.37-y*S*.81)
goldrgb=np.array([.35,.255,.115])[None,None,:]+(braid[:,:,None]-.5)*.035+fuzz[:,:,None]*.014
base[:,:,:3]=np.where(gold[:,:,None],goldrgb,base[:,:,:3])
# Tangent space micro-normal, small enough to read as felt rather than pebbled rubber.
h=fuzz*.06+soft*.07; h=np.where(gold,braid*.03,h)
dx=np.roll(h,-1,1)-np.roll(h,1,1); dy=np.roll(h,-1,0)-np.roll(h,1,0)
nor=np.zeros((S,S,4),dtype=np.float32); nor[:,:,0]=.5-dx; nor[:,:,1]=.5-dy; nor[:,:,2]=np.sqrt(np.clip(1-(dx*2)**2-(dy*2)**2,0,1))*.5+.5; nor[:,:,3]=1
ms=np.zeros((S,S,4),dtype=np.float32); ms[:,:,0]=np.where(gold,.045,0); ms[:,:,3]=np.where(gold,.36+soft*.07,.07+soft*.035)

def save_map(name,arr,noncolor=False):
 im=bpy.data.images.new(name,width=S,height=S,alpha=True); im.alpha_mode='CHANNEL_PACKED'
 if noncolor: im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(np.clip(arr,0,1).ravel()); im.file_format='PNG'; im.filepath_raw=str(TEX/(name+'.png')); im.save()
 # 1K optional import variants, generated through the same deterministic source.
 im1=bpy.data.images.new(name+'_1K',width=S//2,height=S//2,alpha=True); im1.alpha_mode='CHANNEL_PACKED'
 if noncolor: im1.colorspace_settings.name='Non-Color'
 down=(arr[0::2,0::2]+arr[1::2,0::2]+arr[0::2,1::2]+arr[1::2,1::2])*.25
 im1.pixels.foreach_set(np.clip(down,0,1).ravel()); im1.file_format='PNG'; im1.filepath_raw=str(TEX/(name+'_1K.png')); im1.save(); bpy.data.images.remove(im1)
 return im
base_im=save_map('FrenchTricorn148_BaseColor',base)
nor_im=save_map('FrenchTricorn148_Normal',nor,True)
ms_im=save_map('FrenchTricorn148_MetallicSmoothness',ms,True)
mat=bpy.data.materials.new('FrenchTricorn148_FeltAndBinding'); mat.use_nodes=True; nt=mat.node_tree; bs=nt.nodes.get('Principled BSDF')
for i,(im,label) in enumerate([(base_im,'BaseColor'),(nor_im,'Tangent Normal'),(ms_im,'R Metallic, A Smoothness')]):
 node=nt.nodes.new('ShaderNodeTexImage'); node.image=im; node.label=label; node.location=(-650,240-i*260)
 if i==0: nt.links.new(node.outputs['Color'],bs.inputs['Base Color'])
 if i==1:
  nm=nt.nodes.new('ShaderNodeNormalMap'); nm.uv_map='HatUV148'; nm.location=(-350,-100); nm.inputs['Strength'].default_value=.65; nt.links.new(node.outputs['Color'],nm.inputs['Color']); nt.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
 if i==2:
  sep=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(node.outputs['Color'],sep.inputs[0]); nt.links.new(sep.outputs['Red'],bs.inputs['Metallic'])
  sub=nt.nodes.new('ShaderNodeMath'); sub.operation='SUBTRACT'; sub.inputs[0].default_value=1; nt.links.new(node.outputs['Alpha'],sub.inputs[1]); nt.links.new(sub.outputs[0],bs.inputs['Roughness'])
bs.inputs['Specular IOR Level'].default_value=.015; bs.inputs['Roughness'].default_value=.93
bs.inputs['Sheen Weight'].default_value=.015; bs.inputs['Sheen Roughness'].default_value=.9
mesh.materials.append(mat)
# Save asset alone, retaining clean world coordinates and one editable mesh.
bpy.ops.object.select_all(action='DESELECT'); hat.select_set(True); bpy.context.view_layer.objects.active=hat
blend=OUT/'FrenchTricorn148.blend'
# Final standalone scene saved after review; avoid Blender 5.2 partial Scene writer crash.
bpy.ops.export_scene.fbx(filepath=str(OUT/'FrenchTricorn148.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False,mesh_smooth_type='FACE',use_tspace=True,bake_anim=False,path_mode='RELATIVE')
# Reference head is retained only in a separate, local review scene.
scene.render.engine='CYCLES'; scene.cycles.device='CPU'; scene.cycles.samples=32; scene.cycles.use_denoising=True
scene.render.resolution_x=960; scene.render.resolution_y=1080; scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'; scene.view_settings.view_transform='AgX'
world=bpy.data.worlds.new('Hat148 Review World'); scene.world=world; world.use_nodes=True; world.node_tree.nodes['Background'].inputs[0].default_value=(.19,.22,.26,1); world.node_tree.nodes['Background'].inputs[1].default_value=.35
# Portable reference paths in review scene.
for im in bpy.data.images:
 if im.source=='FILE' and im.filepath: im.filepath=bpy.path.abspath(im.filepath)
for o in list(bpy.data.objects):
 if o.type in {'LIGHT','CAMERA'}: bpy.data.objects.remove(o,do_unlink=True)

def area(name,loc,power,size):
 d=bpy.data.lights.new(name,'AREA'); d.energy=power; d.shape='DISK'; d.size=size; ob=bpy.data.objects.new(name,d); scene.collection.objects.link(ob); ob.location=loc; ob.rotation_euler=(Vector((0,0,1.84))-ob.location).to_track_quat('-Z','Y').to_euler()
area('Key',(1.1,-1.0,2.8),100,1.0); area('Fill',(-1,-.4,2.1),65,1.2); area('Rim',(.2,1.2,2.4),110,.8)
cam_data=bpy.data.cameras.new('Hat148 Review Camera'); cam=bpy.data.objects.new('Hat148 Review Camera',cam_data); scene.collection.objects.link(cam); scene.camera=cam; cam_data.type='ORTHO'; cam_data.ortho_scale=.58
for name,loc in [('front',(0,-1.4,1.91)),('side',(1.4,0,1.91)),('back',(0,1.4,1.91))]:
 cam.location=loc; cam.rotation_euler=(Vector((0,.015,1.79))-cam.location).to_track_quat('-Z','Y').to_euler(); scene.render.filepath=str(OUT/('FrenchTricorn148_'+name+'.png')); bpy.ops.render.render(write_still=True)
# Save a hat-on-reference scene solely in research output.
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'FrenchTricorn148_OnHeadReview.blend'))
mesh.calc_loop_triangles(); coords=[hat.matrix_world@v.co for v in mesh.vertices]
bm=bmesh.new(); bm.from_mesh(mesh); nonman=[e.index for e in bm.edges if not e.is_manifold]; bm.free()
audit={'status':'AUTHORED','sourceBase':str(SRC.relative_to(ROOT)),'sourceSha256Before':source_hash,'sourceSha256After':hashlib.sha256(SRC.read_bytes()).hexdigest(),'sourceUnchanged':source_hash==hashlib.sha256(SRC.read_bytes()).hexdigest(),'headBone':'root/head','headBoneWorldMatrix':[list(r) for r in head_bone],'worldAxes':'X right, -Y forward, Z up, metres','hatTransform':[list(r) for r in hat.matrix_world],'hatWorldBounds':[[min(v[i] for v in coords) for i in range(3)],[max(v[i] for v in coords) for i in range(3)]],'vertices':len(mesh.vertices),'triangles':len(mesh.loop_triangles),'nonManifoldEdges':len(nonman),'uvLayers':[u.name for u in mesh.uv_layers],'materialSlots':[m.name for m in mesh.materials],'textureChannels':'BaseColor sRGB; Normal tangent-space +Y Non-Color; MetallicSmoothness R metallic, A smoothness, G/B zero Non-Color','textureSizes':[2048,1024],'geometry':'One original continuous outer crown and rolled brim with underside, inner lining and narrow separately connected closed binding component. No open boundary edges.','braid':'Not added; head original geometry untouched','attachment':'Keep world matrix when adding 100% head vertex weights/armature modifier. Bone matrix contains source 0.01 rig scale; do not copy bone matrix directly onto the hat.','references':['NYPL 1236028 Flandre Fusilier en 1750','NYPL 1236029 Touraine Soldat en 1750'],'referenceImagesUsedAsTextures':False}
(OUT/'authoring-audit.json').write_text(json.dumps(audit,indent=2))
# Remove review references from the clean editable deliverable only.
scene.camera=None
for ob in list(bpy.data.objects):
 if ob!=hat: bpy.data.objects.remove(ob,do_unlink=True)
for col in list(bpy.data.collections):
 if col!=asset: bpy.data.collections.remove(col)
scene.name='FrenchTricorn148_AssetScene'
bpy.data.orphans_purge(do_recursive=True)
for im in bpy.data.images:
 if im.source=='FILE': im.filepath=bpy.path.relpath(im.filepath,start=str(OUT))
bpy.ops.wm.save_as_mainfile(filepath=str(blend))
print('HAT148_AUTHORING',json.dumps(audit))
