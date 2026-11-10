"""Compare two native environment captures without relaxing simulation checks."""
import argparse
import hashlib
import json
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("before", type=Path)
parser.add_argument("after", type=Path)
parser.add_argument("output", type=Path)
args = parser.parse_args()
before = json.loads(args.before.read_text())
after = json.loads(args.after.read_text())
allowed = {"imageSha256", "lastFogMs", "lastNonzeroFogMs", "maxFogMs"}
assert len(before["cases"]) == len(after["cases"]) == 4
rows = []
for old, new in zip(before["cases"], after["cases"]):
    assert old.keys() == new.keys()
    changed = [key for key in old if old[key] != new[key]]
    assert set(changed) <= allowed, (old["name"], changed)
    for receipt, case in ((args.before, old), (args.after, new)):
        png = receipt.parent / case["image"]
        assert hashlib.sha256(png.read_bytes()).hexdigest() == case["imageSha256"]
        assert case["stateUnchangedDuringWarmup"]
        assert case["simulationBeforeSha256"] == case["simulationAfterSha256"]
    rows.append({"name": old["name"], "changedFields": changed,
                 "beforeImageSha256": old["imageSha256"],
                 "afterImageSha256": new["imageSha256"],
                 "simulationSha256": new["simulationAfterSha256"],
                 "rulesSha256": new["rulesSha256"],
                 "beforeLastFogMs": old["lastNonzeroFogMs"],
                 "afterLastFogMs": new["lastNonzeroFogMs"]})
result = {"status": "passed", "scope": after["scope"],
          "beforeBuildGuid": before["buildGuid"], "afterBuildGuid": after["buildGuid"],
          "matched": "Camera, simulation snapshot, entities, surface probes, obstacles, rules and logical fog",
          "cases": rows}
args.output.write_text(json.dumps(result, indent=2) + "\n")
print("ENVIRONMENT140_COMPARE_PASS: 4 same-state, same-camera native pairs")
