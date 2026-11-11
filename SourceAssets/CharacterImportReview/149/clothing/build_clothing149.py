"""Author civilian Coureur work garments on preserved donor face/hands/eyes and 67-bone rig.
No French 1870 garment geometry is loaded. Run Blender background with two threads.
"""
import bpy, bmesh, math, json, hashlib, importlib.util
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

P=Path(__file__).resolve().parents[4]
OUT=P/'Builds/AssetResearch149/Clothing';OUT.mkdir(parents=True,exist_ok=True)
BASE=P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
bpy.ops.wm.open_mainfile(filepath=str(BASE));bpy.context.preferences.filepaths.save_version=0
rig=bpy.data.objects['root'];original=[bpy.data.objects[n] for n in ['Head_1','Hands_1','Eyeball1_1']]
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.abspath(im.filepath)
def digest(o):
 return hashlib.sha256(repr(([tuple(v.co) for v in o.data.vertices],[(p.vertices[:],p.material_index,p.use_smooth) for p in o.data.polygons],[(u.name,[tuple(x.uv) for x in u.data]) for u in o.data.uv_layers],[(g.name,g.index) for g in o.vertex_groups],[[(g.group,g.weight) for g in v.groups] for v in o.data.vertices])).encode()).hexdigest()
original_hash={o.name:digest(o) for o in original}
def material(name,color,rough=.8,cloth=True):
 m=bpy.data.materials.new('Coureur149_'+name);m.use_nodes=True;m.diffuse_color=(*color,1)
 n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough
 coord=n.new('ShaderNodeTexCoord');noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=14;noise.inputs['Detail'].default_value=2;l.new(coord.outputs['Generated'],noise.inputs['Vector'])
 mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.09;mix.inputs[1].default_value=(*color,1);l.new(noise.outputs['Fac'],mix.inputs[2]);l.new(mix.outputs[0],p.inputs['Base Color'])
 uv=n.new('ShaderNodeUVMap');uv.uv_map='GarmentUV';fine=n.new('ShaderNodeTexNoise');fine.inputs['Scale'].default_value=270 if cloth else 120;fine.inputs['Detail'].default_value=2;l.new(uv.outputs['UV'],fine.inputs['Vector'])
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.13 if cloth else .10;bump.inputs['Distance'].default_value=.0005;l.new(fine.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
 if cloth:p.inputs['Sheen Weight'].default_value=.08;p.inputs['Specular IOR Level'].default_value=.25
 return m
linen=material('UnbleachedLinen',(.52,.47,.365));vestmat=material('BlueGreyWool',(.027,.048,.058))
trousermat=material('TaupeWool',(.105,.083,.055));leggingmat=material('BrownGreyLegCloth',(.083,.073,.052))
redwool=material('MutedRedWool',(.14,.024,.018));sashmat=material('OxRedSash',(.105,.019,.016))
leather=material('SoftBrownLeather',(.10,.052,.025),.71,False);seammat=material('LinenSeam',(.32,.25,.16));horn=material('HornButtons',(.063,.044,.027),.62,False)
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
 me=bpy.data.meshes.new('Coureur149_'+name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(me.name,me);bpy.context.collection.objects.link(o)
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

# A closed-front linen work shirt: short curved hem, gathered waist, roomy shoulder,
# narrow neck opening and narrow wrist cuffs. It is not the long military coat.
rows=[(1.005,.202,.149),(1.045,.210,.158),(1.095,.209,.158),(1.135,.187,.145),(1.18,.192,.150),(1.235,.207,.156),(1.29,.214,.159),(1.36,.222,.157),(1.43,.225,.149),(1.50,.223,.134),(1.57,.200,.108),(1.605,.129,.085),(1.635,.087,.076)]
N=48;vs=[];fs=[];uv=[];ws=[]
for j,(z,rx,ry) in enumerate(rows):
 for i in range(N):
  a=math.tau*i/N;gather=.008*math.sin(9*a+z*22)*math.exp(-((z-1.16)/.14)**2)
  fold=.0045*math.sin(6*a+z*20)+gather
  zz=z+.004*math.cos(a*5)
  if j==0:zz-=.027*abs(math.cos(a))
  if j==10:zz-=.018*abs(math.sin(a))
  if j==12:zz-=.070*max(0,math.cos(a))**6 # soft front neckline dip
  p=((rx+fold)*math.sin(a),.036-(ry+fold*.65)*math.cos(a),zz)
  vs.append(p);uv.append((i/N,j/(len(rows)-1)));ws.append(bodyweight(p))
start,end=7,10;holes=[(9,15,'l'),(33,39,'r')]
for j in range(len(rows)-1):
 for i in range(N):
  if any(start<=j<end and lo<=i<hi for lo,hi,side in holes):continue
  a=j*N+i;b=j*N+(i+1)%N;fs.append((a,b,b+N,a+N))
sleeve_ends={}
for lo,hi,side in holes:
 boundary=[start*N+i for i in range(lo,hi+1)]+[j*N+hi for j in range(start+1,end+1)]+[end*N+i for i in range(hi-1,lo-1,-1)]+[j*N+lo for j in range(end-1,start,-1)]
 s=1 if side=='l' else -1;prev=boundary;count=len(prev)
 shoulder=Vector((s*.205,.065,1.51));wrist=Vector((s*.610,-.009,1.135));axis=(wrist-shoulder).normalized();u=Vector((0,-1,0));u=(u-axis*u.dot(axis)).normalized();v=axis.cross(u).normalized()
 original_angles=[math.atan2((Vector(vs[i])-shoulder).dot(v),(Vector(vs[i])-shoulder).dot(u)) for i in boundary]
 # Even angular spacing after the armhole transition prevents tightly bunched
 # armhole-grid angles from producing thin folding slivers near the elbow.
 unwrapped=[original_angles[0]]
 for a in original_angles[1:]:
  while a-unwrapped[-1]>math.pi:a-=math.tau
  while a-unwrapped[-1]<-math.pi:a+=math.tau
  unwrapped.append(a)
 direction=1 if unwrapped[-1]>unwrapped[0] else -1
 ideal=[unwrapped[0]+direction*math.tau*h/count for h in range(count)]
 courses=[(.12,.092),(.23,.097),(.35,.099),(.47,.096),(.59,.091),(.70,.082),(.80,.074),(.89,.064),(.95,.049),(1.0,.047),(1.025,.046)]
 for t,radius in courses:
  c=shoulder.lerp(wrist,t);c.y+=.015*math.sin(math.pi*t);cur=[]
  for h in range(count):
   a=unwrapped[h]*(1-smoothstep(.12,.47,t))+ideal[h]*smoothstep(.12,.47,t)
   rr=radius+(.004*math.sin(a*5+t*6)+.004*math.cos(t*32+a*2))*math.sin(math.pi*min(1,t))
   p=c+u*(math.cos(a)*rr)+v*(math.sin(a)*rr);p.z-=.007*math.sin(math.pi*t)**2
   idx=len(vs);vs.append(tuple(p));uv.append((h/count,.15+t*.7));cur.append(idx)
   w=blend({f'upperarm_{side}':1},{f'lowerarm_{side}':1},smoothstep(.32,.67,t));ws.append(w)
  for h in range(count):fs.append((prev[h],prev[(h+1)%count],cur[(h+1)%count],cur[h]))
  prev=cur
 sleeve_ends[side]=cur
 for idx in boundary:ws[idx]=blend(bodyweight(vs[idx]),{f'upperarm_{side}':1},.50)
shirt=mesh('LinenShirt',vs,fs,linen,ws,uv)
# Reuse validated numerical skin weights, excluding donor garment geometry.
with bpy.data.libraries.load(str(P/'Builds/AssetResearch146/Clothing/JanissaryClothed146.blend'),link=False) as (a,b):b.objects=['Janissary146_LongCoat']
ref=b.objects[0];ref.data.calc_loop_triangles();points=[ref.matrix_world@v.co for v in ref.data.vertices];tris=[tuple(t.vertices) for t in ref.data.loop_triangles];names={g.index:g.name for g in ref.vertex_groups};weights=[{names[g.group]:g.weight for g in v.groups} for v in ref.data.vertices];tree=BVHTree.FromPolygons(points,tris,all_triangles=True)
for vertex in shirt.data.vertices:
 if vertex.co.z<1.17 and abs(vertex.co.x)<.3:continue
 hit,no,idx,dist=tree.find_nearest(vertex.co);a,b,c=tris[idx];bary=barycentric_transform(hit,points[a],points[b],points[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)));w={}
 for vi,t in zip([a,b,c],bary):
  for name,amount in weights[vi].items():
   if any(name.startswith(n) for n in ['thumb','index','middle','ring','pinky']):continue
   w[name]=w.get(name,0)+max(0,t)*amount
 for g in shirt.vertex_groups:g.remove([vertex.index])
 for name,amount in normalize(w).items():(shirt.vertex_groups.get(name) or shirt.vertex_groups.new(name=name)).add([vertex.index],amount,'REPLACE')
bpy.data.objects.remove(ref,do_unlink=True)
adj=[set() for _ in shirt.data.vertices]
for e in shirt.data.edges:a,b=e.vertices;adj[a].add(b);adj[b].add(a)
field=[{shirt.vertex_groups[g.group].name:g.weight for g in v.groups} for v in shirt.data.vertices]
for _ in range(3):
 new=[]
 for i,w in enumerate(field):
  p=shirt.data.vertices[i].co
  if not (.12<abs(p.x)<.53 and 1.19<p.z<1.62) or not adj[i]:new.append(w);continue
  near={}
  for q in adj[i]:
   for n,val in field[q].items():near[n]=near.get(n,0)+val/len(adj[i])
  new.append(normalize(blend(w,near,.32)))
 field=new
for i,w in enumerate(field):
 for g in shirt.vertex_groups:g.remove([i])
 for n,val in w.items():(shirt.vertex_groups.get(n) or shirt.vertex_groups.new(name=n)).add([i],val,'REPLACE')

def solidify_before_skin(o,thickness):
 for mod in list(o.modifiers):o.modifiers.remove(mod)
 mod=o.modifiers.new('Soft cloth shell','SOLIDIFY');mod.thickness=thickness;mod.offset=-1;mod.use_even_offset=False
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
 arm=o.modifiers.new('Preserved67Skin','ARMATURE');arm.object=rig
solidify_before_skin(shirt,.002)

def loft(name,rings,N,mat,weight,thickness=0,cap_top=False,cap_bottom=False):
 v=[];f=[];uv=[]
 for j,(z,cx,cy,rx,ry) in enumerate(rings):
  for i in range(N):
   a=math.tau*i/N;fold=.0025*math.sin(a*6+j*.8)*math.sin(math.pi*j/max(1,len(rings)-1));v.append((cx+(rx+fold)*math.sin(a),cy-(ry+fold)*math.cos(a),z));uv.append((i/N,j/max(1,len(rings)-1)))
 for j in range(len(rings)-1):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 if cap_bottom:f.append(tuple(reversed(range(N))))
 if cap_top:f.append(tuple(range((len(rings)-1)*N,len(rings)*N)))
 return mesh(name,v,f,mat,[weight(p) for p in v],uv,thickness)

# Sleeveless short wool waistcoat uses matching body lattice and skin weights.
# The physical layer follows exactly the same shoulder/torso deformation field;
# a narrow front opening replaces the army-style broad lapel.
v=[];f=[];uv=[];vw=[]
for j in range(len(rows)):
 for i in range(N):
  q=shirt.data.vertices[j*N+i];p=q.co.copy();rad=Vector((p.x,p.y-.036,0)).normalized();p+=rad*.018
  v.append(tuple(p));uv.append((i/N,j/(len(rows)-1)));vw.append({shirt.vertex_groups[g.group].name:g.weight for g in q.groups})
for j in range(1,11):
 for i in range(1,N-1):
  if 6<=j<10 and (8<=i<16 or 32<=i<40):continue
  a=j*N+i;f.append((a,a+1,a+1+N,a+N))
vest=mesh('ShortSleevelessVest',v,f,vestmat,vw,uv,solid=.0025)

# Plain knee trousers, cloth leggings and heel-less, soft low moccasin-style shoes.
for s,side in [(1,'l'),(-1,'r')]:
 rings=[(z,s*x,y,rx,ry) for z,x,y,rx,ry in [(1.13,.084,.036,.089,.119),(1.07,.094,.036,.105,.132),(.97,.11,.029,.110,.132),(.86,.125,.012,.106,.124),(.77,.14,-.003,.094,.104),(.70,.15,-.016,.082,.088),(.65,.158,-.018,.072,.077),(.625,.161,-.013,.072,.076)]]
 loft('LooseKneeTrousers_'+side,rings,20,trousermat,lambda p,side=side:legweight(p,side))
 gaiter=[(.69,.154,-.016,.094,.100),(.65,.158,-.014,.086,.094),(.60,.163,-.003,.075,.079),(.53,.171,.007,.080,.078),(.45,.18,.022,.076,.072),(.37,.188,.034,.067,.064),(.28,.199,.048,.058,.056),(.20,.207,.053,.053,.052),(.125,.211,.033,.052,.056),(.10,.214,.015,.054,.065)]
 loft('ClothLegging_'+side,[(z,s*x,y,rx,ry) for z,x,y,rx,ry in gaiter],18,leggingmat,lambda p,side=side:legweight(p,side),thickness=.0018)
 vv=[];ff=[];uu=[]
 sections=[(.126,.038,.052,.028),(.09,.053,.066,.039),(.035,.061,.071,.041),(-.025,.065,.063,.036),(-.09,.064,.049,.026),(-.15,.057,.039,.018),(-.195,.043,.035,.014),(-.218,.018,.033,.011)]
 for j,(y,width,zc,h) in enumerate(sections):
  for i in range(16):a=math.tau*i/16;vv.append((s*.211+width*math.sin(a),y,max(.021,zc+h*math.cos(a))));uu.append((i/16,j/(len(sections)-1)))
 for j in range(len(sections)-1):
  for i in range(16):a=j*16+i;b=j*16+(i+1)%16;ff.append((a,b,b+16,a+16))
 ff.append(tuple(reversed(range(16))));ff.append(tuple(range((len(sections)-1)*16,len(sections)*16)))
 mesh('SoftLeatherShoe_'+side,vv,ff,leather,[{f'foot_{side}':1} for p in vv],uu)
 # Sewn vamp seam follows the soft shoe surface; no rigid military buckle or heel.
 seam=[]
 for j,(y,width,zc,h) in enumerate(sections[2:-1]):
  for sign in [-1,1]:seam.append((s*.211+width*.73*sign,y,zc+h*.70+.0015))
 sf=[]
 for j in range(len(seam)//2-1):a=j*2;sf.append((a,a+1,a+3,a+2))
 # Keep seam as narrow separate rim curves rather than a broad panel.
 for edge in [-1,1]:
  pv=[];pf=[]
  for j,(y,width,zc,h) in enumerate(sections[2:]):
   x=s*.211+edge*width*.73
   pv.extend([(x-.0015,y,zc+h*.70+.0015),(x+.0015,y,zc+h*.70+.0015)])
  for j in range(len(pv)//2-1):a=j*2;pf.append((a,a+1,a+3,a+2))
  mesh('VampSeam_'+side+str(edge),pv,pf,seammat,[{f'foot_{side}':1} for p in pv])

# Woven sash conforms to the waist; a small cloth tail is tied at the left hip.
v=[];f=[];uv=[]
for j,t in enumerate([0,.18,.4,.64,.84,1]):
 for i in range(40):
  a=math.tau*i/40;r=.003*math.sin(t*math.pi*4+a*.5);z=1.105+t*.068+.008*math.sin(a+.4)
  v.append(((.244-.014*t+r)*math.sin(a),.036-(.198-.01*t+r)*math.cos(a),z));uv.append((i/40,t))
for j in range(5):
 for i in range(40):a=j*40+i;b=j*40+(i+1)%40;f.append((a,b,b+40,a+40))
mesh('ClothWaistSash',v,f,sashmat,[bodyweight(p) for p in v],uv,solid=.002)
def ribbon(name,centers,width,mat,weight=bodyweight,thickness=.0015):
 vv=[];ff=[];uu=[]
 for j,p in enumerate(centers):
  c=Vector(p)
  for k in range(3):vv.append(tuple(c+Vector(((k-1)*width/2,0,.002*math.sin(j*1.6+k)))));uu.append((k/2,j/(len(centers)-1)))
 for j in range(len(centers)-1):
  for k in range(2):a=j*3+k;ff.append((a,a+1,a+4,a+3))
 return mesh(name,vv,ff,mat,[weight(p) for p in vv],uu,thickness)
ribbon('SashTie',[(.16,-.092,1.16),(.175,-.09,1.11),(.18,-.095,1.05),(.169,-.10,.99),(.19,-.10,.935)],.037,sashmat,lambda p:{'pelvis':1})
# Plain soft utility pouch, belt-mounted at the rear-side, distinct from cartridge box.
pouch=loft('SmallLeatherPouch',[(.94,-.215,.105,.038,.022),(.955,-.215,.105,.052,.030),(1.01,-.215,.105,.055,.032),(1.055,-.215,.105,.050,.027),(1.075,-.215,.105,.039,.023)],16,leather,lambda p:{'pelvis':1},thickness=.002,cap_bottom=True)
ribbon('PouchFlap',[(-.215,.08,1.077),(-.215,.13,1.082),(-.215,.142,1.06),(-.215,.144,1.023)],.090,leather,lambda p:{'pelvis':1})

# Low, slightly drooping wool cap built around the untouched actual donor scalp.
head=bpy.data.objects['Head_1'];hp=[head.matrix_world@v.co for v in head.data.vertices];top=max(v.z for v in hp);cut=top-.112;scalp=[p for p in hp if p.z>cut]
center_x=(min(p.x for p in scalp)+max(p.x for p in scalp))/2;center_y=(min(p.y for p in scalp)+max(p.y for p in scalp))/2
rx=max(abs(p.x-center_x) for p in scalp)+.009;ry=max(abs(p.y-center_y) for p in scalp)+.009
caprings=[(cut,center_x,center_y,rx,ry),(cut+.012,center_x,center_y,rx+.002,ry+.002),(cut+.037,center_x-.002,center_y+.002,rx*1.08,ry*1.06),(cut+.071,center_x-.004,center_y+.003,rx*1.03,ry*1.00),(cut+.104,center_x-.009,center_y+.006,rx*.85,ry*.86),(cut+.127,center_x-.018,center_y+.010,rx*.62,ry*.63),(cut+.140,center_x-.033,center_y+.013,rx*.37,ry*.41),(cut+.127,center_x-.067,center_y+.016,rx*.25,ry*.27),(cut+.092,center_x-.100,center_y+.018,.012,.016)]
loft('SoftWoolCap',caprings,32,redwool,lambda p:{'head':1},thickness=.0025,cap_top=True)
loft('CapTurnedBand',[(cut-.002,center_x,center_y,rx+.004,ry+.004),(cut+.010,center_x,center_y,rx+.006,ry+.006),(cut+.026,center_x,center_y,rx+.006,ry+.006),(cut+.032,center_x,center_y,rx+.004,ry+.004)],32,redwool,lambda p:{'head':1},thickness=.0015)
# Modest V-neck seam and a few small horn vest buttons.
ribbon('ShirtNeckSeam',[(-.045,-.048,1.623),(-.03,-.055,1.594),(0,-.053,1.563),(.03,-.055,1.594),(.045,-.048,1.623)],.005,linen)
button_v=[];button_f=[];button_w=[]
for z in [1.21,1.29,1.36,1.43]:
 row=min(rows,key=lambda q:abs(q[0]-z));zz,rx2,ry2=row;a=math.tau/N;x=(rx2+.018)*math.sin(a)+.004;y=.036-(ry2+.018)*math.cos(a)-.004;base=len(button_v)
 for i in range(8):a=math.tau*i/8;button_v.append((x+.004*math.cos(a),y-.001,z+.004*math.sin(a)));button_w.append(bodyweight((x,y,z)))
 button_f.append(tuple(base+i for i in range(8)))
mesh('SmallHornButtons',button_v,button_f,horn,button_w,solid=.001)

# Final UVs and preservation: only new objects enter atlas packing.
for o in made:
 bm=bmesh.new();bm.from_mesh(o.data);loose=[v for v in bm.verts if not v.link_faces]
 if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
 bm.to_mesh(o.data);bm.free()
for o in bpy.context.selected_objects:o.select_set(False)
for o in made:o.data.uv_layers.new(name='AtlasUV149');o.data.uv_layers.active_index=1;o.select_set(True)
bpy.context.view_layer.objects.active=shirt;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0025);bpy.ops.uv.pack_islands(rotate=True,margin=.0025);bpy.ops.object.mode_set(mode='OBJECT')
for collection in [bpy.data.objects,bpy.data.meshes,bpy.data.materials,bpy.data.images]:
 for item in list(collection):
  if item.users==0:collection.remove(item)
for o in original:assert digest(o)==original_hash[o.name]
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.relpath(bpy.path.abspath(im.filepath),start=str(OUT))
for o in bpy.context.selected_objects:o.select_set(False)
shirt.select_set(True);bpy.context.view_layer.objects.active=shirt
bpy.context.scene['authoring_scope']='Coureur civilian linen shirt, sleeveless short vest, loose trousers, cloth leggings, soft shoes, wool cap and sash; preserved donor head hands eyes rig'
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CoureurClothed149.blend'),compress=True,relative_remap=False)
report={'source':str(BASE.relative_to(P)),'sourceSha256':hashlib.sha256(BASE.read_bytes()).hexdigest(),'preservedParts':{o.name:digest(o)==original_hash[o.name] for o in original},'rigBones':len(rig.data.bones),'clothing':[],'skinMethod':'146 numerical upper-body skin field, top four normalized; analytical legs and cap. No source garment geometry retained.','construction':'Continuous closed-front shirt and stitched sleeves, short open sleeveless vest, loose knee trousers, cloth leggings, soft shoes, low wool cap','capFit':{'headTop':top,'capBase':cut,'center':[center_x,center_y],'radius':[rx,ry]},'references':['Francis Back 2004 article text, through cached PDF extraction','Francis Back illustration, CND/Marguerite-Bourgeoys archive, actual image viewed','CW Jefferys 1942 illustration via Alloprof/Commons, actual image viewed as stereotype counterexample']}
for o in made:
 o.data.calc_loop_triangles();report['clothing'].append({'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'uv':[u.name for u in o.data.uv_layers],'materials':[m.name for m in o.data.materials]})
report['clothingTriangles']=sum(o['triangles'] for o in report['clothing']);report['totalTriangles']=report['clothingTriangles']+6298
(OUT/'clothing-report.json').write_text(json.dumps(report,indent=2)+'\n');print('COUREUR149_CLOTHING',json.dumps({'triangles':report['clothingTriangles'],'capFit':report['capFit']}))
assert report['clothingTriangles']<=12000
