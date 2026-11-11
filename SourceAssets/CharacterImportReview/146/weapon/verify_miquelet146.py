"""Read the delivered FBX back, checking actual geometry, UVs and grip markers."""
import hashlib
import json
import math
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / "Builds/AssetResearch146/Miquelet"
expected = json.loads((OUT / "asset-audit.json").read_text())
bpy.ops.wm.open_mainfile(filepath=str(OUT / "Miquelet146.blend"))
source_points = [obj.matrix_world @ v.co for obj in bpy.data.objects if obj.type == "MESH"
                 for v in obj.data.vertices]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(OUT / "Miquelet146.fbx"), use_image_search=True)
meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
assert len(meshes) == 3
actual_points, reports = [], []
for obj in meshes:
    mesh = obj.data
    mesh.calc_loop_triangles()
    mesh.calc_tangents(uvmap=mesh.uv_layers.active.name)
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    actual_points.extend(points)
    uv = mesh.uv_layers.active
    assert uv is not None and all(math.isfinite(value) for p in points for value in p)
    assert all(math.isfinite(value) for loop in mesh.loops for value in (*loop.normal, *loop.tangent))
    assert all(loop.normal.length > .99 and loop.tangent.length > .99 for loop in mesh.loops)
    for triangle in mesh.loop_triangles:
        a, b, c = [points[i] for i in triangle.vertices]
        assert (b-a).cross(c-a).length_squared > 0
        a, b, c = [uv.data[i].uv for i in triangle.loops]
        assert abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x)) > 1e-12
    assert len(mesh.materials) == 1
    reports.append({"name": obj.name, "vertices": len(mesh.vertices),
                    "triangles": len(mesh.loop_triangles), "material": mesh.materials[0].name,
                    "uvLayers": [layer.name for layer in mesh.uv_layers],
                    "finiteNormalsTangents": True, "nondegenerateGeometryUV": True})
assert sum(x["triangles"] for x in reports) == expected["triangles"] < 2500


def maximum_nearest_distance(a, b):
    tree = KDTree(len(b))
    for i, point in enumerate(b):
        tree.insert(point, i)
    tree.balance()
    return max(tree.find(point)[2] for point in a)


error = max(maximum_nearest_distance(source_points, actual_points),
            maximum_nearest_distance(actual_points, source_points))
assert error < 1e-5, error
markers = {}
for name, position in expected["markersBlender"].items():
    obj = bpy.data.objects[name]
    actual = obj.matrix_world.translation
    assert (actual-Vector(position)).length < 1e-5
    markers[name] = list(actual)
bounds_min = [min(p[i] for p in actual_points) for i in range(3)]
bounds_max = [max(p[i] for p in actual_points) for i in range(3)]
assert abs(bounds_max[1]-bounds_min[1]-1.5) < 1e-5
report = {"status": "PASS", "fbxSha256": hashlib.sha256((OUT/"Miquelet146.fbx").read_bytes()).hexdigest(),
          "meshes": reports, "triangles": sum(x["triangles"] for x in reports),
          "maximumSourceReadbackDistanceM": error, "boundsMin": bounds_min, "boundsMax": bounds_max,
          "lengthM": bounds_max[1]-bounds_min[1], "markersBlenderReadback": markers,
          "unityImport": "Root owns Unity import; expected Unity mapping remains in asset-audit.json"}
(OUT / "fbx-readback.json").write_text(json.dumps(report, indent=2)+"\n")
print("MIQUELET146_FBX_READBACK_PASS", report["triangles"], report["lengthM"], error)
