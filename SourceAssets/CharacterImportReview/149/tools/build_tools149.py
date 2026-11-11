"""Original work equipment, metre-scale grips at the origin; Blender background, 2 threads."""
import bpy, bmesh, math, json, hashlib, struct, zlib
import numpy as np
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / 'Builds/AssetResearch149/Tools'
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.view_settings.view_transform = 'AgX'

def png(path, values):
    a = np.ascontiguousarray(np.clip(values * 255, 0, 255).astype(np.uint8))
    h, w, _ = a.shape
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    rows = b''.join(b'\0' + row.tobytes() for row in a)
    path.write_bytes(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
                     + chunk(b'IDAT', zlib.compress(rows, 8)) + chunk(b'IEND', b''))

size = 1024
u, v = np.meshgrid(np.linspace(0, 1, size), np.linspace(1, 0, size))
noise = np.random.default_rng(149).random((size, size)) - .5
grain = np.sin((u + .009 * np.sin(v * 24)) * 310)
wash = np.sin(u * 22 + np.sin(v * 9))
wood = np.stack([.31 + .05 * wash + .025 * grain, .20 + .035 * wash + .016 * grain, .103 + .023 * wash + .009 * grain], -1)
iron = np.stack([.235 + .025 * wash, .253 + .024 * wash, .263 + .022 * wash], -1)
wicker = np.stack([.52 + .045 * wash, .366 + .034 * wash, .175 + .025 * wash], -1)
leather = np.stack([.145 + .025 * wash, .083 + .018 * wash, .036 + .012 * wash], -1)
col = np.where((u < .5)[..., None], wood, iron)
col = np.where((v > .5)[..., None], np.where((u < .5)[..., None], wicker, leather), col)
col += noise[..., None] * .018
height = np.where(v > .5, .07 * np.sin(v * 240) + .025 * grain, .03 * grain)
gy, gx = np.gradient(height)
normal = np.stack([-gx * 2, gy * 2, np.ones_like(u)], -1)
normal /= np.linalg.norm(normal, axis=-1)[..., None]
metal = ((u > .5) & (v < .5)).astype(float) * .82
smooth = np.where(metal > 0, .28, np.where(v > .5, .12, .20))
for name, data in {'Albedo':np.dstack([col, np.ones_like(u)]), 'Normal':np.dstack([normal*.5+.5, np.ones_like(u)]),
                   'MetalSmooth':np.dstack([metal, np.zeros_like(u), np.zeros_like(u), smooth])}.items():
    png(OUT / ('WorkerTools149_' + name + '.png'), data)

mat = bpy.data.materials.new('WorkerTools149_Atlas')
mat.use_nodes = True
nodes, links = mat.node_tree.nodes, mat.node_tree.links
shader = nodes.get('Principled BSDF')
maps = {}
for suffix in ['Albedo', 'Normal', 'MetalSmooth']:
    node = nodes.new('ShaderNodeTexImage')
    node.image = bpy.data.images.load(str(OUT / ('WorkerTools149_' + suffix + '.png')))
    if suffix != 'Albedo': node.image.colorspace_settings.name = 'Non-Color'
    maps[suffix] = node
links.new(maps['Albedo'].outputs['Color'], shader.inputs['Base Color'])
n = nodes.new('ShaderNodeNormalMap'); n.inputs['Strength'].default_value=.55
links.new(maps['Normal'].outputs['Color'], n.inputs['Color']); links.new(n.outputs['Normal'], shader.inputs['Normal'])
sep = nodes.new('ShaderNodeSeparateColor'); links.new(maps['MetalSmooth'].outputs['Color'],sep.inputs['Color'])
links.new(sep.outputs['Red'],shader.inputs['Metallic'])
inverse = nodes.new('ShaderNodeMath'); inverse.operation='SUBTRACT'; inverse.inputs[0].default_value=1
links.new(maps['MetalSmooth'].outputs['Alpha'],inverse.inputs[1]);links.new(inverse.outputs[0],shader.inputs['Roughness'])

regions = {'wood':(.02,.48,.02,.48), 'iron':(.52,.98,.02,.48), 'wicker':(.02,.48,.52,.98), 'leather':(.52,.98,.52,.98)}
groups = {}
def mesh(name, vs, fs, surface, parent, smooth=False, bevel=0):
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update()
    o=bpy.data.objects.new(name,me);scene.collection.objects.link(o);o.parent=parent;me.materials.append(mat)
    bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free()
    if bevel:
        mod=o.modifiers.new('Worn forged edges','BEVEL');mod.width=bevel;mod.segments=2
        bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
    uv=me.uv_layers.new(name='ToolUV149');u0,u1,v0,v1=regions[surface]
    for p in me.polygons:
        p.use_smooth=smooth
        axis=max(range(3),key=lambda a:abs(p.normal[a]))
        for li in p.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co
            a,b=(co.y,co.z) if axis==0 else (co.x,co.z) if axis==1 else (co.x,co.y)
            # Keep UV interiors inside their atlas quadrant; longitudinal fibres follow Z.
            uv.data[li].uv=(u0+(u1-u0)*(.5+a*.75),v0+(v1-v0)*(.5+b*.47))
    groups[parent.name].append(o)
    return o

def tube(name, points, radii, surface, parent, sides=10):
    ps=[Vector(p) for p in points];vs=[];fs=[]
    for i,p in enumerate(ps):
        tangent=(ps[min(i+1,len(ps)-1)]-ps[max(i-1,0)]).normalized()
        ref=Vector((1,0,0)) if abs(tangent.x)<.8 else Vector((0,1,0))
        a=tangent.cross(ref).normalized();b=tangent.cross(a).normalized()
        for k in range(sides):
            ang=math.tau*k/sides;vs.append(tuple(p+radii[i]*(a*math.cos(ang)+b*math.sin(ang))))
    for i in range(len(ps)-1):
        for k in range(sides):
            j=i*sides+k;l=i*sides+(k+1)%sides;fs.append((j,l,l+sides,j+sides))
    fs.extend([tuple(range(sides-1,-1,-1)),tuple(range(len(vs)-sides,len(vs)))])
    return mesh(name,vs,fs,surface,parent,True)

def profile(name, xz, depth, surface, parent, bevel=.003):
    n=len(xz);vs=[(x,y,z) for y in [-depth/2,depth/2] for x,z in xz]
    fs=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    fs.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    return mesh(name,vs,fs,surface,parent,False,bevel)

roots=[]
for name in ['Axe','Pick','Hammer','Basket']:
    o=bpy.data.objects.new('Tool'+name+'149',None);scene.collection.objects.link(o);groups[o.name]=[];roots.append(o)
axe,pick,hammer,basket=roots
tube('Axe curved ash haft',[(0,0,-.29),(-.010,0,-.25),(-.014,0,-.12),(0,0,.06),(.015,0,.26),(.009,0,.44)], [.028,.024,.021,.020,.024,.025],'wood',axe,12)
profile('Axe wedge and forged poll',[(-.063,.376),(-.067,.474),(.026,.482),(.090,.478),(.175,.522),(.236,.548),(.250,.379),(.172,.363),(.086,.392),(.025,.376)],.064,'iron',axe,.004)
profile('Axe sharpened bevel',[(.223,.544),(.250,.548),(.265,.379),(.243,.374)],.014,'iron',axe,.001)
tube('Pick hickory haft',[(0,0,-.32),(0,0,-.25),(.008,0,.18),(0,0,.46)],[.026,.023,.022,.026],'wood',pick,12)
tube('Pick forged curved points',[(-.30,0,.285),(-.24,0,.36),(-.12,0,.438),(0,0,.46),(.14,0,.447),(.26,0,.401),(.34,0,.34)],[.006,.015,.024,.039,.028,.018,.004],'iron',pick,10)
tube('Hammer ash grip',[(0,0,-.12),(.006,0,-.08),(.007,0,.07),(0,0,.22)],[.025,.022,.017,.020],'wood',hammer,12)
profile('Forged hammer head',[(-.111,.184),(-.116,.246),(-.069,.253),(-.041,.246),(.043,.246),(.098,.232),(.137,.214),(.133,.195),(.084,.208),(.046,.208),(.034,.184)],.057,'iron',hammer,.004)

# Open carrying basket. Actual curved wall, bottom, a bound lip and a single arched handle.
def basket_ring(z,rx,ry):return [(rx*math.cos(math.tau*i/32),ry*math.sin(math.tau*i/32),z) for i in range(32)]
vs=[]
for z,rx,ry in [(-.255,.126,.095),(-.231,.144,.107),(-.145,.169,.121),(-.070,.177,.127),(-.070,.164,.114),(-.148,.156,.108),(-.239,.128,.091)]:vs+=basket_ring(z,rx,ry)
fs=[]
for j in range(6):
    for i in range(32):k=j*32+i;l=j*32+(i+1)%32;fs.append((k,l,l+32,k+32))
fs.extend([tuple(range(31,-1,-1)),tuple(range(192,224))])
mesh('Basket woven vessel',vs,fs,'wicker',basket,True)
def basket_wall(z):
    knots=[(-.255,.126,.095),(-.231,.144,.107),(-.145,.169,.121),(-.070,.177,.127)]
    for a,b in zip(knots,knots[1:]):
        if z<=b[0]:
            t=max(0,min(1,(z-a[0])/(b[0]-a[0])))
            return (a[1]+(b[1]-a[1])*t+.002,a[2]+(b[2]-a[2])*t+.002)
    return (.179,.129)
for row in range(8):
    z=-.226+row*.022;rx,ry=basket_wall(z)
    points=[(rx*math.cos(math.tau*i/32),ry*math.sin(math.tau*i/32),z) for i in range(33)]
    tube('Basket horizontal weave '+str(row),points,[.0038]*33,'wicker',basket,4)
for i in range(20):
    angle=math.tau*i/20;points=[]
    for j in range(7):
        z=-.232+j*.0265;ripple=.002*math.sin(j*math.pi+i*math.pi)
        rx,ry=basket_wall(z);points.append(((rx+ripple)*math.cos(angle),(ry+ripple)*math.sin(angle),z))
    tube('Basket vertical weave '+str(i),points,[.003]*7,'wicker',basket,4)
tube('Basket bound lip',[(.177*math.cos(math.tau*i/32),.127*math.sin(math.tau*i/32),-.070) for i in range(33)],[.008]*33,'leather',basket,8)
tube('Basket carrying handle',[(.176*math.cos(math.pi*i/16),0,-.07+.071*math.sin(math.pi*i/16)) for i in range(17)],[.009]*17,'wicker',basket,8)

report={'status':'AUTHORED','origin':'Original project geometry and procedural texture atlas; no downloaded tool models','toolCoordinates':'Metres. Blender +Z shaft/handle up, +X blade. Grip marker at local origin; basket held at the top of its handle. FBX forward=-Z/up=Y.','tools':[]}
for root in roots:
    bpy.ops.object.select_all(action='DESELECT')
    for o in groups[root.name]:o.select_set(True)
    bpy.context.view_layer.objects.active=groups[root.name][0];bpy.ops.object.join()
    o=bpy.context.object;o.name=root.name+'_Mesh';o.data.name=o.name;o.data.calc_loop_triangles()
    for label, location in [('Grip0',(0,0,0)),('HandleUp',(0,0,.1)),('BladeOut',(.1,0,0))]:
        marker=bpy.data.objects.new(label,None);scene.collection.objects.link(marker);marker.parent=root;marker.location=location
    pts=[tuple(o.matrix_local@v.co) for v in o.data.vertices]
    report['tools'].append({'name':root.name,'mesh':o.name,'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices),'boundsMin':[min(p[a] for p in pts) for a in range(3)],'boundsMax':[max(p[a] for p in pts) for a in range(3)]})

blend=OUT/'WorkerTools149.blend';bpy.ops.wm.save_as_mainfile(filepath=str(blend))
bpy.ops.object.select_all(action='DESELECT')
for root in roots:
    root.select_set(True)
    for child in root.children:child.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'WorkerTools149.fbx'),use_selection=True,object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,add_leaf_bones=False)
report['blendSha256']=hashlib.sha256(blend.read_bytes()).hexdigest()
report['fbxSha256']=hashlib.sha256((OUT/'WorkerTools149.fbx').read_bytes()).hexdigest()
(OUT/'authored.json').write_text(json.dumps(report,indent=2)+'\n')

# Contact sheet uses the same scale for axe/pick/hammer; basket shows its open interior.
for root,x in zip(roots,[-.78,-.25,.26,.74]):root.location=(x,0,.38 if root!=basket else .28)
world=bpy.data.worlds.new('Tool studio');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.18,.18,1);scene.world=world
for name,power,location,diameter in [('Key',340,(-2,-3,3),3),('Fill',180,(2,-1,1.6),2),('Rim',220,(0,2,2),2)]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=diameter;o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=location;o.rotation_euler=(Vector((0,0,.45))-o.location).to_track_quat('-Z','Y').to_euler()
camera=bpy.data.objects.new('Preview',bpy.data.cameras.new('Preview'));scene.collection.objects.link(camera);camera.location=(1.5,-3.5,1.65);camera.rotation_euler=(Vector((0,0,.45))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=2.25;scene.camera=camera
scene.render.resolution_x=1400;scene.render.resolution_y=800;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=str(OUT/'tools-preview.png');bpy.ops.render.render(write_still=True)
print(json.dumps(report))
