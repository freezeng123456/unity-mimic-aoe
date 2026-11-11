"""Reuse the paid-work fixture with five live construction captures."""
from pathlib import Path
import shutil


ROOT = Path(__file__).resolve().parents[2]
WARM = ROOT / "Builds/Tests/native-smoke-134-assets-nfm06274/project"
REFERENCE = ROOT / "SourceAssets/CharacterImportReview/149/native"
REVIEW = WARM / "Assets/Review150"


def adapt(source):
    return (
        source.replace("149", "150")
        .replace("Assets/Review150/CoureurWorker150.asset", "Assets/Review149/CoureurWorker149.asset")
    )


assert (WARM / "Library").is_dir()
assert (WARM / "Assets/Review149/CoureurWorker149.asset").is_file()
editor = REVIEW / "Editor"
native = REVIEW / "Native"
editor.mkdir(parents=True, exist_ok=True)
native.mkdir(parents=True, exist_ok=True)

builder = adapt((REFERENCE / "BuildCoureurWork149.cs").read_text())
(editor / "BuildCoureurWork150.cs").write_text(builder)

fixture = adapt((REFERENCE / "NativeCoureurWork149.cs").read_text())
fixture = fixture.replace("sealed class NativeCoureurWork150", "sealed partial class NativeCoureurWork150")
sample = "SampleActors(frame%15==0);if(frame%30==0)RecordCamera();"
assert fixture.count(sample) == 1
# Preserve the normal camera framebuffer before drawing the evidence camera.
frame_saved = "receipt.frames=frame+1;"
assert fixture.count(frame_saved) == 1
fixture = fixture.replace(frame_saved, frame_saved + "CaptureConstructionMilestone();")
gate = 'Check("1620 native frames'
assert fixture.count(gate) == 1
fixture = fixture.replace(gate, 'Check("Five live construction stages captured",constructionCaptures==5),\n            ' + gate)
(native / "NativeCoureurWork150.cs").write_text(fixture)
shutil.copy2(Path(__file__).with_name("CaptureConstruction150.cs"), native / "CaptureConstruction150.cs")
