"""Author a civilian outfit around the existing, fitted worker skeleton."""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector


parser = argparse.ArgumentParser()
parser.add_argument("--source", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--style", choices=("ottoman", "dutch", "british", "longbow"), default="ottoman")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
source = args.source.resolve()
output = args.output.resolve()
output.parent.mkdir(parents=True, exist_ok=True)
source_hash = hashlib.sha256(source.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(source))
bpy.context.preferences.filepaths.save_version = 0
rig = next(obj for obj in bpy.data.objects if obj.type == "ARMATURE")
head = bpy.data.objects["Head_1"]
unchanged = {
    name: [tuple(v.co) for v in bpy.data.objects[name].data.vertices]
    for name in ("Head_1", "Hands_1", "Eyeball1_1")
}
prefix = {"ottoman": "Ottoman156_", "dutch": "Dutch160_", "british": "British161_", "longbow": "Longbow162_"}[args.style]
garments = []


def fabric(name, base, accent=None, stripes=0, roughness=.80):
    material = bpy.data.materials.new(prefix + name)
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    shader = nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Base Color"].default_value = (*base, 1)
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = "GarmentUV"
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 145
    noise.inputs["Detail"].default_value = 2
    links.new(uv.outputs["UV"], noise.inputs["Vector"])
    grain = nodes.new("ShaderNodeBump")
    grain.inputs["Strength"].default_value = .18
    grain.inputs["Distance"].default_value = .007
    links.new(noise.outputs["Fac"], grain.inputs["Height"])
    links.new(grain.outputs["Normal"], shader.inputs["Normal"])
    if stripes:
        separate = nodes.new("ShaderNodeSeparateXYZ")
        links.new(uv.outputs["UV"], separate.inputs["Vector"])
        repeat = nodes.new("ShaderNodeMath")
        repeat.operation = "MULTIPLY"
        repeat.inputs[1].default_value = stripes
        links.new(separate.outputs["X"], repeat.inputs[0])
        fraction = nodes.new("ShaderNodeMath")
        fraction.operation = "FRACT"
        links.new(repeat.outputs[0], fraction.inputs[0])
        color = nodes.new("ShaderNodeValToRGB")
        ramp = color.color_ramp
        ramp.elements.remove(ramp.elements[1])
        ramp.elements[0].color = (*accent, 1)
        for at, rgb in ((.12, accent), (.175, base), (.92, base), (.98, accent)):
            ramp.elements.new(at).color = (*rgb, 1)
        links.new(fraction.outputs[0], color.inputs[0])
        links.new(color.outputs["Color"], shader.inputs["Base Color"])
    return material


def preserve(old, new, material, change=None):
    obj = bpy.data.objects["Coureur149_" + old]
    obj.name = prefix + new
    obj.data.name = obj.name
    obj.data.materials.clear()
    obj.data.materials.append(material)
    if change:
        for vertex in obj.data.vertices:
            vertex.co = change(vertex.co.copy())
    garments.append(obj)
    return obj


def mesh(name, vertices, faces, uvs, weights, material, thickness=0):
    data = bpy.data.meshes.new(prefix + name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(data.name, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(material)
    uv = data.uv_layers.new(name="GarmentUV")
    for face in data.polygons:
        face.use_smooth = True
        for index in face.loop_indices:
            uv.data[index].uv = uvs[data.loops[index].vertex_index]
    editable = bmesh.new()
    editable.from_mesh(data)
    bmesh.ops.recalc_face_normals(editable, faces=editable.faces)
    editable.to_mesh(data)
    editable.free()
    for index, weight in enumerate(weights):
        for bone, value in weight.items():
            if value <= 1e-6:
                continue
            group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
            group.add([index], value, "REPLACE")
    if thickness:
        skin = obj.modifiers.new("Cloth backing", "SOLIDIFY")
        skin.thickness = thickness
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.modifier_apply(modifier=skin.name)
        obj.select_set(False)
    arm = obj.modifiers.new("Worker skeleton", "ARMATURE")
    arm.object = rig
    obj.parent = rig
    obj.matrix_parent_inverse = rig.matrix_world.inverted()
    garments.append(obj)
    return obj


def strip(name, rows, columns, point, weighting, material, *, loop=False, thickness=0, cap=False):
    vertices, uvs, weights, faces = [], [], [], []
    for j in range(rows):
        v = j / (rows - 1)
        for i in range(columns):
            u = i / (columns if loop else columns - 1)
            p = point(u, v)
            vertices.append(p)
            uvs.append((u, v))
            weights.append(weighting(p, u, v))
    for j in range(rows - 1):
        for i in range(columns if loop else columns - 1):
            a = j * columns + i
            b = j * columns + (i + 1) % columns
            faces.append((a, b, b + columns, a + columns))
    if cap:
        faces.append(tuple(range((rows - 1) * columns, rows * columns)))
    return mesh(name, vertices, faces, uvs, weights, material, thickness)


def constant_weight(bone):
    return lambda p, u, v: {bone: 1}


def ottoman_outfit():
    tunic = fabric("StripedLinen", (.52, .42, .31), (.32, .124, .058), 15)
    vest = fabric("TealWool", (.057, .094, .091))
    trim = fabric("OcherSeam", (.44, .263, .112))
    trousers = fabric("Twill", (.213, .177, .124))
    wrappings = fabric("AnkleLinen", (.26, .218, .160))
    leather = fabric("Leather", (.095, .056, .031), roughness=.64)
    headcloth = fabric("HeadCloth", (.54, .49, .38))
    headfold = fabric("HeadClothShade", (.41, .373, .287))
    sash = fabric("WovenSash", (.35, .113, .063))

    shirt = preserve("LinenShirt", "FittedTunicAndSleeves", tunic)
    preserve("ShortSleevelessVest", "WoolOuterVest", vest)
    preserve("ShirtNeckSeam", "NeckFacing", trim)
    for side in ("l", "r"):
        sign = 1 if side == "l" else -1

        def fuller_leg(p):
            fullness = max(0, 1 - abs(p.z - .81) / .29)
            p.x += (p.x - sign * .13) * .19 * fullness
            p.y += (p.y - .035) * .09 * fullness
            return p

        preserve("LooseKneeTrousers_" + side, "GatheredTrousers_" + side, trousers, fuller_leg)
        preserve("ClothLegging_" + side, "AnkleWrap_" + side, wrappings)
        preserve("SoftLeatherShoe_" + side, "WorkShoe_" + side, leather)
    preserve("SmallLeatherPouch", "UtilityPouch", leather)
    preserve("PouchFlap", "UtilityPouchFlap", leather)

    def lower_panel(u, v):
        slit = .095 + .15 * (1 - v)
        a = slit + (math.tau - 2 * slit) * u
        ripple = .009 * (1 - v) * math.sin(a * 7 + v * 5)
        return ((.233 + .063 * (1 - v) + ripple) * math.sin(a),
                .036 - (.177 + .052 * (1 - v) + ripple) * math.cos(a),
                .863 + .252 * v + .038 * (1 - v) * max(0, math.cos(a)))


    def panel_weights(p, u, v):
        hips = .24 + .76 * v
        right = min(1, max(0, (.055 - p[0]) / .11))
        return {"pelvis": hips, "thigh_r": (1 - hips) * right, "thigh_l": (1 - hips) * (1 - right)}


    strip("SplitTunicHem", 9, 56, lower_panel, panel_weights, tunic, thickness=.0025)


    def sash_point(u, v):
        a = math.tau * u
        crease = .004 * math.sin(v * math.tau * 2 + a)
        return ((.240 + crease) * math.sin(a),
                .036 - (.196 + crease) * math.cos(a),
                1.090 + .088 * v + .008 * math.sin(a - .7))


    strip("WovenWaistSash", 7, 44, sash_point, constant_weight("pelvis"), sash, loop=True, thickness=.002)

    head_points = [head.matrix_world @ v.co for v in head.data.vertices]
    top = max(v.z for v in head_points)
    scalp = [v for v in head_points if v.z >= top - .108]
    cx = (min(p.x for p in scalp) + max(p.x for p in scalp)) * .5
    cy = (min(p.y for p in scalp) + max(p.y for p in scalp)) * .5
    rx = max(abs(p.x - cx) for p in scalp) + .017
    ry = max(abs(p.y - cy) for p in scalp) + .018


    def wrap_core(u, v):
        a = math.tau * u
        radius = .98 + .075 * math.sin(math.pi * v) - .76 * v ** 3
        return (cx + rx * radius * math.sin(a),
                cy - ry * radius * math.cos(a),
                top - .098 + .138 * v + .009 * math.sin(a - .38) * (1 - v))


    strip("HeadWrapCore", 11, 48, wrap_core, constant_weight("head"), headcloth, loop=True, cap=True)
    for band in range(3):
        def wrap_fold(u, v):
            a = math.tau * u
            swell = .011 + .008 * math.sin(math.pi * v) + .003 * math.sin(5 * a + band)
            width = 1.015 - band * .052
            z = top - .098 + band * .028 + .037 * v + .014 * math.sin(a + band * .50)
            return (cx + (rx * width + swell) * math.sin(a),
                    cy - (ry * width + swell) * math.cos(a), z)

        strip(f"OverlappingHeadWrap{band + 1}", 5, 48, wrap_fold, constant_weight("head"),
              headfold if band == 1 else headcloth, loop=True, thickness=.0017)

    return shirt


def dutch_outfit():
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree

    wool = fabric("DarkWool", (.045, .063, .086))
    doublet = fabric("FittedDoublet", (.034, .048, .068))
    yoke = fabric("Yoke", (.57, .33, .075))
    linen = fabric("PleatedLinen", (.70, .66, .54))
    felt = fabric("CharcoalFelt", (.031, .026, .021))
    ribbon = fabric("HatRibbon", (.18, .098, .037))
    buckle = fabric("AgedBrass", (.55, .31, .085), roughness=.54)
    leather = fabric("BrownLeather", (.14, .080, .041), roughness=.64)
    breeches = fabric("KneeBreeches", (.20, .097, .066))
    stockings = fabric("Stockings", (.27, .242, .194))

    shirt = preserve("LinenShirt", "FittedWoolSleeves", wool)
    vest = preserve("ShortSleevelessVest", "TailoredDoublet", doublet)
    vest.data.materials.append(yoke)
    for face in vest.data.polygons:
        if face.center.z > 1.473:
            face.material_index = 1
    shirt.data.materials.append(linen)
    for face in shirt.data.polygons:
        if abs(face.center.x) > .599:
            face.material_index = 1
    preserve("SmallHornButtons", "BrassButtons", buckle)
    preserve("SmallLeatherPouch", "LedgerPouch", leather)
    preserve("PouchFlap", "LedgerPouchFlap", leather)
    for side in ("l", "r"):
        preserve("LooseKneeTrousers_" + side, "Breeches_" + side, breeches)
        preserve("ClothLegging_" + side, "Stocking_" + side, stockings)
        preserve("SoftLeatherShoe_" + side, "LeatherShoe_" + side, leather)
        for buckle_side in ("-1", "1"):
            preserve("VampSeam_" + side + buckle_side, "ShoeWelt_" + side + buckle_side, felt)

    body = vest.data
    tree = BVHTree.FromPolygons([v.co for v in body.vertices], [tuple(p.vertices) for p in body.polygons])
    vertex_index = KDTree(len(body.vertices))
    for vertex in body.vertices:
        vertex_index.insert(vertex.co, vertex.index)
    vertex_index.balance()

    def strap_point(u, v):
        x = .141 - .330 * v + (u - .5) * .055
        z = 1.53 - .414 * v
        hit, _, _, _ = tree.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
        return (x, (hit.y if hit is not None else -.129) - .010, z)

    def strap_weights(point, u, v):
        totals = {}
        for _, i, distance in vertex_index.find_n(Vector(point), 4):
            for weight in body.vertices[i].groups:
                name = vest.vertex_groups[weight.group].name
                totals[name] = totals.get(name, 0) + weight.weight / max(.008, distance)
        strongest = sorted(totals.items(), key=lambda item: -item[1])[:4]
        total = sum(weight for _, weight in strongest)
        return {name: weight / total for name, weight in strongest}

    strip("LeatherLedgerStrap", 20, 6, strap_point, strap_weights, leather, thickness=.002)

    def ruff_point(u, v):
        angle = math.tau * u
        pleat = math.cos(24 * angle)
        radius = .075 + .084 * v + pleat * .010 * v
        return (radius * math.sin(angle), .028 - radius * .86 * math.cos(angle),
                1.64 - .016 * v * math.cos(angle) + (.008 + .019 * v) * pleat - .012 * v)

    strip("FoldedLinenRuff", 8, 144, ruff_point,
          lambda p, u, v: {"neck_01": 1 - .43 * v, "spine_03": .43 * v}, linen, loop=True, thickness=.0024)

    head_points = [head.matrix_world @ v.co for v in head.data.vertices]
    top = max(p.z for p in head_points)
    scalp = [p for p in head_points if p.z > top - .107]
    cx = (min(p.x for p in scalp) + max(p.x for p in scalp)) * .5
    cy = (min(p.y for p in scalp) + max(p.y for p in scalp)) * .5
    rx = max(abs(p.x - cx) for p in scalp) + .023
    ry = max(abs(p.y - cy) for p in scalp) + .021
    brim_height = top - .063

    def brim(u, v):
        angle = math.tau * u
        radius = .99 + .81 * v
        warp = .009 * math.sin(3 * angle + .5) * v
        return (cx + (rx * radius + warp) * math.sin(angle),
                cy - (ry * (radius + .03) + warp) * math.cos(angle),
                brim_height - v * (.013 + .012 * math.cos(angle)) + .015 * v * v * abs(math.sin(angle)))

    def crown(u, v):
        angle = math.tau * u
        radius = 1.03 - .13 * v - .64 * v ** 6
        return (cx + rx * radius * math.sin(angle), cy - ry * radius * math.cos(angle) + .007 * v,
                brim_height + .164 * v + .006 * math.sin(2 * angle) * v * (1 - v))

    def hat_band(u, v):
        angle = math.tau * u
        radius = 1.045 - .03 * v
        return (cx + rx * radius * math.sin(angle), cy - ry * radius * math.cos(angle),
                brim_height + .010 + .026 * v)

    strip("BroadFeltBrim", 7, 64, brim, constant_weight("head"), felt, loop=True, thickness=.0045)
    strip("RoundedFeltCrown", 13, 64, crown, constant_weight("head"), felt, loop=True, cap=True)
    strip("WovenHatRibbon", 5, 64, hat_band, constant_weight("head"), ribbon, loop=True, thickness=.002)

    # A small brass loop follows the hat's front ribbon.
    a, b, c, d = ((cx + x, cy - ry * 1.05 - .004, brim_height + z)
                  for x, z in ((-.022, .012), (.022, .012), (.022, .036), (-.022, .036)))
    inner = [(cx + x, cy - ry * 1.05 - .004, brim_height + z)
             for x, z in ((-.014, .018), (.014, .018), (.014, .030), (-.014, .030))]
    mesh("RibbonBuckle", [a, b, c, d, *inner],
         [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)],
         [(i % 2, i // 4) for i in range(8)], [{"head": 1}] * 8, buckle, thickness=.004)
    return shirt


def british_outfit():
    linen = fabric("UnbleachedLinen", (.72, .59, .42))
    cuff = fabric("LinenCuff", (.59, .49, .36))
    team = fabric("WoolWaistcoat", (.49, .295, .123))
    wool = fabric("WaistcoatBack", (.23, .123, .062))
    horn = fabric("HornFasteners", (.092, .060, .033), roughness=.62)
    neckerchief = fabric("Neckcloth", (.18, .071, .052))
    breeches = fabric("OliveBreeches", (.205, .18, .112))
    stockings = fabric("StoneStocking", (.34, .314, .258))
    leather = fabric("WorkLeather", (.107, .064, .036), roughness=.70)
    felt = fabric("BrownFelt", (.089, .058, .033))
    binding = fabric("HatEdge", (.17, .107, .055))

    def drop_hem(point):
        amount = min(1, max(0, (1.235 - point.z) / .19))
        if point.y < -.015:
            opening = max(0, 1 - abs(point.x) / .09)
            overlap = min(1, max(0, (1.54 - point.z) / .19))
            point.x *= 1 - .47 * opening * overlap
        point.z -= .085 * amount
        point.x *= 1 + .08 * amount
        point.y += (point.y - .036) * .11 * amount
        return point

    shirt = preserve("LinenShirt", "LinenWorkShirt", linen)
    shirt.data.materials.append(cuff)
    for face in shirt.data.polygons:
        if abs(face.center.x) > .598:
            face.material_index = 1

    vest = preserve("ShortSleevelessVest", "LongWorkWaistcoat", team, drop_hem)
    vest.data.materials.append(wool)
    for face in vest.data.polygons:
        if face.center.y > .075:
            face.material_index = 1

    preserve("SmallHornButtons", "WaistcoatHornButtons", horn, drop_hem)
    preserve("SmallLeatherPouch", "ToolPouch", leather)
    preserve("PouchFlap", "ToolPouchFlap", leather)
    preserve("ShirtNeckSeam", "ShirtNeckFacing", linen)
    for side in ("l", "r"):
        preserve("LooseKneeTrousers_" + side, "WorkBreeches_" + side, breeches)
        preserve("ClothLegging_" + side, "Stocking_" + side, stockings)
        preserve("SoftLeatherShoe_" + side, "LeatherShoe_" + side, leather)
        for edge in ("-1", "1"):
            preserve("VampSeam_" + side + edge, "ShoeWelt_" + side + edge, horn)

    # Two welted pockets follow the waistcoat across the hips.
    for sign, side in ((-1, "Right"), (1, "Left")):
        def pocket(u, v):
            x = sign * (.071 + .093 * u)
            z = 1.139 + .035 * v + .011 * u - .007 * math.sin(math.pi * u) * (1 - v)
            y = .036 - .175 * math.sqrt(1 - (x / .220) ** 2)
            return (x, y - .018, z)

        strip(side + "PocketFlap", 4, 9, pocket,
              lambda p, u, v: {"pelvis": .75, "spine_01": .25}, team, thickness=.0035)

    def neckcloth(u, v):
        x = (2 * u - 1) * (.025 + .030 * v)
        y = -.102 + .043 * v + .030 * abs(x) + .004 * math.cos(math.tau * 2 * u) * (1 - v)
        return (x, y, 1.554 + .069 * v - .012 * (1 - abs(2 * u - 1)))

    strip("FoldedNeckcloth", 8, 14, neckcloth,
          lambda p, u, v: {"spine_03": 1 - .54 * v, "neck_01": .54 * v}, neckerchief, thickness=.0028)

    head_points = [head.matrix_world @ vertex.co for vertex in head.data.vertices]
    top = max(p.z for p in head_points)
    scalp = [p for p in head_points if p.z > top - .107]
    cx = (min(p.x for p in scalp) + max(p.x for p in scalp)) * .5
    cy = (min(p.y for p in scalp) + max(p.y for p in scalp)) * .5
    rx = max(abs(p.x - cx) for p in scalp) + .020
    ry = max(abs(p.y - cy) for p in scalp) + .018
    base = top - .063

    def cocked_brim(u, v):
        angle = math.tau * u
        corners = max(0, math.cos(3 * angle)) ** 2
        radius = 1.01 + (.33 + .61 * corners) * v
        height = v ** 2 * (.111 - .077 * corners + .015 * (1 - math.cos(angle)))
        return (cx + rx * radius * math.sin(angle), cy - ry * radius * math.cos(angle),
                base + height - .005 * math.sin(angle) * v)

    def hat_crown(u, v):
        angle = math.tau * u
        radius = 1.05 - .10 * v - .66 * v ** 9
        return (cx + rx * radius * math.sin(angle), cy - ry * radius * math.cos(angle) + .005 * v,
                base + .131 * v + .003 * math.sin(angle * 2) * math.sin(math.pi * v))

    strip("ThreeSidedCockedBrim", 9, 72, cocked_brim, constant_weight("head"), felt, loop=True, thickness=.004)
    strip("LowFeltCrown", 11, 60, hat_crown, constant_weight("head"), felt, loop=True, cap=True)
    strip("FoldedBrimBinding", 4, 72, lambda u, v: cocked_brim(u, .954 + .046 * v),
          constant_weight("head"), binding, loop=True, thickness=.003)
    return shirt


def longbow_outfit():
    sleeves = fabric("OcherSleeves", (.56, .322, .096))
    mantle = fabric("ShoulderCloth", (.21, .334, .134))
    steel = fabric("BrushedSteel", (.26, .299, .343), roughness=.42)
    steel.node_tree.nodes.get("Principled BSDF").inputs["Metallic"].default_value = .66
    edge = fabric("BoundEdge", (.37, .199, .069))
    leather = fabric("DarkLeather", (.114, .070, .038), roughness=.64)
    breeches = fabric("DarkBreeches", (.144, .129, .085))
    hose = fabric("WoolHose", (.237, .217, .175))
    shirt = preserve("LinenShirt", "PaddedArmingJacket", sleeves)
    for material in (mantle, leather, steel):
        shirt.data.materials.append(material)
    for face in shirt.data.polygons:
        pos = face.center
        if pos.z > 1.463 and abs(pos.x) < .342:
            face.material_index = 1
        elif pos.x > .455 and pos.x < .592:
            face.material_index = 3
        elif abs(pos.x) > .536:
            face.material_index = 2

    breastplate = preserve("ShortSleevelessVest", "FittedBreastplate", steel)
    breastplate.data.materials.append(edge)
    breastplate.data.materials.append(mantle)
    for face in breastplate.data.polygons:
        pos = face.center
        if pos.y > .056 or pos.z > 1.466:
            face.material_index = 2
        elif abs(pos.x) > .198 or pos.z < 1.090:
            face.material_index = 1

    for side in ("l", "r"):
        preserve("LooseKneeTrousers_" + side, "KneeBreeches_" + side, breeches)
        preserve("ClothLegging_" + side, "WoolHose_" + side, hose)
        preserve("SoftLeatherShoe_" + side, "LeatherBoot_" + side, leather)
    preserve("SmallLeatherPouch", "BeltPouch", leather)
    preserve("PouchFlap", "BeltPouchFlap", edge)

    def belt(u, v):
        angle = math.tau * u
        return (.232 * math.sin(angle), .036 - .189 * math.cos(angle), 1.080 + .045 * v)

    strip("LeatherBelt", 5, 48, belt, constant_weight("pelvis"), leather, loop=True, thickness=.003)

    points = [head.matrix_world @ vertex.co for vertex in head.data.vertices]
    top = max(p.z for p in points)
    scalp = [p for p in points if p.z > top - .152]
    cx = (min(p.x for p in scalp) + max(p.x for p in scalp)) * .5
    cy = (min(p.y for p in scalp) + max(p.y for p in scalp)) * .5
    rx = max(abs(p.x - cx) for p in scalp) + .014
    ry = max(abs(p.y - cy) for p in scalp) + .018

    def helmet(u, v):
        angle = math.tau * u
        brow = max(0, math.cos(angle)) ** 4
        lower_edge = top - .168 + .065 * brow
        radius = (1.017 + .04 * math.sin(math.pi * v)) * (1 - .96 * v ** 3.5)
        ridge = .020 * (abs(math.cos(angle)) ** 8) * math.sin(math.pi * v)
        return (cx + rx * radius * math.sin(angle),
                cy - (ry * radius + ridge) * math.cos(angle) + .023 * v * v,
                lower_edge * (1 - v) + (top + .135) * v)

    strip("PointedOpenBascinet", 18, 72, helmet, constant_weight("head"), steel, loop=True, cap=True)
    strip("RolledBascinetEdge", 4, 72, lambda u, v: helmet(u, .047 * v),
          constant_weight("head"), edge, loop=True, thickness=.003)
    return shirt


shirt = {"ottoman": ottoman_outfit, "dutch": dutch_outfit, "british": british_outfit,
         "longbow": longbow_outfit}[args.style]()
for obj in list(bpy.data.objects):
    if obj.type == "MESH" and obj.name.startswith("Coureur149_"):
        bpy.data.objects.remove(obj, do_unlink=True)

# The common atlas packs only clothing. Head, hands and eye UVs remain untouched.
bpy.ops.object.select_all(action="DESELECT")
for obj in garments:
    uv = obj.data.uv_layers.get("AtlasUV149") or obj.data.uv_layers.new(name="AtlasUV149")
    obj.data.uv_layers.active = uv
    obj.select_set(True)
bpy.context.view_layer.objects.active = shirt
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.0025)
bpy.ops.uv.pack_islands(rotate=True, margin=.0025)
bpy.ops.object.mode_set(mode="OBJECT")
for name, original in unchanged.items():
    assert [tuple(v.co) for v in bpy.data.objects[name].data.vertices] == original, name
for obj in garments:
    obj.data.calc_loop_triangles()
    assert all(1 <= len(v.groups) <= 4 and abs(sum(g.weight for g in v.groups) - 1) < .0001
               for v in obj.data.vertices), obj.name
for img in bpy.data.images:
    if img.source == "FILE" and img.filepath:
        img.filepath = "//" + os.path.relpath(bpy.path.abspath(img.filepath), output.parent)
assert hashlib.sha256(source.read_bytes()).hexdigest() == source_hash
bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True, relative_remap=False)
receipt = {
    "sourceSha256": source_hash, "bones": len(rig.data.bones),
    "garments": len(garments), "unchangedGeometry": list(unchanged),
    "clothingTriangles": sum(len(o.data.loop_triangles) for o in garments),
}
(output.parent / "clothing-report.json").write_text(json.dumps(receipt, indent=2) + "\n")
print(prefix.upper() + "CLOTHING", json.dumps(receipt))
