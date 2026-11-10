"""Convert the evaluated author's gun/hand trajectory to Unity coordinates.

Input: reload-source-trajectory.json and weapon-anchors.json from the Laguna
source export, both in original Blender coordinates. No poses are synthesized.
"""
import argparse
import json
import math
from pathlib import Path


def unity(v):
    return {"x": -v[0], "y": v[2], "z": -v[1]}


def point(matrix, value, direction=False):
    return [sum(matrix[i][j] * value[j] for j in range(3))
            + (0 if direction else matrix[i][3]) for i in range(3)]


def convert(trajectory, anchors):
    grip = anchors["anchors"]["right_hand_grip"]["weapon_local"]
    muzzle = anchors["anchors"]["muzzle"]["weapon_local"]
    frames = []
    names = {"rightWrist": "palm_R", "rightMiddle": "middle_upper_R",
             "rightIndex": "index_upper_R", "rightLittle": "pinky_upper_R",
             "leftWrist": "palm_L", "leftMiddle": "middle_upper_L"}
    for source in trajectory["frames"]:
        matrix = source["weapon_world"]
        frame = {"seconds": source["seconds"],
                 "grip": unity(point(matrix, grip)),
                 "forward": unity(point(matrix, [0, -1, 0], True)),
                 "up": unity(point(matrix, [0, 0, 1], True))}
        for target, bone in names.items():
            frame[target] = unity([row[3] for row in source["bones_world"][bone][:3]])
        frames.append(frame)
    matrix = trajectory["frames"][0]["weapon_world"]
    direction = point(matrix, [0, -1, 0], True)
    length = math.sqrt(sum(v*v for v in direction))
    displacement = [a-b for a,b in zip(point(matrix, muzzle), point(matrix, grip))]
    return {"source": "Records of the Laguna Retreat; ed3800 and Croomfolk/YuriNikolai; CC BY-SA 4.0",
            "changes": "Blender (-Y forward, +Z up) to Unity (+Z forward, +Y up); original evaluated samples retained",
            "duration": trajectory["duration_seconds"],
            "sourceLength": anchors["measurements"]["total_length_source_world"],
            "sourceGripToMuzzle": sum(a*b/length for a,b in zip(displacement,direction)),
            "frames": frames}


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("export_directory", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    data = convert(json.loads((args.export_directory/"reload-source-trajectory.json").read_text()),
                   json.loads((args.export_directory/"weapon-anchors.json").read_text()))
    args.output.write_text(json.dumps(data, indent=2)+"\n")
    print(f"Converted {len(data['frames'])} authored samples: {args.output}")
