"""New tailored Janissary clothing on unchanged CC-BY donor head/hands/rig.
Garments are authored quad panels stitched at armholes, not primitive objects.
Run with Blender -b -t 2. Render poses are diagnostic, not baked game animations.
"""
import bpy,bmesh,math,json,hashlib,sys
from pathlib import Path
from mathutils import Vector,Quaternion
P=Path('/Users/Apple_501/Documents/Codex/work/frontier-reckoning/project')
OUT=P/'Builds/AssetResearch146/Clothing';OUT.mkdir(parents=True,exist_ok=True)
BASE=P/'Builds/AssetResearch145/JanissaryBase/JanissaryBase145.blend'
bpy.ops.wm.open_mainfile(filepath=str(BASE));bpy.context.preferences.filepaths.save_version=0
rig=bpy.data.objects['root']; original=[bpy.data.objects[n] for n in ['Head_1','Hands_1','Eyeball1_1']]
source_sha=hashlib.sha256(BASE.read_bytes()).hexdigest()
# Preserve external image bindings when saving in a new directory.
for im in bpy.data.images:
 if im.source=='FILE': im.filepath=bpy.path.abspath(im.filepath)

def digest(o):
 return hashlib.sha256(repr(([tuple(v.co) for v in o.data.vertices],[(p.vertices[:],p.material_index) for p in o.data.polygons],[(u.name,[tuple(x.uv) for x in u.data]) for u in o.data.uv_layers],[(g.name,g.index) for g in o.vertex_groups],[[(g.group,g.weight) for g in v.groups] for v in o.data.vertices])).encode()).hexdigest()
original_hashes={o.name:digest(o) for o in original}

def material(name,color,rough=.8,cloth=True):
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1)
 n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough
 tex=n.new('ShaderNodeTexCoord');noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=9;noise.inputs['Detail'].default_value=2;l.new(tex.outputs['Generated'],noise.inputs['Vector'])
 mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.13;mix.inputs[1].default_value=(*color,1);l.new(noise.outputs['Fac'],mix.inputs[2]);l.new(mix.outputs[0],p.inputs['Base Color'])
 fine=n.new('ShaderNodeTexNoise');fine.inputs['Scale'].default_value=210 if cloth else 150;fine.inputs['Detail'].default_value=2;uvnode=n.new('ShaderNodeUVMap');uvnode.uv_map='GarmentUV';l.new(uvnode.outputs['UV'],fine.inputs['Vector'])
 bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.15 if cloth else .12;bump.inputs['Distance'].default_value=.0007 if cloth else .0005;l.new(fine.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
 if cloth:p.inputs['Sheen Weight'].default_value=.045;p.inputs['Specular IOR Level'].default_value=.25
 return m
coatmat=material('Janissary146 brick red wool',(.06,.009,.0045));liningmat=material('Janissary146 warm red lining',(.062,.010,.006))
innermat=material('Janissary146 oxblood undercoat',(.05,.014,.009));teal=material('Janissary146 blue green woven wool',(.006,.038,.033));ivory=material('Janissary146 warm ivory wraps',(.69,.66,.55));leather=material('Janissary146 red brown leather',(.085,.012,.006),.48,False)
solemat=material('Janissary146 dark leather sole',(.035,.018,.012),.72,False)
metal=material('Janissary146 restrained brass',(.34,.23,.08),.4,False);metal.node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=.7
made=[]
def smoothstep(a,b,x):
 t=max(0,min(1,(x-a)/(b-a)));return t*t*(3-2*t)
def blend(a,b,t):return {k:a.get(k,0)*(1-t)+b.get(k,0)*t for k in a.keys()|b.keys()}
def bodyweight(p):
 x,y,z=p
 if z<1.1:
  side=smoothstep(-.05,.05,x)
  return blend(legweight(p,'r'),legweight(p,'l'),side)
 levels=[(1.10,'pelvis'),(1.23,'spine_01'),(1.37,'spine_02'),(1.51,'spine_03'),(1.65,'neck_01')]
 for (a,an),(b,bn) in zip(levels,levels[1:]):
  if z<=b:return {an:1-smoothstep(a,b,z),bn:smoothstep(a,b,z)}
 return {'neck_01':1}
def legweight(p,side):
 z=p[2]
 if z>.95:return blend({f'thigh_{side}':1},{'pelvis':1},smoothstep(.95,1.12,z))
 if z>.58:return {f'thigh_{side}':smoothstep(.58,.72,z),f'calf_{side}':1-smoothstep(.58,.72,z)}
 return {f'calf_{side}':1}
relax_stats={};donor_skin=None
def relax_garment(o):
 global donor_skin
 # Static drape only: original French clothes serve as hidden collision volume,
 # then are deleted. None of their geometry/materials enters the delivered character.
 before={x.name for x in bpy.data.objects}
 with bpy.data.libraries.load(str(P/'Builds/AssetResearch141/French/Bound/FrenchCandidate141.blend'),link=False) as (a,b):b.objects=[n for n in a.objects if n in ['Jacket.001']]
 coll=[]
 for ref in b.objects:
  if not ref:continue
  bpy.context.collection.objects.link(ref);ref.parent=None;ref.matrix_world=rig.matrix_world.copy()
  for mod in list(ref.modifiers):ref.modifiers.remove(mod)
  ref.data.calc_loop_triangles();names={g.index:g.name for g in ref.vertex_groups}
  donor_skin=([ref.matrix_world@v.co for v in ref.data.vertices],[tuple(t.vertices) for t in ref.data.loop_triangles],[{names[g.group]:g.weight for g in v.groups} for v in ref.data.vertices])
  # Inflate-free collision envelope, with original jacket tails removed.
  if 'Jacket' in ref.name:
   bm=bmesh.new();bm.from_mesh(ref.data);remove=[v for v in bm.verts if v.co.z<118]
   bmesh.ops.delete(bm,geom=remove,context='VERTS');bm.to_mesh(ref.data);bm.free()
   for v in ref.data.vertices:v.co.x*=.91;v.co.y=3.6+(v.co.y-3.6)*.88
  ref.modifiers.new('Temporary body collision','COLLISION');ref.collision.thickness_outer=.004;ref.hide_render=True;coll.append(ref)
 existing_colliders=[]
 for ref in made:
  if ref!=o and ('Breeches' in ref.name or 'InnerChest' in ref.name or 'CalfWrap' in ref.name):
   cm=ref.modifiers.new('Temporary tailored collision','COLLISION');ref.collision.thickness_outer=.009;existing_colliders.append((ref,cm))
 bpy.context.view_layer.update()
 pin=o.vertex_groups.new(name='DrapePins');pin_index=pin.index
 for v in o.data.vertices:
  x,y,z=v.co
  val=1 if (z>1.46 and abs(x)<.27) or (1.07<z<1.17 and abs(x)<.25) or abs(x)>.56 else .45
  if val:pin.add([v.index],val,'REPLACE')
 cloth=o.modifiers.new('Offline gravity drape','CLOTH');st=cloth.settings
 st.quality=10;st.mass=.18;st.tension_stiffness=35;st.compression_stiffness=35;st.shear_stiffness=15;st.bending_stiffness=.55;st.air_damping=3;st.vertex_group_mass=pin.name;st.pin_stiffness=1
 cloth.collision_settings.use_collision=True;cloth.collision_settings.distance_min=.004;cloth.collision_settings.collision_quality=5
 cloth.point_cache.frame_start=1;cloth.point_cache.frame_end=14
 scene=bpy.context.scene;scene.render.fps=24;scene.frame_set(1)
 orig=[v.co.copy() for v in o.data.vertices]
 for f in range(1,15):scene.frame_set(f);bpy.context.view_layer.update();o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=cloth.name);o.select_set(False)
 relax_stats['frames']=14;relax_stats['maxDisplacementMeters']=max((v.co-a).length for v,a in zip(o.data.vertices,orig));relax_stats['pinnedVertices']=sum(any(g.group==pin_index and g.weight>.99 for g in v.groups) for v in o.data.vertices)
 o.vertex_groups.remove(o.vertex_groups['DrapePins'])
 for ref,cm in existing_colliders:ref.modifiers.remove(cm)
 for ref in list(bpy.data.objects):
  if ref.name not in before:bpy.data.objects.remove(ref,do_unlink=True)
 scene.frame_set(1)
def mesh(name,vs,fs,mat,ws=None,uvs=None,solid=0):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o)
 me.materials.append(mat)
 uv=me.uv_layers.new(name='GarmentUV')
 for p in me.polygons:
  for li in p.loop_indices:
   vi=me.loops[li].vertex_index;uv.data[li].uv=uvs[vi] if uvs else ((vs[vi][0]+.8)/1.6,vs[vi][2]/2)
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free()
 for p in me.polygons:p.use_smooth=True
 ws=ws or [bodyweight(v) for v in vs]
 for i,w in enumerate(ws):
  total=sum(w.values())
  for bn,a in w.items():
   if a>1e-6:
    vg=o.vertex_groups.get(bn) or o.vertex_groups.new(name=bn);vg.add([i],a/total,'REPLACE')
 if solid:
  me.materials.append(liningmat if mat==coatmat else mat)
  mod=o.modifiers.new('Tailored cloth thickness','SOLIDIFY');mod.thickness=solid;mod.offset=-1;mod.use_even_offset=True;mod.material_offset=1;mod.material_offset_rim=1
  bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
 arm=o.modifiers.new('Janissary fitted skin','ARMATURE');arm.object=rig;o.parent=rig;o.matrix_parent_inverse=rig.matrix_world.inverted()
 made.append(o);return o
# Main garment loft: front is -Y. Opening widens below knee and at V neckline.
rows=[(.23,.335,.242,.65),(.28,.331,.242,.60),(.43,.321,.242,.52),(.59,.306,.236,.44),(.76,.29,.228,.34),(.92,.269,.207,.22),(1.04,.227,.185,.10),(1.105,.186,.153,.035),(1.16,.18,.148,.025),(1.205,.188,.152,.03),(1.25,.192,.155,.035),(1.30,.202,.156,.045),(1.36,.211,.155,.055),(1.44,.219,.149,.08),(1.52,.218,.132,.12),(1.59,.201,.108,.20),(1.635,.09,.079,.43)]
N=48;vs=[];fs=[];uvs=[];ws=[]
for j,(z,rx,ry,gap) in enumerate(rows):
 for i in range(N+1):
  a=gap+(2*math.pi-2*gap)*i/N
  amp=(.014 if z<1.09 else .008)
  # Broad hanging folds below waist; diagonal cloth tension folds above belt.
  fold=amp*(math.sin(a*10+z*.8)+.35*math.sin(a*16-z*2)) if z<1.09 else .009*math.sin(a*3+z*44)*math.sin(math.pi*smoothstep(1.11,1.59,z))
  fold+=.007*math.sin(a*6+z*50)*math.exp(-((z-1.19)/.085)**2)
  x=(rx+fold)*math.sin(a);y=.036-(ry+fold*.65)*math.cos(a)
  zz=z+( .006*math.cos(5*a) if z<.45 else .003*math.sin(5*a+z*18))
  if z==1.59:zz-=.017*abs(math.sin(a))
  vs.append((x,y,zz));uvs.append((i/N,j/(len(rows)-1)));ws.append(bodyweight((x,y,zz)))
# Armholes through three body courses, 4 angular segments; matched boundary topology.
start,end=12,15;holes=[(9,15,'l'),(33,39,'r')]
for j in range(len(rows)-1):
 for i in range(N):
  if any(start<=j<end and lo<=i<hi for lo,hi,s in holes):continue
  a=j*(N+1)+i;b=a+N+1;fs.append((a,a+1,b+1,b))
for lo,hi,side in holes:
 # boundary order: bottom across angle, far edge up, top backwards, near edge down
 boundary=[start*(N+1)+i for i in range(lo,hi+1)]+[j*(N+1)+hi for j in range(start+1,end+1)]+[end*(N+1)+i for i in range(hi-1,lo-1,-1)]+[j*(N+1)+lo for j in range(end-1,start,-1)]
 s=1 if side=='l' else -1;count=len(boundary);prev=boundary
 shoulder=Vector((s*.205,.065,1.49));elbow=Vector((s*.402,.058,1.341));wrist=Vector((s*.610,-.009,1.135))
 axis=(wrist-shoulder).normalized();u=Vector((0,-1,0));u=(u-axis*u.dot(axis)).normalized();v=axis.cross(u).normalized()
 # Each origin vertex is converted into its actual angular position around the sleeve axis.
 angles=[]
 for idx in boundary:
  delta=Vector(vs[idx])-shoulder;angles.append(math.atan2(delta.dot(v),delta.dot(u)))
 for k,t in enumerate([.16,.28,.43,.57,.70,.82,.92,1.0]):
  c=shoulder.lerp(wrist,t);c.y+=.023*math.sin(math.pi*t)
  radius=.085+.013*math.sin(math.pi*t)-.024*smoothstep(.60,1,t)
  current=[]
  for h,a in enumerate(angles):
   # Long folds have low amplitude and gather into cuff; gravity drops sleeve underside.
   rr=radius+.008*math.sin(a*6+t*4)*math.sin(math.pi*t)+.009*math.cos(t*38+a*2)*math.exp(-((t-.53)/.23)**2)
   p=c+u*(math.cos(a)*rr)+v*(math.sin(a)*rr)
   p.z-=.018*(math.sin(math.pi*t)**2)*(1+math.sin(a))/2
   i=len(vs);vs.append(tuple(p));uvs.append((h/count,.2+t*.7))
   w=blend({f'upperarm_{side}':1},{f'lowerarm_{side}':1},smoothstep(.32,.66,t));w=blend(w,{f'hand_{side}':1},.12*smoothstep(.92,1,t));ws.append(w);current.append(i)
  for h in range(count):fs.append((prev[h],prev[(h+1)%count],current[(h+1)%count],current[h]))
  prev=current
 # Attach armhole border to blended shoulder weights without any unwelded seam.
 for idx in boundary:
  p=vs[idx];armfrac=.38+.34*smoothstep(1.36,1.58,p[2]);ws[idx]=blend(bodyweight(p),{f'upperarm_{side}':1},armfrac)
coat=mesh('Janissary146_LongCoat',vs,fs,coatmat,ws,uvs,0)
# Inner chest under open neckline, cut around neck, continued below sash.
def loft(name,rings,N,mat,weight,closed=True,thickness=0):
 v=[];f=[];uv=[]
 for j,(z,cx,cy,rx,ry) in enumerate(rings):
  for i in range(N):
   a=2*math.pi*i/N;fold=(.006 if 'Breeches' in name else .0025)*math.sin(a*6+j*.7)*math.sin(math.pi*j/max(1,len(rings)-1))
   v.append((cx+(rx+fold)*math.sin(a),cy-(ry+fold)*math.cos(a),z));uv.append((i/N,j/max(1,len(rings)-1)))
 for j in range(len(rings)-1):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 return mesh(name,v,f,mat,[weight(p) for p in v],uv,thickness)
inner=loft('Janissary146_InnerChest',[(1.03,0,.034,.17,.132),(1.16,0,.034,.167,.13),(1.3,0,.034,.179,.141),(1.44,0,.034,.194,.133),(1.54,0,.033,.162,.10),(1.59,0,.032,.083,.077),(1.637,0,.032,.078,.073)],24,innermat,bodyweight,thickness=0)
# Short soft collar, with a genuine opening around the existing neck.
loft('Janissary146_SoftCollar',[(1.605,0,.032,.087,.079),(1.63,0,.032,.086,.078),(1.65,0,.032,.083,.076)],24,coatmat,bodyweight,thickness=.003)
# Sash: a shaped, folded woven band with diagonal wrap instead of a rigid belt cylinder.
v=[];f=[];uv=[]
for j,t in enumerate([0,.12,.3,.5,.7,.88,1]):
 for i in range(40):
  a=2*math.pi*i/40;z=1.075+t*.083+.012*math.sin(a+.3)
  radius=.004*math.sin(t*math.pi*5+a*.6)+.004*math.sin(a*4)
  v.append(((.229-.037*t+radius)*math.sin(a),.036-(.193-.029*t+radius)*math.cos(a),z));uv.append((i/40,t))
for j in range(6):
 for i in range(40):a=j*40+i;b=j*40+(i+1)%40;f.append((a,b,b+40,a+40))
sash=mesh('Janissary146_WovenSash',v,f,teal,[{'pelvis':1} for p in v],uv,0)
# Wide breeches: deep gathered volume, tapering into white calf coverings.
for s,side in [(1,'l'),(-1,'r')]:
 rings=[]
 for z,cx,cy,rx,ry in [(1.13,.085,.036,.085,.119),(1.08,.095,.036,.094,.128),(.98,.112,.032,.109,.14),(.88,.126,.025,.112,.141),(.78,.139,.010,.109,.133),(.69,.15,-.005,.098,.112),(.63,.159,-.014,.096,.095),(.59,.163,-.010,.076,.074),(.57,.165,-.004,.07,.071)]:rings.append((z,s*cx,cy,rx,ry))
 loft('Janissary146_Breeches_'+side,rings,20,teal,lambda p,side=side:legweight(p,side))
 # Anatomical calf contour with soft diagonal cloth compression wrinkles.
 rings=[]
 for z,cx,cy,rx,ry in [(.62,.16,-.009,.069,.073),(.59,.163,-.006,.072,.075),(.53,.171,.006,.079,.078),(.46,.178,.019,.079,.074),(.37,.188,.034,.069,.063),(.29,.197,.046,.058,.055),(.22,.204,.056,.053,.049),(.108,.210,.045,.05,.047)]:rings.append((z,s*cx,cy,rx,ry))
 loft('Janissary146_CalfWrap_'+side,rings,18,ivory,lambda p,side=side:legweight(p,side),thickness=.002)
 # Lasted leather shoe from cross sections, open instep, low pointed toe.
 vv=[];ff=[];uu=[]
 sections=[(.13,.041,.062,.032),(.09,.055,.073,.045),(.04,.061,.075,.045),(-.02,.06,.068,.036),(-.09,.056,.055,.027),(-.15,.045,.047,.018),(-.20,.029,.04,.012),(-.225,.006,.037,.009)]
 for j,(y,width,zc,h) in enumerate(sections):
  for i in range(16):
   a=2*math.pi*i/16;x=s*.211+width*math.sin(a);z=zc+h*math.cos(a);z=max(.027,z)
   vv.append((x,y,z));uu.append((i/16,j/(len(sections)-1)))
 for j in range(len(sections)-1):
  for i in range(16):a=j*16+i;b=j*16+(i+1)%16;ff.append((a,b,b+16,a+16))
 ff.append(tuple(reversed(list(range(16)))));ff.append(tuple(range((len(sections)-1)*16,len(sections)*16)))
 shoe=mesh('Janissary146_LowShoe_'+side,vv,ff,leather,[{f'foot_{side}':1} for p in vv],uu)
 shoe.data.materials.append(solemat)
 for poly in shoe.data.polygons:
  if sum(shoe.data.vertices[i].co.z for i in poly.vertices)/len(poly.vertices)<.047:poly.material_index=1
# Simple sash clasp modeled as a single rounded rectangular plate, no ornate clutter.
v=[(-.018,-.163,1.102),(.018,-.163,1.102),(.021,-.163,1.108),(.021,-.163,1.127),(.015,-.163,1.132),(-.015,-.163,1.132),(-.021,-.163,1.127),(-.021,-.163,1.108)]
mesh('Janissary146_SashClasp',v,[tuple(range(8))],metal,[{'pelvis':1} for p in v],solid=.004)
# Bake a restrained gravity relaxation against the actual undergarments.
for mod in list(coat.modifiers):coat.modifiers.remove(mod)
relax_garment(coat)
coat.data.materials.append(liningmat);outer_count=len(coat.data.vertices)
mod=coat.modifiers.new('Tailored cloth thickness','SOLIDIFY');mod.thickness=.0045;mod.offset=-1;mod.use_even_offset=False;mod.material_offset=1;mod.material_offset_rim=1
bpy.context.view_layer.objects.active=coat;coat.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);coat.select_set(False)
arm=coat.modifiers.new('Janissary fitted skin','ARMATURE');arm.object=rig
# Barycentric transfer of the validated donor skin, upper garment only.
# This transfers numerical weights, never French uniform geometry or material.
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
points,tris,weights=donor_skin;tree=BVHTree.FromPolygons(points,tris,all_triangles=True)
for o in [coat,inner]:
 for vertex in o.data.vertices:
  if o==coat and vertex.index>=outer_count:continue
  p=vertex.co
  if p.z<=1.14 and abs(p.x)<=.3:continue
  hit,normal,idx,dist=tree.find_nearest(p)
  a,b,c=tris[idx];w=barycentric_transform(hit,points[a],points[b],points[c],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)))
  merged={}
  for vi,t in zip([a,b,c],w):
   for name,value in weights[vi].items():merged[name]=merged.get(name,0)+max(0,t)*value
  selected=sorted(merged.items(),key=lambda x:x[1],reverse=True)[:4];total=sum(x[1] for x in selected)
  for group in o.vertex_groups:group.remove([vertex.index])
  for name,amount in selected:
   if amount>1e-6:
    group=o.vertex_groups.get(name) or o.vertex_groups.new(name=name);group.add([vertex.index],amount/total,'REPLACE')
# Smooth the weight field on the continuous shoulder surface, then copy it
# exactly across the 4.5 mm cloth thickness. Independent inner/outer nearest
# projections can otherwise choose different bones and invert the lining.
adj=[set() for i in range(outer_count)]
for edge in coat.data.edges:
 a,b=edge.vertices
 if a<outer_count and b<outer_count:adj[a].add(b);adj[b].add(a)
def vw(o,i):return {o.vertex_groups[g.group].name:g.weight for g in o.data.vertices[i].groups}
field=[vw(coat,i) for i in range(outer_count)]
for iteration in range(3):
 updated=[]
 for i,original_w in enumerate(field):
  p=coat.data.vertices[i].co
  if not (.12<abs(p.x)<.47 and 1.24<p.z<1.62) or not adj[i]:updated.append(original_w);continue
  neighbor={}
  for q in adj[i]:
   for name,value in field[q].items():neighbor[name]=neighbor.get(name,0)+value/len(adj[i])
  merged=blend(original_w,neighbor,.48);chosen=sorted(merged.items(),key=lambda x:x[1],reverse=True)[:4];total=sum(x[1] for x in chosen);updated.append({n:v/total for n,v in chosen})
 field=updated
for i,w in enumerate(field):
 for vi in [i,i+outer_count]:
  for group in coat.vertex_groups:group.remove([vi])
  for name,amount in w.items():
   group=coat.vertex_groups.get(name) or coat.vertex_groups.new(name=name);group.add([vi],amount,'REPLACE')
relax_stats['upperSkinMethod']='Barycentric weights from validated French Jacket, max four influences; geometry excluded'
# Narrow folded facings along the open front, preserving the same body weights.
for side,sig in [('l',1),('r',-1)]:
 vv=[];ff=[];uu=[];ww=[]
 for j,(z,rx,ry,gap) in enumerate(rows):
  for k in range(3):
   aidx=j*(N+1)+(0 if side=='l' else N);bidx=aidx+(1 if side=='l' else -1)
   p=coat.data.vertices[aidx].co.lerp(coat.data.vertices[bidx].co,k*.38);p.y-=.004
   vv.append(tuple(p));uu.append((k/2,j/(len(rows)-1)))
   an={coat.vertex_groups[g.group].name:g.weight for g in coat.data.vertices[aidx].groups};bn={coat.vertex_groups[g.group].name:g.weight for g in coat.data.vertices[bidx].groups};merged=blend(an,bn,k*.38);chosen=sorted(merged.items(),key=lambda x:x[1],reverse=True)[:4];total=sum(q[1] for q in chosen);ww.append({n:w/total for n,w in chosen})
 for j in range(len(rows)-1):
  for k in range(2):a=j*3+k;ff.append((a,a+1,a+4,a+3))
 mesh('Janissary146_FrontFacing_'+side,vv,ff,liningmat,ww,uu,0)
# Remove armhole grid points not used by any face, retaining stitched boundaries.
for o in made:
 bm=bmesh.new();bm.from_mesh(o.data);loose=[v for v in bm.verts if not v.link_faces]
 if loose:bmesh.ops.delete(bm,geom=loose,context='VERTS')
 bm.to_mesh(o.data);bm.free()
# New clothes share an atlas channel; donor head/hands/eyes never enter this operation.
for o in bpy.context.selected_objects:o.select_set(False)
for o in made:
 o.data.uv_layers.new(name='AtlasUV146');o.data.uv_layers.active_index=len(o.data.uv_layers)-1;o.select_set(True)
bpy.context.view_layer.objects.active=coat;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.003)
bpy.ops.uv.pack_islands(rotate=True,margin=.003)
bpy.ops.object.mode_set(mode='OBJECT')
# Imported collision materials/images are unused and omitted from the editable deliverable.
for m in list(bpy.data.materials):
 if m.users==0:bpy.data.materials.remove(m)
for me in list(bpy.data.meshes):
 if me.users==0:bpy.data.meshes.remove(me)
for im in list(bpy.data.images):
 if im.users==0:bpy.data.images.remove(im)
# Save clean editing file at original rest pose, external images only.
for o in original:assert digest(o)==original_hashes[o.name]
for im in bpy.data.images:
 if im.source=='FILE':im.filepath=bpy.path.relpath(bpy.path.abspath(im.filepath),start=str(OUT))
for o in bpy.context.selected_objects:o.select_set(False)
coat.select_set(True);bpy.context.view_layer.objects.active=coat
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'JanissaryClothed146.blend'))
# Diagnostic camera/lighting exist only during renders, not in the editable model.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.resolution_x=760;scene.render.resolution_y=980;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Garment review world');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.32,.36,.4,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.35;scene.view_settings.view_transform='AgX'
def area(name,loc,energy,size,target):
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.name=name;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-3,-4,5),500,4,(0,0,1));area('Cool fill',(3,-2,3),250,3,(0,0,1));area('Rim',(1,3,4),500,3,(0,0,1))
# Ground is review staging only.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,.018));ground=bpy.context.object;ground.name='Review stage';gm=material('Review neutral ground',(.14,.155,.16));ground.data.materials.append(gm)
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=2.24

def reset():
 for pb in rig.pose.bones:pb.matrix_basis.identity()
 bpy.context.view_layer.update()
def aim(bone,child,target):
 pb=rig.pose.bones[bone];end=rig.pose.bones[child]
 v=(rig.matrix_world@end.head)-(rig.matrix_world@pb.head);q=v.rotation_difference(Vector(target).normalized())
 wm=rig.matrix_world@pb.matrix;wm= q.to_matrix().to_4x4() @ wm
 # Keep rotation pivot at current head.
 wm.translation=rig.matrix_world@pb.head
 pb.matrix=rig.matrix_world.inverted()@wm;bpy.context.view_layer.update()
import importlib.util
spec=importlib.util.spec_from_file_location('measured146',P/'SourceAssets/CharacterImportReview/146/apply_unity_pose146.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);measured=module.MeasuredPoses(rig);pose_receipts=[]
def pose(kind):
 reset()
 if kind in ['walk','raise','reload','melee']:
  key={'walk':('Move','Common',.25),'raise':('PreparingAttack','Ranged',1),'reload':('Reloading','Ranged',.5),'melee':('Fire','Melee',.5)}[kind]
  pose_receipts.append(measured.apply(*key));return
 if kind in ['neutral','walk']:
  for side,s in [('l',1),('r',-1)]:
   aim('upperarm_'+side,'lowerarm_'+side,(s*.10,.015,-.27));aim('lowerarm_'+side,'hand_'+side,(s*.03,-.045,-.28))
 if kind=='walk':
  aim('thigh_l','calf_l',(.04,-.18,-.40));aim('calf_l','foot_l',(.04,.08,-.43));aim('thigh_r','calf_r',(-.04,.15,-.42));aim('calf_r','foot_r',(-.05,.04,-.43))
 if kind=='raise':
  aim('upperarm_l','lowerarm_l',(.15,-.20,-.12));aim('lowerarm_l','hand_l',(-.12,-.22,.10))
  aim('upperarm_r','lowerarm_r',(-.16,-.16,-.07));aim('lowerarm_r','hand_r',(.17,-.15,.13))
 bpy.context.view_layer.update()
shots=[('neutral-front','neutral',(0,-5,1.3)),('neutral-side','neutral',(5,-.3,1.3)),('neutral-back','neutral',(0,5,1.3)),('walk','walk',(3,-5,1.4)),('raised-arms','raise',(2.5,-5,1.45)),('actual-reload','reload',(2.5,-5,1.45)),('actual-melee','melee',(2.5,-5,1.45))]
for name,kind,loc in shots:
 pose(kind);cam.location=loc;cam.rotation_euler=(Vector((0,0,.98))-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
reset()
report={'status':'VISUAL_REVIEW_REQUIRED','source':str(BASE.relative_to(P)),'sourceSha256':source_sha,'sourceUnchanged':hashlib.sha256(BASE.read_bytes()).hexdigest()==source_sha,'headHandsEyesUnchanged':{o.name:digest(o)==original_hashes[o.name] for o in original},'actualAnimationPoseChecks':pose_receipts,'offlineDrape':relax_stats,'rigBones':len(rig.data.bones),'clothing':[],'notes':['Entire new garment geometry. French jacket and trousers are not imported into output.','Long coat shoulder and sleeve share vertex boundary; front split remains open.','UVs and fabric/leather materials authored independently of source French atlas.','Natural standing plus four measured game animation key poses; original rig rest/pose preserved in saved file.']}
for o in made:
 o.data.calc_loop_triangles();report['clothing'].append({'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'uv':o.data.uv_layers.active.name,'materials':[m.name for m in o.data.materials]})
report['clothingTriangles']=sum(x['triangles'] for x in report['clothing']);report['totalTriangles']=report['clothingTriangles']+6298
(OUT/'clothing-report.json').write_text(json.dumps(report,indent=2));print('CLOTHING_REPORT',json.dumps(report))
