"""Author a restrained Ottoman miquelet game prop from new geometry and maps.

Visual structure: V&A M.49-1946, 17th century, mounts 1703–1730.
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
OUT = ROOT / "Builds/AssetResearch146/Miquelet"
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
    rng = np.random.default_rng(146)
    fine = rng.random((size, size))
    wave = v + .012 * np.sin(u * 18 + v * 7) + .004 * np.sin(u * 39 + v * 19)
    grain = np.sin(wave * 360) * .5 + .5
    pores = (np.sin(wave * 1140 + np.sin(u * 48)) * .5 + .5) ** 12
    broad = np.sin(wave * 35 + u * 2) * .5 + .5
    wood = np.stack([.33 + .09 * broad + .035 * grain - .05 * pores,
                     .18 + .065 * broad + .020 * grain - .032 * pores,
                     .085 + .035 * broad + .012 * grain - .018 * pores], axis=-1)
    wood += (fine[..., None] - .5) * .018
    steel_grain = .5 + .5 * np.sin(v * 720 + .16 * np.sin(u * 180))
    steel_noise = .5 + .5 * np.sin(u * 91 + np.sin(v * 54))
    steel = np.stack([.23 + .035 * steel_noise, .25 + .035 * steel_noise,
                      .27 + .035 * steel_noise], axis=-1)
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
        "MiqueletAlbedo.png": np.dstack([color, alpha]),
        "MiqueletNormal.png": np.dstack([normal * .5 + .5, alpha]),
        "MiqueletMetallicSmoothness.png": np.dstack([metallic, np.zeros_like(u),
                                                     np.zeros_like(u), 1 - rough]),
    }
    for name, data in maps.items():
        png(OUT / name, np.clip(data * 255, 0, 255).astype(np.uint8))


textures()
images = {name: bpy.data.images.load(str(OUT / name)) for name in
          ("MiqueletAlbedo.png", "MiqueletNormal.png", "MiqueletMetallicSmoothness.png")}
images["MiqueletNormal.png"].colorspace_settings.name = "Non-Color"
images["MiqueletMetallicSmoothness.png"].colorspace_settings.name = "Non-Color"


def material(name):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes.get("Principled BSDF")
    for key, pos in [("MiqueletAlbedo.png", (-650, 300)),
                     ("MiqueletNormal.png", (-650, 0)),
                     ("MiqueletMetallicSmoothness.png", (-650, -270))]:
        node = nodes.new("ShaderNodeTexImage")
        node.image = images[key]
        node.name = key
        node.location = pos
    links.new(nodes["MiqueletAlbedo.png"].outputs["Color"], shader.inputs["Base Color"])
    normal = nodes.new("ShaderNodeNormalMap")
    normal.inputs["Strength"].default_value = .55
    links.new(nodes["MiqueletNormal.png"].outputs["Color"], normal.inputs["Color"])
    links.new(normal.outputs["Normal"], shader.inputs["Normal"])
    channels = nodes.new("ShaderNodeSeparateColor")
    links.new(nodes["MiqueletMetallicSmoothness.png"].outputs["Color"], channels.inputs["Color"])
    links.new(channels.outputs["Red"], shader.inputs["Metallic"])
    inverse = nodes.new("ShaderNodeMath")
    inverse.operation = "SUBTRACT"
    inverse.inputs[0].default_value = 1
    links.new(nodes["MiqueletMetallicSmoothness.png"].outputs["Alpha"], inverse.inputs[1])
    links.new(inverse.outputs[0], shader.inputs["Roughness"])
    return mat


WOOD, STEEL, FLINT = [material(n) for n in ("Miquelet146_Walnut", "Miquelet146_Iron", "Miquelet146_Flint")]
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


# Continuous stock, wrist and fore-end: one closed loft, not assembled boxes.
sections = [
    (-.317, -.075, .052, .027), (-.305, -.071, .052, .027),
    (-.260, -.056, .045, .025), (-.205, -.038, .038, .023),
    (-.145, -.023, .031, .021), (-.080, -.010, .025, .019),
    (-.025, -.002, .021, .018), (.025, .003, .024, .019),
    (.070, .011, .028, .021), (.120, .019, .029, .021),
    (.190, .023, .025, .020), (.340, .025, .022, .018),
    (.590, .027, .019, .016), (.840, .028, .017, .015),
    (1.020, .029, .015, .013), (1.100, .030, .013, .012),
    (1.130, .031, .010, .008),
]
section_shape = [(-1, .55), (-.66, 1), (.66, 1), (1, .55),
                 (1, -.55), (.66, -1), (-.66, -1), (-1, -.55)]
vertices = [(sx * width, y, z + sz * height) for y, z, height, width in sections
            for sx, sz in section_shape]
faces = []
for i in range(len(sections) - 1):
    for j in range(8):
        faces.append((8*i+j, 8*i+(j+1)%8, 8*(i+1)+(j+1)%8, 8*(i+1)+j))
faces += [tuple(range(7, -1, -1)), tuple(range(len(vertices)-8, len(vertices)))]
stock = mesh_object("Continuous walnut stock", vertices, faces, WOOD, True)
uv = stock.data.uv_layers.new(name="AuthoredUV")
for polygon in stock.data.polygons:
    side = polygon.index < 8 * (len(sections)-1)
    row = polygon.index % 8
    for li in polygon.loop_indices:
        vi = stock.data.loops[li].vertex_index
        point = stock.data.vertices[vi].co
        if side:
            ring_pos = vi % 8
            perimeter = row + (1 if ring_pos == (row+1)%8 else 0)
            uv.data[li].uv = (.015 + (point.y+.32)/1.45*.655, .025 + perimeter/8*.95)
        else:
            uv.data[li].uv = (.12+point.x*1.4, .5+(point.z-sections[0 if polygon.index == len(faces)-2 else -1][1])*2)


# Tapered octagonal breech transitioning to a round long barrel and recessed bore.
n = 16
barrel_sections = [(.072,.019,True),(.102,.019,True),(.355,.017,True),
                   (.395,.0158,False),(.760,.0140,False),(1.145,.0128,False),
                   (1.154,.0152,False),(1.171,.0152,False),(1.180,.0146,False),
                   (1.180,.0091,False),(1.143,.0091,False)]
verts = []
for y, radius, octagonal in barrel_sections:
    for j in range(n):
        theta = math.tau*j/n
        rr = radius
        if octagonal and j % 2:
            rr *= math.cos(math.pi/8)
        verts.append((math.sin(theta)*rr, y, .055+math.cos(theta)*rr))
faces = [(i*n+j, i*n+(j+1)%n, (i+1)*n+(j+1)%n, (i+1)*n+j)
         for i in range(len(barrel_sections)-1) for j in range(n)]
faces += [tuple(range(n-1,-1,-1)),tuple(range(len(verts)-n,len(verts)))]
barrel = mesh_object("Octagonal to round barrel with bore", verts, faces, STEEL, False)
for p in barrel.data.polygons:
    p.use_smooth = 2*n <= p.index < 8*n or 9*n <= p.index < 10*n


def stock_section(y):
    for a,b in zip(sections,sections[1:]):
        if a[0] <= y <= b[0]:
            t=(y-a[0])/(b[0]-a[0]);return tuple(a[k]*(1-t)+b[k]*t for k in range(1,4))
    return sections[-1][1:]


def convex_hull(points):
    points = sorted(set(points))
    def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    lower, upper = [],[]
    for p in points:
        while len(lower)>1 and cross(lower[-2],lower[-1],p)<=0:lower.pop()
        lower.append(p)
    for p in reversed(points):
        while len(upper)>1 and cross(upper[-2],upper[-1],p)<=0:upper.pop()
        upper.append(p)
    return lower[:-1]+upper[:-1]


for idx,y in enumerate((.210,.925,1.055)):
    z,h,w=stock_section(y)
    outline=convex_hull([(sx*w, z+sz*h) for sx,sz in section_shape]+
                        [(math.sin(math.tau*j/12)*.0147,.055+math.cos(math.tau*j/12)*.0147) for j in range(12)])
    count=len(outline); verts=[]
    for yy,grow in [(y-.0055,0),(y+.0055,0),(y+.0055,.0015),(y-.0055,.0015)]:
        for x,zz in outline:
            direction=Vector((x,zz-.033)).normalized()
            verts.append((x+direction.x*grow,yy,zz+direction.y*grow))
    faces=[(r*count+j,r*count+(j+1)%count,((r+1)%4)*count+(j+1)%count,((r+1)%4)*count+j)
           for r in range(4) for j in range(count)]
    mesh_object(f"Forged barrel band {idx+1}",verts,faces,STEEL)

# Separate under-barrel ramrod with an enlarged end and two retaining thimbles.
tube_path("Ramrod", [(0,.245,-.001),(0,1.098,.004),(0,1.112,.004),(0,1.118,.004)],
          [.0029,.0029,.0043,.0043],8)
for y in (.655,.990):
    tube_path("Ramrod thimble",[(0,y-.010,.002),(0,y+.010,.002)],[.0047,.0047],8)

# Narrow shaped iron butt plate follows the stock's octagonal end.
v=[(sx*.0275,y,-.075+sz*.0523) for y in (-.320,-.3165) for sx,sz in section_shape]
f=[tuple(range(7,-1,-1)),tuple(range(8,16))]+[(i,(i+1)%8,(i+1)%8+8,i+8) for i in range(8)]
mesh_object("Iron butt shoe",v,f,STEEL)

# Ottoman lock: visible external spring and bridled cock, with ball trigger.
profile("Lock plate",[(.027,.030),(.024,.046),(.046,.063),(.116,.062),(.176,.067),
                      (.184,.052),(.173,.031),(.138,.023),(.063,.020)],.0235,.006,bevel=.0007)
profile("External recurved mainspring",[(.046,.020),(.109,.013),(.177,.022),(.182,.028),
                                      (.150,.020),(.111,.019),(.050,.026)],.032,.005)
profile("Bridle",[(.052,.041),(.049,.049),(.060,.056),(.162,.051),(.172,.063),
                  (.180,.062),(.176,.040),(.167,.034),(.060,.035)],.0345,.0055,bevel=.0006)
profile("Cock curved neck",[(.053,.030),(.050,.046),(.054,.065),(.060,.080),
                            (.072,.089),(.099,.092),(.111,.089),(.108,.083),
                            (.077,.083),(.068,.074),(.067,.053),(.074,.038),(.066,.029)],
        .0345,.010,bevel=.0008)
profile("Cock upper jaw",[(.072,.103),(.076,.107),(.092,.108),(.113,.104),
                          (.111,.099),(.079,.100)],.0345,.010)
tube_path("Jaw screw",[(.0345,.081,.089),(.0345,.081,.111)],[.003,.003],6)
# A real opening in the screw ring, not a solid disk.
verts=[];faces=[];major=12;minor=4
for i in range(major):
    a=math.tau*i/major
    for j in range(minor):
        b=math.tau*j/minor
        radius=.0088+.0016*math.cos(b)
        verts.append((.0345+.0016*math.sin(b),.081+radius*math.cos(a),.119+radius*math.sin(a)))
for i in range(major):
    for j in range(minor):faces.append((i*minor+j,i*minor+(j+1)%minor,((i+1)%major)*minor+(j+1)%minor,((i+1)%major)*minor+j))
mesh_object("Cock screw ring",verts,faces,STEEL,True)
profile("Flint wedge",[(.085,.092),(.101,.091),(.116,.094),(.110,.099),(.088,.099)],
        .0345,.012,FLINT)
profile("Priming pan",[(.119,.061),(.118,.067),(.157,.068),(.163,.063),(.158,.058),(.124,.058)],
        .033,.019)
profile("Frizzen and pan cover",[(.119,.069),(.119,.074),(.156,.075),(.158,.103),
                                 (.165,.106),(.168,.101),(.166,.069)],.033,.017,bevel=.0005)
for y,z in [(.058,.046),(.167,.043),(.044,.031)]:rivet("Lock screw",.039,y,z)
for y,z in [(.075,.020),(.151,.027)]:rivet("Opposite lock pin",-.021,y,z,.0032)
tube_path("Ball trigger stem",[(0,.077,-.009),(0,.073,-.025)],[.0027,.0023],6)
bpy.ops.mesh.primitive_uv_sphere_add(segments=8,ring_count=4,radius=.0048,location=(0,.073,-.027))
ball=bpy.context.object;ball.name="Ball trigger";ball.data.materials.append(STEEL);parts.append(ball)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
profile("Rear sight",[(.157,.070),(.154,.080),(.160,.085),(.168,.083),(.168,.070)],0,.012)
profile("Front sight",[(1.120,.068),(1.121,.075),(1.131,.075),(1.134,.068)],0,.005)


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
            else:entry.uv=(.715+entry.uv.x*.245,.025+entry.uv.y*.95)
        obj.data.uv_layers.active.name="AuthoredUV"

assert sum(p['triangles'] for p in component_report)<2500, component_report

# Three reusable meshes/material slots, retaining physically separate surfaces.
final=[]
groups=[(name,[obj for obj in parts if obj.data.materials[0]==mat]) for mat,name in
        [(WOOD,"Miquelet146_Stock"),(STEEL,"Miquelet146_Iron"),(FLINT,"Miquelet146_Flint")]]
for name,group in groups:
    bpy.ops.object.select_all(action="DESELECT")
    for obj in group:obj.select_set(True)
    bpy.context.view_layer.objects.active=group[0]
    if len(group)>1:bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name;obj.data.name=name
    final.append(obj)

root=bpy.data.objects.new("Miquelet146",None);scene.collection.objects.link(root)
for obj in final:obj.parent=root
markers={"GripRight":(0,0,0),"SupportLeft":(0,.280,.012),
         "Muzzle":(0,1.180,.055),"Butt":(0,-.320,-.075)}
for name,pos in markers.items():
    obj=bpy.data.objects.new(name,None);scene.collection.objects.link(obj)
    obj.location=pos;obj.empty_display_type="SPHERE";obj.empty_display_size=.009;obj.parent=root
root["source_reference"]="V&A M.49-1946: new plain-wood/iron game interpretation"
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
bpy.ops.export_scene.fbx(filepath=str(OUT/"Miquelet146.fbx"),use_selection=True,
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
    ("side",(2,.43,.12),(0,.43,.012),1.67,(1600,650)),
    ("three-quarter",(1.4,1.2,.82),(0,.43,.025),1.53,(1500,800)),
    ("lock-detail",(.45,-.13,.25),(0,.105,.045),.31,(1100,800)),
]:
    cam.location=position;aim(cam,target);cam_data.ortho_scale=scale
    scene.render.resolution_x,scene.render.resolution_y=res
    scene.render.filepath=str(OUT/(name+".png"));bpy.ops.render.render(write_still=True)

for image in images.values():image.filepath="//"+Path(image.filepath).name
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"Miquelet146.blend"),relative_remap=False,compress=True)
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
        "sourceReference":"https://collections.vam.ac.uk/item/O67588/gun-unknown/",
        "interpretation":"Plain 1.50 m game variant; ball trigger without guard, no luxury inlay or ivory",
        "maps":{"albedo":"MiqueletAlbedo.png","normalOpenGL":"MiqueletNormal.png",
                "metallicR_smoothnessA":"MiqueletMetallicSmoothness.png"},
        "textureSize":[1024,1024],"geometryOrigin":"New authored geometry and UV; no imported gun meshes",
        "sha256":{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in OUT.iterdir()
                  if p.suffix in (".blend",".fbx",".png")}}
(OUT/"asset-audit.json").write_text(json.dumps(report,indent=2)+"\n")
print("MIQUELET146_PASS",report['triangles'],"triangles")
