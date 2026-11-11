"""Author Flandre 1750 garments on preserved donor face/hands/eyes and 67-bone rig.
No French 1870 garment geometry is loaded. Run Blender background with two threads.
"""
import bpy, bmesh, math, json, hashlib, importlib.util
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

P=Path(__file__).resolve().parents[4]
OUT=P/'Builds/AssetResearch148/Clothing';OUT.mkdir(parents=True,exist_ok=True)
BASE=P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
bpy.ops.wm.open_mainfile(filepath=str(BASE));bpy.context.preferences.filepaths.save_version=0
rig=bpy.data.objects['root'];original=[bpy.data.objects[n] for n in ['Head_1','Hands_1','Eyeball1_1']]
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.abspath(im.filepath)
def digest(o):
 return hashlib.sha256(repr(([tuple(v.co) for v in o.data.vertices],[(p.vertices[:],p.material_index,p.use_smooth) for p in o.data.polygons],[(u.name,[tuple(x.uv) for x in u.data]) for u in o.data.uv_layers],[(g.name,g.index) for g in o.vertex_groups],[[(g.group,g.weight) for g in v.groups] for v in o.data.vertices])).encode()).hexdigest()
original_hash={o.name:digest(o) for o in original}
def material(name,color,rough=.8,cloth=True):
 m=bpy.data.materials.new('FrenchEarly148_'+name);m.use_nodes=True;m.diffuse_color=(*color,1)
 n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough
 coord=n.new('ShaderNodeTexCoord');noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=14;noise.inputs['Detail'].default_value=2;l.new(coord.outputs['Generated'],noise.inputs['Vector'])
 mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.09;mix.inputs[1].default_value=(*color,1);l.new(noise.outputs['Fac'],mix.inputs[2]);l.new(mix.outputs[0],p.inputs['Base Color'])
 uv=n.new('ShaderNodeUVMap');uv.uv_map='GarmentUV';fine=n.new('ShaderNodeTexNoise');fine.inputs['Scale'].default_value=270 if cloth else 120;fine.inputs['Detail'].default_value=2;l.new(uv.outputs['UV'],fine.inputs['Vector'])
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.13 if cloth else .10;bump.inputs['Distance'].default_value=.0005;l.new(fine.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
 if cloth:p.inputs['Sheen Weight'].default_value=.08;p.inputs['Specular IOR Level'].default_value=.25
 return m
coatmat=material('GreyWhiteWool',(.48,.463,.399));lining=material('WarmLinenLining',(.41,.39,.325))
purple=material('FlandrePurpleCuffs',(.072,.027,.086));ivory=material('GaiterLinen',(.59,.566,.478));vestmat=material('WaistcoatLinen',(.59,.56,.46))
leather=material('BrownLeather',(.074,.036,.017),.6,False);darkleather=material('BlackShoeLeather',(.009,.011,.012),.52,False)
brass=material('SmallBrass',(.34,.245,.095),.4,False);brass.node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=.72
made=[]
def smoothstep(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def blend(a,b,t):return {k:a.get(k,0)*(1-t)+b.get(k,0)*t for k in a.keys()|b.keys()}
def legweight(p,side):
 z=p[2]
 if z>.94:return blend({f'thigh_{side}':1},{'pelvis':1},smoothstep(.94,1.115,z))
 if z>.58:return blend({f'calf_{side}':1},{f'thigh_{side}':1},smoothstep(.58,.72,z))
 if z<.23:return blend({f'foot_{side}':1},{f'calf_{side}':1},smoothstep(.13,.25,z))
 return {f'calf_{side}':1}
def bodyweight(p):
 x,y,z=p
 if z<1.10:return blend(legweight(p,'r'),legweight(p,'l'),smoothstep(-.045,.045,x))
 levels=[(1.10,'pelvis'),(1.23,'spine_01'),(1.37,'spine_02'),(1.51,'spine_03'),(1.65,'neck_01')]
 for (a,an),(b,bn) in zip(levels,levels[1:]):
  if z<=b:return {an:1-smoothstep(a,b,z),bn:smoothstep(a,b,z)}
 return {'neck_01':1}
def normalize(w):
 q=sorted([(k,v) for k,v in w.items() if v>1e-6],key=lambda q:q[1],reverse=True)[:4];s=sum(v for k,v in q);return {k:v/s for k,v in q}
def mesh(name,vs,fs,mat,ws=None,uvs=None,solid=0,face_mats=None):
 me=bpy.data.meshes.new('FrenchEarly148_'+name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(me.name,me);bpy.context.collection.objects.link(o)
 mats=mat if isinstance(mat,list) else [mat]
 for m in mats:me.materials.append(m)
 uv=me.uv_layers.new(name='GarmentUV')
 for j,p in enumerate(me.polygons):
  if face_mats:p.material_index=face_mats[j]
  for li in p.loop_indices:
   vi=me.loops[li].vertex_index;uv.data[li].uv=uvs[vi] if uvs else ((vs[vi][0]+.8)/1.6,vs[vi][2]/2)
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);loose=[v for v in bm.verts if not v.link_faces]
 bm.to_mesh(me);bm.free()
 for p in me.polygons:p.use_smooth=True
 for i,w in enumerate(ws or [bodyweight(v) for v in vs]):
  for bn,a in normalize(w).items():
   vg=o.vertex_groups.get(bn) or o.vertex_groups.new(name=bn);vg.add([i],a,'REPLACE')
 if solid:
  mod=o.modifiers.new('Cloth edge thickness','SOLIDIFY');mod.thickness=solid;mod.offset=-1;mod.use_even_offset=False
  bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
 arm=o.modifiers.new('Preserved67Skin','ARMATURE');arm.object=rig;o.parent=rig;o.matrix_parent_inverse=rig.matrix_world.inverted();made.append(o);return o

# Continuous tailored coat, open in front, with expanding skirts and inset back pleats.
rows=[(.695,.292,.202,.82),(.72,.290,.201,.78),(.78,.282,.198,.68),(.85,.269,.193,.56),(.93,.247,.181,.43),(1.01,.218,.168,.29),(1.085,.187,.149,.13),(1.13,.177,.139,.035),(1.18,.179,.140,.025),(1.23,.188,.146,.03),(1.29,.199,.150,.035),(1.36,.211,.151,.05),(1.43,.219,.145,.08),(1.50,.220,.131,.12),(1.57,.200,.108,.22),(1.61,.123,.084,.30),(1.638,.086,.077,.43)]
N=48;vs=[];fs=[];uvs=[];ws=[];fm=[]
for j,(z,rx,ry,gap) in enumerate(rows):
 for i in range(N+1):
  a=gap+(2*math.pi-2*gap)*i/N
  skirt=1-smoothstep(1.02,1.15,z)
  # Sewn skirt folds continue up to the fitted waist; back box pleat has two ridges.
  fold=skirt*(.009*math.cos(a*8)+.005*math.cos(a*14))
  rear=math.exp(-((a-math.pi)/.35)**2);fold+=skirt*rear*.016*math.cos((a-math.pi)*18)
  fold+=.006*math.sin(a*3+z*46)*math.sin(math.pi*smoothstep(1.15,1.58,z))
  x=(rx+fold)*math.sin(a);y=.036-(ry+fold*.7)*math.cos(a);zz=z+.004*math.cos(a*7)*skirt
  if j==14:zz-=.02*abs(math.sin(a))
  vs.append((x,y,zz));uvs.append((i/N,j/(len(rows)-1)));ws.append(bodyweight((x,y,zz)))
start,end=11,14;holes=[(9,15,'l'),(33,39,'r')]
for j in range(len(rows)-1):
 for i in range(N):
  if any(start<=j<end and lo<=i<hi for lo,hi,s in holes):continue
  a=j*(N+1)+i;b=a+N+1;fs.append((a,a+1,b+1,b));fm.append(0)
cuff_vertices=set()
for lo,hi,side in holes:
 boundary=[start*(N+1)+i for i in range(lo,hi+1)]+[j*(N+1)+hi for j in range(start+1,end+1)]+[end*(N+1)+i for i in range(hi-1,lo-1,-1)]+[j*(N+1)+lo for j in range(end-1,start,-1)]
 s=1 if side=='l' else -1;prev=boundary;count=len(prev)
 shoulder=Vector((s*.205,.065,1.51));wrist=Vector((s*.610,-.009,1.135));axis=(wrist-shoulder).normalized();u=Vector((0,-1,0));u=(u-axis*u.dot(axis)).normalized();v=axis.cross(u).normalized()
 angles=[math.atan2((Vector(vs[i])-shoulder).dot(v),(Vector(vs[i])-shoulder).dot(u)) for i in boundary]
 # Cuff folds back from the wrist, sharing the sleeve's terminal ring.
 courses=[(.12,.083,0),(.25,.087,0),(.39,.087,0),(.50,.086,0),(.61,.080,0),(.73,.072,0),(.85,.062,0),(.97,.053,0),(1.0,.055,0),(1.0,.070,1),(.95,.085,1),(.83,.104,1),(.70,.113,1),(.67,.108,1)]
 for t,radius,mi in courses:
  c=shoulder.lerp(wrist,t);c.y+=.017*math.sin(math.pi*t);cur=[]
  for h,a in enumerate(angles):
   rr=radius+(.004*math.sin(a*6+t*4)+.005*math.cos(t*34+a*2)*math.exp(-((t-.53)/.20)**2))*(1 if mi==0 else .6)
   p=c+u*(math.cos(a)*rr)+v*(math.sin(a)*rr);p.z-=.009*math.sin(math.pi*t)**2
   idx=len(vs);vs.append(tuple(p));uvs.append((h/count,.15+t*.7));cur.append(idx)
   w=blend({f'upperarm_{side}':1},{f'lowerarm_{side}':1},smoothstep(.32,.66,t))
   if mi:w={f'lowerarm_{side}':1};cuff_vertices.add(idx)
   ws.append(w)
  for h in range(count):fs.append((prev[h],prev[(h+1)%count],cur[(h+1)%count],cur[h]));fm.append(mi)
  prev=cur
 for idx in boundary:ws[idx]=blend(bodyweight(vs[idx]),{f'upperarm_{side}':1},.50)
coat=mesh('KneeCoat',vs,fs,[coatmat,purple,lining],ws,uvs,face_mats=fm)
# Numerical skin interpolation from already-created 146 garment, without its geometry.
with bpy.data.libraries.load(str(P/'Builds/AssetResearch146/Clothing/JanissaryClothed146.blend'),link=False) as (a,b):b.objects=['Janissary146_LongCoat']
ref=b.objects[0];ref.data.calc_loop_triangles();points=[ref.matrix_world@v.co for v in ref.data.vertices];tris=[tuple(t.vertices) for t in ref.data.loop_triangles];names={g.index:g.name for g in ref.vertex_groups};weights=[{names[g.group]:g.weight for g in v.groups} for v in ref.data.vertices];tree=BVHTree.FromPolygons(points,tris,all_triangles=True)
for vertex in coat.data.vertices:
 if vertex.index in cuff_vertices or vertex.co.z<1.17:continue
 p=vertex.co;hit,no,idx,dist=tree.find_nearest(p);a,b,c=tris[idx];bary=barycentric_transform(hit,points[a],points[b],points[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));w={}
 for vi,t in zip([a,b,c],bary):
  for name,amount in weights[vi].items():w[name]=w.get(name,0)+max(0,t)*amount
 for g in coat.vertex_groups:g.remove([vertex.index])
 for name,amount in normalize(w).items():(coat.vertex_groups.get(name) or coat.vertex_groups.new(name=name)).add([vertex.index],amount,'REPLACE')
bpy.data.objects.remove(ref,do_unlink=True)
# Skin smoothing only at shoulder transitions; sleeve/cuff continuity remains explicit.
adj=[set() for _ in coat.data.vertices]
for e in coat.data.edges:a,b=e.vertices;adj[a].add(b);adj[b].add(a)
field=[{coat.vertex_groups[g.group].name:g.weight for g in v.groups} for v in coat.data.vertices]
for _ in range(3):
 new=[]
 for i,w in enumerate(field):
  p=coat.data.vertices[i].co
  if not (.12<abs(p.x)<.40 and 1.27<p.z<1.62) or not adj[i]:new.append(w);continue
  near={}
  for q in adj[i]:
   for n,val in field[q].items():near[n]=near.get(n,0)+val/len(adj[i])
  new.append(normalize(blend(w,near,.4)))
 field=new
for i,w in enumerate(field):
 for g in coat.vertex_groups:g.remove([i])
 for n,val in normalize(w).items():(coat.vertex_groups.get(n) or coat.vertex_groups.new(name=n)).add([i],val,'REPLACE')
# Apply constant-thickness construction before skin, copying identical weights to both layers.
for mod in list(coat.modifiers):coat.modifiers.remove(mod)
mod=coat.modifiers.new('Continuous coat and folded cuff thickness','SOLIDIFY');mod.thickness=.0035;mod.offset=-1;mod.use_even_offset=False
bpy.context.view_layer.objects.active=coat;coat.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);coat.select_set(False)
arm=coat.modifiers.new('Preserved67Skin','ARMATURE');arm.object=rig

def loft(name,rings,N,mat,weight,thickness=0):
 v=[];f=[];uv=[]
 for j,(z,cx,cy,rx,ry) in enumerate(rings):
  for i in range(N):
   a=2*math.pi*i/N;fold=.003*math.sin(a*6+j*.8)*math.sin(math.pi*j/max(1,len(rings)-1));v.append((cx+(rx+fold)*math.sin(a),cy-(ry+fold)*math.cos(a),z));uv.append((i/N,j/max(1,len(rings)-1)))
 for j in range(len(rings)-1):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 return mesh(name,v,f,mat,[weight(p) for p in v],uv,thickness)
loft('Waistcoat',[(.94,0,.034,.175,.130),(1.04,0,.034,.170,.130),(1.15,0,.034,.165,.128),(1.30,0,.034,.181,.138),(1.44,0,.034,.194,.131),(1.53,0,.033,.158,.099),(1.59,0,.032,.079,.074),(1.636,0,.032,.077,.071)],24,vestmat,bodyweight,thickness=.002)
loft('LowCollar',[(1.602,0,.032,.087,.078),(1.629,0,.032,.086,.078),(1.645,0,.032,.081,.075)],24,coatmat,bodyweight,thickness=.002)

# Flat sewn front facings track the same coat vertex weights and underlying shape.
for side,sig in [('l',1),('r',-1)]:
 vv=[];ff=[];uu=[];ww=[]
 for j,row in enumerate(rows):
  for k in range(3):
   aidx=j*(N+1)+(0 if side=='l' else N);bidx=aidx+(1 if side=='l' else -1);p=coat.data.vertices[aidx].co.lerp(coat.data.vertices[bidx].co,k*.30);p.y-=.0022;vv.append(tuple(p));uu.append((k/2,j/(len(rows)-1)));ww.append(normalize(blend(field[aidx],field[bidx],k*.30)))
 for j in range(len(rows)-1):
  for k in range(2):a=j*3+k;ff.append((a,a+1,a+4,a+3))
 mesh('FrontFacing_'+side,vv,ff,coatmat,ww,uu)

# Kneebreeches and high gaiters follow the anatomically shaped calf; no boot shafts.
for s,side in [(1,'l'),(-1,'r')]:
 rings=[(z,s*cx,cy,rx,ry) for z,cx,cy,rx,ry in [(1.13,.085,.036,.083,.109),(1.07,.093,.036,.094,.122),(.97,.11,.03,.100,.125),(.86,.125,.014,.096,.115),(.77,.14,-.003,.087,.097),(.70,.15,-.017,.077,.082),(.655,.157,-.019,.068,.073),(.63,.16,-.015,.067,.070)]]
 loft('KneeBreeches_'+side,rings,20,coatmat,lambda p,side=side:legweight(p,side))
 gaiter=[(.70,.153,-.017,.084,.089),(.66,.157,-.015,.079,.083),(.60,.163,-.003,.074,.077),(.53,.171,.006,.077,.075),(.45,.18,.022,.075,.069),(.37,.188,.034,.065,.061),(.28,.199,.049,.055,.053),(.205,.207,.053,.048,.047),(.125,.211,.03,.050,.055),(.085,.215,-.003,.054,.074)]
 loft('HighGaiter_'+side,[(z,s*x,y,rx,ry) for z,x,y,rx,ry in gaiter],18,ivory,lambda p,side=side:legweight(p,side),thickness=.002)
 vv=[];ff=[];uu=[]
 sections=[(.126,.039,.057,.030),(.09,.053,.071,.044),(.035,.061,.075,.046),(-.025,.063,.066,.038),(-.09,.059,.053,.027),(-.15,.052,.045,.020),(-.19,.036,.039,.014),(-.205,.014,.037,.010)]
 for j,(y,width,zc,h) in enumerate(sections):
  for i in range(16):a=2*math.pi*i/16;vv.append((s*.211+width*math.sin(a),y,max(.024,zc+h*math.cos(a))));uu.append((i/16,j/(len(sections)-1)))
 for j in range(len(sections)-1):
  for i in range(16):a=j*16+i;b=j*16+(i+1)%16;ff.append((a,b,b+16,a+16))
 ff.append(tuple(reversed(range(16))));ff.append(tuple(range((len(sections)-1)*16,len(sections)*16)))
 mesh('LowShoe_'+side,vv,ff,darkleather,[{f'foot_{side}':1} for p in vv],uu)

# Leather straps are cut curved ribbons over the actual coat surface, with thickness.
def ribbon(name,centers,width,mat,weight,axis=Vector((1,0,0)),thickness=.003):
 if name.startswith('ShoulderBelt'):
  # Dense lengthwise courses follow the coat's nonlinear spine/shoulder skin field.
  centers=[tuple(Vector(a).lerp(Vector(b),k/4)) for a,b in zip(centers,centers[1:]) for k in range(4)]+[centers[-1]]
 vv=[];ff=[];uu=[]
 for j,c in enumerate(centers):
  c=Vector(c);tangent=Vector(centers[min(j+1,len(centers)-1)])-Vector(centers[max(0,j-1)])
  d=axis-tangent.normalized()*axis.dot(tangent.normalized());d.normalize()
  for k in range(3):vv.append(tuple(c+d*((k-1)*width/2)));uu.append((k/2,j/(len(centers)-1)))
 for j in range(len(centers)-1):
  for k in range(2):a=j*3+k;ff.append((a,a+1,a+4,a+3))
 return mesh(name,vv,ff,mat,[weight(p) for p in vv],uu,thickness)
centers=[(-.147,-.063,1.58),(-.14,-.093,1.54),(-.10,-.114,1.47),(-.057,-.126,1.39),(-.008,-.127,1.31),(.045,-.12,1.23),(.10,-.111,1.16),(.154,-.078,1.095),(.195,-.012,1.065)]
ribbon('ShoulderBeltFront',centers,.055,leather,bodyweight)
ribbon('ShoulderBeltBack',[(-.147,-.063,1.58),(-.16,.022,1.585),(-.16,.11,1.55),(-.12,.166,1.46),(-.06,.185,1.37),(.002,.187,1.27),(.075,.180,1.18),(.15,.150,1.09),(.195,.085,1.065)],.055,leather,bodyweight)
# Narrow waistbelt conforms to tailored waist circumference.
loft('WaistBelt',[(1.085,0,.036,.191,.155),(1.106,0,.036,.187,.151),(1.126,0,.036,.184,.147)],40,leather,lambda p:{'pelvis':1},thickness=.003)
# Shaped cartridge pouch, made from rounded cross-sections and sewn flap, not a cube stack.
def tube_path(name,centers,radii,mat,N=12,weight=lambda p:{'pelvis':1},cap=True):
 vv=[];ff=[];uv=[]
 for j,c in enumerate(centers):
  c=Vector(c);t=(Vector(centers[min(j+1,len(centers)-1)])-Vector(centers[max(j-1,0)])).normalized();u=t.cross(Vector((0,1,0))).normalized();v=t.cross(u).normalized();rx,ry=radii[j]
  for i in range(N):a=2*math.pi*i/N;vv.append(tuple(c+u*(math.cos(a)*rx)+v*(math.sin(a)*ry)));uv.append((i/N,j/max(1,len(centers)-1)))
 for j in range(len(centers)-1):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;ff.append((a,b,b+N,a+N))
 if cap:ff.extend([tuple(reversed(range(N))),tuple(range((len(centers)-1)*N,len(centers)*N))])
 return mesh(name,vv,ff,mat,[weight(p) for p in vv],uv)
pouch=loft('CartridgePouch',[(.86,.223,.124,.072,.036),(.875,.223,.124,.092,.046),(.94,.223,.124,.095,.048),(1.01,.223,.124,.091,.043),(1.035,.223,.124,.074,.038)],20,leather,lambda p:{'pelvis':1},thickness=.003)
ribbon('CartridgePouchFlap',[(.223,.089,1.036),(.223,.146,1.05),(.223,.177,1.026),(.223,.181,.979),(.223,.173,.955)],.166,leather,lambda p:{'pelvis':1},thickness=.003)
# Waist-hung small sword in a tapered blackened leather scabbard.
tube_path('SwordScabbard',[(-.213,.115,1.055),(-.238,.142,.95),(-.266,.172,.81),(-.296,.203,.66),(-.328,.235,.50),(-.343,.25,.43)],[(.020,.013),(.018,.012),(.016,.011),(.013,.010),(.010,.008),(.006,.006)],darkleather)
tube_path('SwordGrip',[(-.213,.115,1.045),(-.205,.107,1.09),(-.195,.097,1.15),(-.191,.094,1.17)],[(.020,.016),(.013,.011),(.012,.010),(.016,.013)],leather)
tube_path('SwordGuard',[(-.26,.10,1.057),(-.24,.10,1.065),(-.21,.10,1.065),(-.18,.10,1.065),(-.16,.10,1.057)],[(.005,.005)]*5,brass,N=8)
ribbon('SwordHanger',[(-.17,.103,1.11),(-.205,.13,1.06),(-.231,.145,.99)],.025,leather,lambda p:{'pelvis':1})

# Small shallow domed buttons share a single skinned mesh; they do not establish body volume.
button_v=[];button_f=[];button_w=[]
def button(center,r,normal,w):
 c=Vector(center);n=Vector(normal).normalized();u=n.cross(Vector((0,0,1)))
 if u.length<.1:u=n.cross(Vector((0,1,0)))
 u.normalize();v=n.cross(u).normalized();base=len(button_v)
 for ring,rad,depth in [(0,r,0),(1,r*.68,r*.32)]:
  for i in range(8):a=i*math.tau/8;button_v.append(tuple(c+u*(math.cos(a)*rad)+v*(math.sin(a)*rad)+n*depth));button_w.append(w)
 for i in range(8):a=base+i;b=base+(i+1)%8;button_f.append((a,b,b+8,a+8))
 button_f.append(tuple(base+8+i for i in range(8)))
for z in [1.04,1.17,1.24,1.38,1.45,1.52]:
 y=-.108 if z<1.2 else (-.11 if z<1.35 else -.102);button((.023,y-.005,z),.0065,(0,-1,0),bodyweight((0,y,z)))
for s,side in [(1,'l'),(-1,'r')]:
 for z in [.15,.22,.29,.36,.43,.50,.57,.64]:
  row=min(gaiter,key=lambda q:abs(q[0]-z));_,cx,cy,rx,ry=row;button((s*(cx+rx*.93),cy-.020,z),.0048,(s,-.25,0),legweight((s*cx,cy,z),side))
mesh('SmallButtons',button_v,button_f,brass,button_w)

# Fit the two leather shoulder straps to the coat and share its local skin field.
# This prevents rear strap/coat intersections when the spine bends in actual clips.
coat.data.calc_loop_triangles();cp=[v.co.copy() for v in coat.data.vertices];outer_count=len(cp)//2;ct=[tuple(t.vertices) for t in coat.data.loop_triangles if all(i<outer_count for i in t.vertices)];cw=[{coat.vertex_groups[g.group].name:g.weight for g in v.groups} for v in coat.data.vertices];ctree=BVHTree.FromPolygons(cp,ct,all_triangles=True)
for o in made:
 strap=o.name in ['FrenchEarly148_ShoulderBeltFront','FrenchEarly148_ShoulderBeltBack','FrenchEarly148_WaistBelt']
 inner=o.name=='FrenchEarly148_Waistcoat'
 if not (strap or inner):continue
 for vertex in o.data.vertices:
  if inner and vertex.co.z<1.17:continue
  p=vertex.co;hit,no,idx,dist=ctree.find_nearest(p);a,b,c=ct[idx];bary=barycentric_transform(hit,cp[a],cp[b],cp[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));w={}
  if strap:
   # Corresponding solidified inside/outside vertices keep their 3 mm separation.
   thickness=.011 if vertex.index<len(o.data.vertices)//2 else .008
   vertex.co=hit+no*thickness
  else:
   vertex.co.x*=.90;vertex.co.y=.034+(vertex.co.y-.034)*.85
  for vi,t in zip([a,b,c],bary):
   for name,amount in cw[vi].items():w[name]=w.get(name,0)+max(0,t)*amount
  for g in o.vertex_groups:g.remove([vertex.index])
  for name,amount in normalize(w).items():(o.vertex_groups.get(name) or o.vertex_groups.new(name=name)).add([vertex.index],amount,'REPLACE')

# Remove unused armhole grid points, then pack only newly authored clothing UVs.
for o in made:
 bm=bmesh.new();bm.from_mesh(o.data);loose=[v for v in bm.verts if not v.link_faces]
 if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
 bm.to_mesh(o.data);bm.free()
for o in bpy.context.selected_objects:o.select_set(False)
for o in made:o.data.uv_layers.new(name='AtlasUV148');o.data.uv_layers.active_index=1;o.select_set(True)
bpy.context.view_layer.objects.active=coat;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0025);bpy.ops.uv.pack_islands(rotate=True,margin=.0025);bpy.ops.object.mode_set(mode='OBJECT')
for collection in [bpy.data.objects,bpy.data.meshes,bpy.data.materials,bpy.data.images]:
 for item in list(collection):
  if item.users==0:collection.remove(item)
for o in original:assert digest(o)==original_hash[o.name]
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.relpath(bpy.path.abspath(im.filepath),start=str(OUT))
for o in bpy.context.selected_objects:o.select_set(False)
coat.select_set(True);bpy.context.view_layer.objects.active=coat
bpy.context.scene['authoring_scope']='French Flandre 1750 continuous coat and folded purple cuffs; preserved head hands eyes rig; no hat or musket'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'FrenchEarlyClothed148.blend'),compress=True,relative_remap=False)

# Neutral and actual measured game-animation review, with diagnostic staging only.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_x=760;scene.render.resolution_y=980;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Review148');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.32,.36,.4,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.35;scene.view_settings.view_transform='AgX'
def area(name,loc,energy,size):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-3,-4,5),500,4);area('Cool fill',(3,-2,3),250,3);area('Rim',(1,3,4),500,3)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.018));ground=bpy.context.object;ground.data.materials.append(material('ReviewGround',(.14,.155,.16)))
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.22
spec=importlib.util.spec_from_file_location('measured146',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);measured=module.MeasuredPoses(rig);pose_receipts=[]
def aim(bone,child,target):
 pb=rig.pose.bones[bone];end=rig.pose.bones[child];v=(rig.matrix_world@end.head)-(rig.matrix_world@pb.head);q=v.rotation_difference(Vector(target).normalized());wm=q.to_matrix().to_4x4()@(rig.matrix_world@pb.matrix);wm.translation=rig.matrix_world@pb.head;pb.matrix=rig.matrix_world.inverted()@wm;bpy.context.view_layer.update()
def pose(kind):
 measured.restore()
 if kind=='neutral':
  for side,s in [('l',1),('r',-1)]:aim('upperarm_'+side,'lowerarm_'+side,(s*.11,.015,-.27));aim('lowerarm_'+side,'hand_'+side,(s*.04,-.045,-.28))
 else:pose_receipts.append(measured.apply(*{'walk':('Move','Common',.25),'raise':('PreparingAttack','Ranged',1),'reload':('Reloading','Ranged',.5),'melee':('Fire','Melee',.5)}[kind]))
shots=[('neutral-front','neutral',(0,-5,1.3)),('neutral-side','neutral',(5,-.3,1.3)),('neutral-back','neutral',(0,5,1.3)),('actual-walk','walk',(3,-5,1.4)),('actual-raise','raise',(2.5,-5,1.45)),('actual-reload','reload',(2.5,-5,1.45)),('actual-melee','melee',(2.5,-5,1.45))]
for name,kind,loc in shots:
 pose(kind);cam.location=loc;cam.rotation_euler=(Vector((0,0,.98))-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
measured.restore();report={'source':str(BASE.relative_to(P)),'sourceSha256':hashlib.sha256(BASE.read_bytes()).hexdigest(),'preservedParts':{o.name:digest(o)==original_hash[o.name] for o in original},'rigBones':len(rig.data.bones),'actualAnimationPoseChecks':pose_receipts,'clothing':[],'skinMethod':'146 continuous garment numeric weights for upper torso, analytical cuff and lower-body weights, top four normalized; no 1870 clothing loaded','coatConstruction':'Continuous shoulder sleeves and folded-back cuffs; open front knee skirts with back pleat; constant 3.5 mm thickness','references':['NYPL1236028 Flandre 1750 palette and silhouette','NYPL1236029 Touraine rear construction only']}
for o in made:
 o.data.calc_loop_triangles();report['clothing'].append({'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'uv':[u.name for u in o.data.uv_layers],'materials':[m.name for m in o.data.materials]})
report['clothingTriangles']=sum(o['triangles'] for o in report['clothing']);report['totalTriangles']=report['clothingTriangles']+6298
(OUT/'clothing-report.json').write_text(json.dumps(report,indent=2)+'\n');print('FRENCH148_CLOTHING',report['clothingTriangles'])
