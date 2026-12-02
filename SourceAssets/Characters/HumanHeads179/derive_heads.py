#!/usr/bin/env python3
"""Derive head-only meshes from the CC0 MakeHuman basemesh and target data."""
import argparse
from collections import defaultdict
import json
import math
from pathlib import Path


def read_obj(path):
    vertices, uv, faces = [], [], []
    group = ''
    for line in path.read_text().splitlines():
        values = line.split()
        if not values:
            continue
        if values[0] == 'v':
            vertices.append(list(map(float, values[1:4])))
        elif values[0] == 'vt':
            uv.append(list(map(float, values[1:3])))
        elif values[0] == 'g':
            group = values[1]
        elif values[0] == 'f':
            faces.append((group, [tuple(int(index) - 1 for index in item.split('/')[:2]) for item in values[1:]]))
    return vertices, uv, faces


def add_target(vertices, path):
    for line in path.read_text().splitlines():
        values = line.split()
        if len(values) == 4 and values[0].isdigit():
            index = int(values[0])
            for axis in range(3):
                vertices[index][axis] += float(values[axis + 1])


def triangles(faces):
    for _, corners in faces:
        for index in range(1, len(corners) - 1):
            yield corners[0], corners[index], corners[index + 1]


def export_mesh(vertices, uv, faces):
    normals = defaultdict(lambda: [0.0, 0.0, 0.0])
    for corners in triangles(faces):
        a, b, c = [vertices[corner[0]] for corner in corners]
        ab = [b[axis] - a[axis] for axis in range(3)]
        ac = [c[axis] - a[axis] for axis in range(3)]
        n = [ab[1]*ac[2] - ab[2]*ac[1], ab[2]*ac[0] - ab[0]*ac[2], ab[0]*ac[1] - ab[1]*ac[0]]
        for corner in corners:
            for axis in range(3):
                normals[corner[0]][axis] += n[axis]
    lookup, positions, coordinates, smooth, indices = {}, [], [], [], []
    for corners in triangles(faces):
        for corner in corners:
            if corner not in lookup:
                lookup[corner] = len(positions)
                positions.append(vertices[corner[0]])
                coordinates.append(uv[corner[1]])
                n = normals[corner[0]]
                length = math.sqrt(sum(value*value for value in n)) or 1
                smooth.append([value / length for value in n])
            indices.append(lookup[corner])
    vector = lambda point: {key: round(value, 7) for key, value in zip('xyz', point)}
    return {'vertices': [vector(point) for point in positions],
            'uv': [vector(point) for point in coordinates],
            'normals': [vector(point) for point in smooth], 'triangles': indices}


def derive(source, output):
    data = source / 'makehuman/data'
    base, uv, faces = read_obj(data / '3dobjs/base.obj')
    eye_vertices, eye_uv, eye_faces = read_obj(data / 'eyes/high-poly/high-poly.obj')
    mapping = []
    scales = {}
    in_vertices = False
    for line in (data / 'eyes/high-poly/high-poly.mhclo').read_text().splitlines():
        values = line.split()
        if values and values[0] in ['x_scale', 'y_scale', 'z_scale']:
            scales['xyz'.index(values[0][0])] = (int(values[1]), int(values[2]), float(values[3]))
        if values and values[0] == 'verts':
            in_vertices = True
        elif in_vertices and len(values) == 9 and values[0].isdigit():
            mapping.append((list(map(int, values[:3])), list(map(float, values[3:6])), list(map(float, values[6:]))))
    assert len(mapping) == len(eye_vertices), (len(mapping), len(eye_vertices))
    output.mkdir(parents=True, exist_ok=True)
    for region in ['caucasian', 'asian', 'african']:
        vertices = [point[:] for point in base]
        add_target(vertices, data / ('targets/macrodetails/' + region + '-male-young.target'))
        add_target(vertices, data / 'targets/macrodetails/universal-male-young-averagemuscle-averageweight.target')
        neck_indices = {corner[0] for group, corners in faces if group == 'joint-neck' for corner in corners}
        cutoff = sum(vertices[index][1] for index in neck_indices) / len(neck_indices) + .1
        head_faces = [(group, corners) for group, corners in faces
                      if group == 'body' and all(vertices[corner[0]][1] > cutoff for corner in corners)]
        head = export_mesh(vertices, uv, head_faces)
        factors = {axis: abs(vertices[a][axis] - vertices[b][axis]) / distance
                   for axis, (a, b, distance) in scales.items()}
        eyes = [[sum(vertices[index][axis] * weight for index, weight in zip(refs, weights))
                 + offset[axis] * factors[axis] for axis in range(3)] for refs, weights, offset in mapping]
        eye = export_mesh(eyes, eye_uv, eye_faces)
        used = [vertices[corner[0]] for _, corners in head_faces for corner in corners]
        vector = lambda values: dict(zip('xyz', values))
        report = {'skin': head, 'eyes': eye,
                  'sourceMin': vector([min(point[axis] for point in used) for axis in range(3)]),
                  'sourceMax': vector([max(point[axis] for point in used) for axis in range(3)]),
                  'eyeCenter': vector([sum(point[axis] for point in eyes) / len(eyes) for axis in range(3)]),
                  'eyeSpan': 2 * sum(abs(point[0]) for point in eyes) / len(eyes)}
        (output / (region + '.json')).write_text(json.dumps(report, separators=(',', ':')))
        print(region, 'head vertices', len(head['vertices']), 'head triangles', len(head['triangles'])//3,
              'eye triangles', len(eye['triangles'])//3, 'neck cut', round(cutoff, 3))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path, help='Directory containing makehuman/data')
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    derive(args.source, args.output)
