"""Author a French 1717-form flintlock musket from new geometry and maps.

Visual structure: Musee de l Armee M 996.541, photographed museum specimen.
No engineering model, scanned geometry, museum image textures, or firearm parts
from another game asset are used. Blender +Y = muzzle, +Z = top, +X = lock side.
Run Blender -b -t 2 --disable-autoexec --python-exit-code 1 --python this_file.py
"""
import hashlib
import json
import math
import struct
import zlib
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / "Builds/AssetResearch148/Musket"
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 40
scene.cycles.use_denoising = True
scene.render.threads_mode = "FIXED"
scene.render.threads = 2
scene.view_settings.view_transform = "AgX"


def png(path, rgba):
    """Write deterministic authored RGBA pixels without a texture dependency."""
    a = np.ascontiguousarray(rgba, dtype=np.uint8)
    h, w, _ = a.shape
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    rows = b"".join(b"\0" + row.tobytes() for row in a)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(rows, 8)) + chunk(b"IEND", b""))


def textures(size=1024):
    u, v = np.meshgrid(np.linspace(0, 1, size), np.linspace(1, 0, size))
    rng = np.random.default_rng(148)
    fine = rng.random((size, size))
    wave = v + .012 * np.sin(u * 18 + v * 7) + .004 * np.sin(u * 39 + v * 19)
    grain = np.sin(wave * 360) * .5 + .5
    pores = (np.sin(wave * 1140 + np.sin(u * 48)) * .5 + .5) ** 12
    broad = np.sin(wave * 35 + u * 2) * .5 + .5
    wood = np.stack([.27 + .07 * broad + .026 * grain - .04 * pores,
                     .125 + .045 * broad + .016 * grain - .026 * pores,
                     .049 + .024 * broad + .010 * grain - .014 * pores], axis=-1)
    wood += (fine[..., None] - .5) * .018
    steel_grain = .5 + .5 * np.sin(v * 720 + .16 * np.sin(u * 180))
    steel_noise = .5 + .5 * np.sin(u * 91 + np.sin(v * 54))
    steel = np.stack([.30 + .035 * steel_noise, .315 + .035 * steel_noise,
                      .33 + .035 * steel_noise], axis=-1)
    steel += (fine[..., None] - .5) * .025 + (steel_grain[..., None] - .5) * .015
    color = np.where((u < .70)[..., None], wood, steel)
    color = np.where((u > .97)[..., None], (.20 + fine[..., None] * .06), color)
    height = np.where(u < .70, grain * .08 - pores * .13 + fine * .025,
                      steel_grain * .018 + fine * .018)
    gy, gx = np.gradient(height)
    normal = np.stack([-gx * 2.5, gy * 2.5, np.ones_like(u)], axis=-1)
    normal /= np.linalg.norm(normal, axis=-1)[..., None]
    rough = np.where(u < .70, .62 + broad * .09 + pores * .04, .45 + steel_noise * .10)
    rough = np.where(u > .97, .82, rough)
    metallic = np.where((u >= .70) & (u <= .97), .88, 0)
    alpha = np.ones_like(u)
    maps = {
        "FrenchMusket148Albedo.png": np.dstack([color, alpha]),
        "FrenchMusket148Normal.png": np.dstack([normal * .5 + .5, alpha]),
        "FrenchMusket148MetalSmooth.png": np.dstack([metallic, np.zeros_like(u),
                                                     np.zeros_like(u), 1 - rough]),
    }
    for name, data in maps.items():
        png(OUT / name, np.clip(data * 255, 0, 255).astype(np.uint8))


textures()
images = {name: bpy.data.images.load(str(OUT / name)) for name in
          ("FrenchMusket148Albedo.png", "FrenchMusket148Normal.png", "FrenchMusket148MetalSmooth.png")}
images["FrenchMusket148Normal.png"].colorspace_settings.name = "Non-Color"
images["FrenchMusket148MetalSmooth.png"].colorspace_settings.name = "Non-Color"


def material(name):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes.get("Principled BSDF")
    for key, pos in [("FrenchMusket148Albedo.png", (-650, 300)),
                     ("FrenchMusket148Normal.png", (-650, 0)),
                     ("FrenchMusket148MetalSmooth.png", (-650, -270))]:
        node = nodes.new("ShaderNodeTexImage")
        node.image = images[key]
        node.name = key
        node.location = pos
    links.new(nodes["FrenchMusket148Albedo.png"].outputs["Color"], shader.inputs["Base Color"])
    normal = nodes.new("ShaderNodeNormalMap")
    normal.inputs["Strength"].default_value = .55
    links.new(nodes["FrenchMusket148Normal.png"].outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], shader.inputs["Normal"])
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(nodes["FrenchMusket148MetalSmooth.png"].outputs["Color"], channels.inputs["Color"])
    links.new(channels.outputs["Red"], shader.inputs["Metallic"])
    inverse = nodes.new("ShaderNodeMath")
    inverse.operation = "SUBTRACT"
    inverse.inputs[0].default_value = 1
    links.new(nodes["FrenchMusket148MetalSmooth.png"].outputs["Alpha"], inverse.inputs[1])
    links.new(inverse.outputs[0], shader.inputs["Roughness"])
    return mat


WOOD, STEEL, FLINT = [material(n) for n in ("FrenchMusket148_DarkWood", "FrenchMusket148_Iron", "FrenchMusket148_Flint")]
parts = []


def mesh_object(name, vertices, faces, mat, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    mesh.materials.append(mat)
    for polygon in mesh.polygons:
        polygon.use_smooth = smooth
    parts.append(obj)
    return obj


def profile(name, yz, x, thickness, mat=STEEL, bevel=0):
    """A shaped side-profile extrusion, used for the lock and curved springs."""
    n = len(yz)
    vertices = [(xx, y, z) for xx in (x - thickness / 2, x + thickness / 2) for y, z in yz]
    faces = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    obj = mesh_object(name, vertices, faces, mat)
    if bevel:
        mod = obj.modifiers.new("Forged edge bevel", "BEVEL")
        mod.width, mod.segments = bevel, 1
        mod.affect = "EDGES"
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.modifier_apply(modifier=mod.name)
        obj.select_set(False)
    return obj


def tube_path(name, points, radii, sides=8, mat=STEEL, caps=True):
    verts, faces = [], []
    for i, center in enumerate(points):
        p = Vector(center)
        tangent = Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(0, i - 1)])
        tangent.normalize()
        ref = Vector((1, 0, 0)) if abs(tangent.x) < .8 else Vector((0, 1, 0))
        a = tangent.cross(ref).normalized()
        b = tangent.cross(a).normalized()
        for j in range(sides):
            angle = math.tau * j / sides
            verts.append(tuple(p + radii[i] * (math.cos(angle) * a + math.sin(angle) * b)))
    for i in range(len(points) - 1):
        for j in range(sides):
            k = i * sides + j
            nxt = i * sides + (j + 1) % sides
            faces.append((k, nxt, nxt + sides, k + sides))
    if caps:
        faces += [tuple(range(sides - 1, -1, -1)), tuple(range(len(verts) - sides, len(verts)))]
    return mesh_object(name, verts, faces, mat, True)


def rivet(name, x, y, z, r=.0035):
    return tube_path(name, [(x-.0015, y, z), (x+.0015, y, z), (x+.0022, y, z)],
                     [r, r, r*.68], sides=8)


# A continuous 1717 stock: broad dropped butt, narrow wrist, long slender fore-end.
# All dimensions are metres. The outline is authored from the museum side view;
# it is not a stretched Ottoman stock. The front part has a shallow barrel channel.
sections = [
    (-.347, -.069, .064, .026), (-.337, -.067, .064, .027),
    (-.310, -.060, .060, .0275), (-.275, -.049, .054, .027),
    (-.235, -.036, .047, .026), (-.195, -.024, .039, .0245),
    (-.155, -.015, .031, .022), (-.110, -.008, .025, .020),
    (-.065, -.003, .022, .0185), (-.025, -.001, .022, .018),
    (.015, .003, .023, .019), (.055, .014, .028, .022),
    (.090, .023, .029, .023), (.145, .028, .026, .022),
    (.210, .030, .023, .0205), (.280, .031, .021, .019),
    (.450, .033, .019, .0175), (.650, .035, .017, .016),
    (.850, .037, .015, .0145), (1.050, .039, .013, .013),
    (1.145, .040, .0115, .0117), (1.170, .040, .0105, .0107),
    (1.178, .040, .009, .0095),
]
# Round oval cross-sections use 16 angular samples, with top channel introduced
# only along the fore-end. The butt/wrist have uninterrupted rounded surfaces.
N = 16
vertices=[]
for y,z,h,w in sections:
    channel=max(0,min(1,(y-.035)/.10))
    for j in range(N):
        theta=math.tau*j/N
        sx,sz=math.cos(theta),math.sin(theta)
        top_indent=max(0,1-abs(sx)/.74)*max(0,sz)*.70*channel
        vertices.append((sx*w,y,z+(sz-top_indent)*h))
faces=[(i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j)
       for i in range(len(sections)-1) for j in range(N)]
faces += [tuple(range(N-1,-1,-1)),tuple(range(len(vertices)-N,len(vertices)))]
stock=mesh_object("Continuous curved French stock",vertices,faces,WOOD,True)
uv=stock.data.uv_layers.new(name="AuthoredUV")
for polygon in stock.data.polygons:
    side=polygon.index<N*(len(sections)-1)
    row=polygon.index%N
    for li in polygon.loop_indices:
        vi=stock.data.loops[li].vertex_index
        p=stock.data.vertices[vi].co
        if side:
            ring=vi%N
            along=row+(1 if ring==(row+1)%N else 0)
            uv.data[li].uv=(.015+(p.y+.35)/1.59*.66,.025+along/N*.95)
        else:
            centre=sections[0 if polygon.index==len(faces)-2 else -1][1]
            uv.data[li].uv=(.13+p.x*1.4,.5+(p.z-centre)*2)

# Slender barrel with a restrained flat-sided breech and a genuinely recessed bore.
# No enlarged rear receiver, bolt or cartridge action is present.
n=16
barrel_sections=[(.063,.019,True),(.088,.019,True),(.245,.0173,True),
                 (.300,.0163,False),(.610,.0147,False),(.940,.0130,False),
                 (1.215,.0119,False),(1.240,.0119,False),
                 (1.240,.00875,False),(1.195,.00875,False)]
verts=[]
for y,r,octagonal in barrel_sections:
    for j in range(n):
        theta=math.tau*j/n
        rr=r*(math.cos(math.pi/8) if octagonal and j%2 else 1)
        verts.append((math.sin(theta)*rr,y,.055+math.cos(theta)*rr))
faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)
       for i in range(len(barrel_sections)-1) for j in range(n)]
faces += [tuple(range(n-1,-1,-1)),tuple(range(len(verts)-n,len(verts)))]
barrel=mesh_object("1717 slender barrel and recessed muzzle",verts,faces,STEEL)
for p in barrel.data.polygons:p.use_smooth=2*n<=p.index<7*n or 8*n<=p.index<9*n
# A small tang sits into the stock behind the breech.
profile("Breech tang",[(-.018,.027),(-.013,.036),(.066,.061),(.085,.059),(.084,.049)],0,.009,bevel=.0005)

# Curved iron butt plate follows the oval stock face, maximum rear extent -.350.
verts=[]
for yy in (-.350,-.3465):
    for j in range(N):
        theta=math.tau*j/N
        verts.append((math.cos(theta)*.0265,yy,-.069+math.sin(theta)*.0646))
faces=[tuple(range(N-1,-1,-1)),tuple(range(N,2*N))]
faces += [(j,(j+1)%N,(j+1)%N+N,j+N) for j in range(N)]
mesh_object("Curved iron butt plate",verts,faces,STEEL,True)
# A long return tapers on the top of the butt rather than ending as a box.
profile("Butt plate upper return",[(-.347,-.0035),(-.306,.0015),(-.265,.0065),
                                   (-.253,.004),(-.268,.002),(-.310,-.002),(-.347,-.007)],0,.014)

# Under-barrel wooden ramrod, as visible in the museum specimen, and iron pipes.
tube_path("Wooden ramrod",[(0,.225,.003),(0,.580,.0105),(0,.925,.018),
                           (0,1.155,.0245),(0,1.172,.025),(0,1.180,.025)],
          [.0028,.0028,.003,.003,.0041,.0041],10,WOOD)
for idx,(y,z) in enumerate(((.390,.0065),(.760,.0144),(1.105,.0230))):
    tube_path("Ramrod pipe %d"%(idx+1),[(0,y-.012,z),(0,y-.010,z),
                                       (0,y+.010,z),(0,y+.012,z)],
              [.0049,.0053,.0053,.0049],10)
# Small stock pins secure the barrel; no later three-band silhouette is invented.
for y,z,w in ((.290,.035,.019),(.710,.038,.0155),(1.085,.043,.0126)):
    rivet("Fore-end pin right",w,y,z,.0021)
    rivet("Fore-end pin left",-w,y,z,.0021)

# French side lock: curved plate, swan-neck cock, jaws/flint, pan and raised frizzen.
# Main spring is internal; do not add the Ottoman external bridle/ball trigger.
profile("French rounded lock plate",[(-.033,.014),(-.036,.023),(-.024,.032),
    (.009,.037),(.051,.043),(.096,.047),(.147,.044),(.171,.036),
    (.173,.027),(.162,.019),(.123,.016),(.073,.014),(.020,.009),(-.015,.009)],
    .0232,.0048,bevel=.0008)
profile("French swan-neck cock",[(.041,.021),(.032,.025),(.027,.039),
    (.023,.056),(.010,.075),(.006,.087),(.012,.097),(.023,.100),
    (.037,.096),(.055,.091),(.059,.083),(.048,.080),(.024,.088),
    (.022,.083),(.029,.073),(.040,.056),(.047,.039),(.050,.028)],
    .0315,.0076,bevel=.0005)
profile("Cock upper jaw",[(.013,.107),(.025,.108),(.057,.100),
    (.060,.095),(.053,.093),(.021,.101),(.013,.102)],.0315,.0092,bevel=.0004)
profile("Clamped flint",[(.027,.095),(.045,.092),(.065,.087),
    (.066,.093),(.051,.098),(.030,.101)],.0315,.012,FLINT)
tube_path("Cock jaw screw",[(.0315,.020,.094),(.0315,.020,.115)], [.0026,.0026],8)
tube_path("Cock screw oval head",[(.028,.020,.115),(.035,.020,.115)], [.0052,.0052],10)
profile("Priming pan",[(.081,.047),(.082,.052),(.113,.053),
    (.123,.048),(.120,.043),(.095,.041)],.030,.018,bevel=.0005)
profile("Raised curved frizzen",[(.116,.049),(.118,.058),(.120,.088),
    (.131,.106),(.146,.116),(.149,.121),(.144,.122),(.132,.114),
    (.116,.103),(.110,.090),(.109,.062),(.105,.053)],.030,.014,bevel=.0005)
profile("Frizzen foot spring",[(.104,.027),(.139,.024),(.159,.029),
    (.165,.036),(.161,.038),(.156,.033),(.138,.029),(.106,.031)],.029,.0045)
for y,z,r in ((.039,.029,.0047),(.148,.032,.0035),(-.017,.023,.0028)):
    rivet("Slotted lock screw",.0373,y,z,r)
    # The narrow dark inset is geometric; no painted ornamental plate.
    profile("Lock screw slot",[(y-r*.55,z-.00055),(y+r*.55,z-.00055),
        (y+r*.55,z+.00055),(y-r*.55,z+.00055)],.040,.00025,FLINT)
# Opposite sideplate has rounded ends and two fixing screws.
profile("Opposite lock sideplate",[(-.015,.023),(-.009,.028),(.027,.032),
    (.095,.036),(.139,.035),(.145,.030),(.138,.025),(.094,.027),
    (.024,.025),(-.009,.018)],-.022,.0024,bevel=.0005)
for y,z in ((-.006,.023),(.132,.030)):rivet("Left lock fixing screw",-.025,y,z,.0035)

# Ordinary curved trigger blade inside a closed oblong guard, not a ball trigger.
profile("Curved trigger blade",[(.041,-.009),(.041,-.023),(.037,-.036),
    (.028,-.045),(.021,-.048),(.020,-.044),(.029,-.037),(.032,-.024),(.032,-.010)],0,.0045)
guard_pts=[(0,-.025,-.019),(0,-.028,-.032),(0,-.021,-.049),
    (0,-.005,-.058),(0,.027,-.061),(0,.065,-.058),(0,.088,-.049),
    (0,.100,-.034),(0,.101,-.014)]
tube_path("Closed curved trigger guard",guard_pts,[.0033]*len(guard_pts),8)
profile("Trigger guard rear tang",[(-.115,-.028),(-.107,-.031),
    (-.037,-.028),(-.021,-.021),(-.018,-.015),(-.032,-.019),(-.106,-.024)],0,.009)
profile("Trigger guard front tang",[(.097,-.016),(.104,-.007),(.155,.004),
    (.165,.003),(.159,.000),(.108,-.013)],0,.009)
profile("Front sight",[(1.190,.066),(1.192,.071),(1.207,.071),(1.211,.066)],0,.004)

def triangulate(obj):
    bm=bmesh.new();bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm,faces=bm.faces)
    bm.to_mesh(obj.data);bm.free();obj.data.update()


component_report=[]
for obj in parts:
    triangulate(obj)
    component_report.append({"name":obj.name,"triangles":len(obj.data.polygons)})
    if obj != stock:
        bpy.ops.object.select_all(action="DESELECT");obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(65),island_margin=.025)
        bpy.ops.object.mode_set(mode="OBJECT")
        for entry in obj.data.uv_layers.active.data:
            if obj.data.materials[0] == FLINT:entry.uv=(.974+entry.uv.x*.022,.025+entry.uv.y*.95)
            elif obj.data.materials[0] == WOOD:entry.uv=(.015+entry.uv.x*.66,.025+entry.uv.y*.95)
            else:entry.uv=(.715+entry.uv.x*.245,.025+entry.uv.y*.95)
        obj.data.uv_layers.active.name="AuthoredUV"

assert 2000 <= sum(p['triangles'] for p in component_report) <= 4000, component_report

# Three reusable meshes/material slots, retaining physically separate surfaces.
final=[]
groups=[(name,[obj for obj in parts if obj.data.materials[0]==mat]) for mat,name in
        [(WOOD,"FrenchMusket148_Stock"),(STEEL,"FrenchMusket148_Iron"),(FLINT,"FrenchMusket148_Flint")]]
for name,group in groups:
    bpy.ops.object.select_all(action="DESELECT")
    for obj in group:obj.select_set(True)
    bpy.context.view_layer.objects.active=group[0]
    if len(group)>1:bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name;obj.data.name=name
    final.append(obj)

root=bpy.data.objects.new("FrenchMusket148",None);scene.collection.objects.link(root)
for obj in final:obj.parent=root
markers={"GripRight":(0,0,0),"SupportLeft":(0,.280,.010),
         "Muzzle":(0,1.240,.055),"Butt":(0,-.350,-.069)}
for name,pos in markers.items():
    obj=bpy.data.objects.new(name,None);scene.collection.objects.link(obj)
    obj.location=pos;obj.empty_display_type="SPHERE";obj.empty_display_size=.009;obj.parent=root
root["source_reference"]="Musee de l Armee M 996.541: new French 1717-form game musket"
root["local_axes"]="Blender +Y muzzle, +Z top, +X lock side; right grip at origin"

mesh_report=[]
for obj in final:
    mesh=obj.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active
    degenerate=0;minimum=1e9
    for t in mesh.loop_triangles:
        p,q,r=[mesh.vertices[i].co for i in t.vertices]
        area=(q-p).cross(r-p).length_squared;minimum=min(minimum,area)
        a,b,c=[uv.data[i].uv for i in t.loops]
        if abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x))<1e-12:degenerate+=1
    assert minimum>0 and degenerate==0,(obj.name,minimum,degenerate)
    mesh_report.append({"name":obj.name,"vertices":len(mesh.vertices),"triangles":len(mesh.loop_triangles),
                        "degenerateUVTriangles":degenerate,"minimumCrossSquared":minimum})

bpy.ops.object.select_all(action="DESELECT")
for obj in [root]+list(root.children):obj.select_set(True)
bpy.context.view_layer.objects.active=root
bpy.ops.export_scene.fbx(filepath=str(OUT/"FrenchMusket148.fbx"),use_selection=True,
                        object_types={"MESH","EMPTY"},add_leaf_bones=False,bake_anim=False,
                        axis_forward="-Z",axis_up="Y",global_scale=1,apply_unit_scale=True,
                        use_mesh_modifiers=True,use_tspace=True,path_mode="RELATIVE",embed_textures=False)

# Neutral studio previews: no museum image pixels are used by the authored maps.
world=bpy.data.worlds.new("Neutral studio");scene.world=world;world.use_nodes=True
world.node_tree.nodes["Background"].inputs[0].default_value=(.34,.38,.42,1)
world.node_tree.nodes["Background"].inputs[1].default_value=.65


def aim(obj,target):obj.rotation_euler=(Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()


for name,pos,power,size in [("Key",(1.5,.0,2),160,1.4),("Rim",(-1,.7,1.5),190,1.1),
                             ("Fill",(.8,1.6,.8),90,1.4)]:
    data=bpy.data.lights.new(name,"AREA");data.energy=power;data.shape="DISK";data.size=size
    obj=bpy.data.objects.new(name,data);scene.collection.objects.link(obj);obj.location=pos;aim(obj,(0,.4,0))
cam_data=bpy.data.cameras.new("ReviewCamera");cam=bpy.data.objects.new("ReviewCamera",cam_data)
scene.collection.objects.link(cam);scene.camera=cam;cam_data.type="ORTHO"
scene.render.image_settings.file_format="PNG"
scene.render.resolution_percentage=100
for name,position,target,scale,res in [
    ("side",(2,.445,.08),(0,.445,.005),1.77,(1800,600)),
    ("three-quarter",(1.8,1.5,1.00),(0,.445,.015),1.72,(1700,850)),
    ("lock-detail",(.60,-.12,.20),(0,.055,.028),.32,(1300,900)),
]:
    cam.location=position;aim(cam,target);cam_data.ortho_scale=scale
    scene.render.resolution_x,scene.render.resolution_y=res
    scene.render.filepath=str(OUT/(name+".png"));bpy.ops.render.render(write_still=True)

for image in images.values():image.filepath="//"+Path(image.filepath).name
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"FrenchMusket148.blend"),relative_remap=False,compress=True)
points=[obj.matrix_world@v.co for obj in final for v in obj.data.vertices]
report={"status":"PASS","triangles":sum(x['triangles'] for x in mesh_report),"meshes":mesh_report,
        "componentTriangles":component_report,"materialCount":3,"units":"metres",
        "boundsMin":[min(p[i] for p in points) for i in range(3)],
        "boundsMax":[max(p[i] for p in points) for i in range(3)],
        "blenderAxes":{"muzzle":"+Y","top":"+Z","lock":"+X"},
        "fbxExport":{"forward":"-Z","up":"Y","globalScale":1},
        "markersBlender":markers,
        "markersUnityExpected":{k:(v[0],v[2],v[1]) for k,v in markers.items()},
        "unityStatus":"Not imported here; verify named markers on root import",
        "sourceReference":"https://www.musee-armee.fr/fileadmin/user_upload/Documents/Support-Visite-Fiches-Objets/Fiches-Louis-XIV-Napo-Bonaparte/MA_fusil-1717.pdf",
        "interpretation":"1.59 m French 1717 museum-form game musket; continuous stock, French flintlock and guarded trigger; no bayonet",
        "maps":{"albedo":"FrenchMusket148Albedo.png","normalOpenGL":"FrenchMusket148Normal.png",
                "metallicR_smoothnessA":"FrenchMusket148MetalSmooth.png"},
        "textureSize":[1024,1024],"geometryOrigin":"New authored geometry and UV; no imported gun meshes",
        "sha256":{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in OUT.iterdir()
                  if p.suffix in (".blend",".fbx",".png")}}
(OUT/"asset-audit.json").write_text(json.dumps(report,indent=2)+"\n")
# Explicit engine handoff is emitted on each rebuild beside the binary asset.
(OUT/"material-bindings.json").write_text(json.dumps({'shaderTarget': 'Universal Render Pipeline/Lit', 'materials': ['FrenchMusket148_DarkWood', 'FrenchMusket148_Iron', 'FrenchMusket148_Flint'], 'allMaterialsUseSameAtlas': True, 'BaseMap': {'file': 'FrenchMusket148Albedo.png', 'sRGB': True}, 'BumpMap': {'file': 'FrenchMusket148Normal.png', 'sRGB': False, 'convention': 'OpenGL tangent-space +Y', 'importType': 'NormalMap'}, 'MetallicGlossMap': {'file': 'FrenchMusket148MetalSmooth.png', 'sRGB': False, 'metallicChannel': 'R', 'smoothnessChannel': 'A'}, 'properties': {'_BaseColor': [1, 1, 1, 1], '_BumpScale': 0.55, '_Metallic': 1, '_Smoothness': 1, '_SmoothnessTextureChannel': 0, '_Surface': 0, '_Cull': 2, '_AlphaClip': 0}, 'textureSize': [1024, 1024], 'atlasRegions': {'ironU': [0.715, 0.96], 'flintU': [0.974, 0.996], 'woodU': [0.015, 0.67]}, 'fbxMaterialNote': 'The FBX carries simple material slots and maps; use these explicit URP bindings for the packed metallic/smoothness texture.'},indent=2)+"\n")
(OUT/"attachment-markers.json").write_text(json.dumps({'rootObject': 'FrenchMusket148', 'attachToBone': 'hand_r', 'units': 'metres', 'blenderAxes': {'muzzle': '+Y', 'up': '+Z', 'lockSide': '+X'}, 'canonicalUnityAxes': {'muzzle': '+Z', 'up': '+Y', 'lockSide': '+X'}, 'canonicalUnity': {'GripRight': [0, 0, 0], 'SupportLeft': [0, 0.01, 0.28], 'Muzzle': [0, 0.055, 1.24], 'Butt': [0, -0.069, -0.35]}, 'markerMeaning': {'GripRight': 'centre of rounded wrist grip', 'SupportLeft': 'actual lower fore-end surface at y=.280m in Blender', 'Muzzle': 'barrel bore centre on real forward rim', 'Butt': 'rear iron butt plate centre'}, 'mechanics': 'Static flintlock prop. Front-loading animation uses the actual Muzzle marker. No bayonet; melee contact uses Butt.', 'readback': 'fbx-readback.json'},indent=2)+"\n")
print("FRENCH_MUSKET148_PASS",report['triangles'],"triangles")
