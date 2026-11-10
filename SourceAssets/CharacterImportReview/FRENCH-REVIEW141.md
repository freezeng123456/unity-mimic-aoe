# Free French infantry candidate, study 141

Andy Woodhead's French infantry now has a **20,990-triangle, 67-bone candidate** with the original face, uniform and textures. An isolated Unity player recorded 12 seconds of idle, walking, stopping and RTS-distance movement. It is not installed in the game: this is an **1870–71 uniform**, and weapon handling must match its period before deployment.

## Sources and attribution

- French geometry and textures: [French infantry — Franco-Prussian War](https://sketchfab.com/3d-models/french-infantry-franco-prussian-war-b935801d58874c72a27a3bd371286811), by [Andy Woodhead](https://sketchfab.com/Andywoodhead), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Original-format download: 43,435,597-byte ZIP, one FBX and 26 external JPEGs. `FRENCH-SOURCE-MANIFEST141.json` records original hashes.
- Rig and weight-transfer reference: [Infantry — rigged for UE4/5 — free download](https://sketchfab.com/3d-models/infantry-rigged-for-ue45-free-download-771050587ce248498178aee2c2f88f36), same author and CC BY 4.0. Only the skeleton and transferred skin weights are used; no British geometry or uniform replaces the French model. See `BRITISH-ATTRIBUTION.md`.
- Breathing and neutral walking: [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), MIT, pinned source commit and clip hashes in `SOURCE-MANIFEST.json`; full notice in `Rocketbox-LICENSE.md`.

Changes: component-preserving mesh reduction, interpolated UVs, uniform size/position normalization, barycentric weight transfer and four normalized influences per vertex. Cap/eyes follow the head; pack/blanket follow the upper spine; hanging pouches follow the pelvis. Unity uses the original color and normal maps with opaque URP Lit, zero metallic and fixed smoothness. All acquired originals remain unchanged. Retain these credits and modification notices with derivatives and previews.

## Result

| Check | Result |
| --- | --- |
| Geometry | 612,138 → 20,990 triangles; 13 meshes, 20 material slots, 179 connected components |
| Original materials | All 25 referenced embedded texture byte hashes retained; 26 external originals preserved separately |
| UV and FBX roundtrip | Finite UVs; no degenerate UV triangles; mesh/material counts preserved |
| Shape comparison | Same-camera front and three-quarter views; sampled source-to-LOD p95 ≤ 4.012 mm per part; head 0.525 mm, hands 0.795 mm |
| Binding | 67 bones; all vertices weighted; at most four influences; UVs unchanged |
| Unity | Valid Humanoid avatar, 13 skinned renderers, all original color maps assigned |
| Native motion | 360 frames, 12 s, 1280 × 720 at 30 fps; idle/walk/stop use the production playback component |
| Deformation | Finite sampled vertices; jacket displacement reaches 0.305 m; no motion fallback |
| Media | Full MP4 stream decoded successfully; decoded close/walk/RTS frames inspected |

The native close views retain a readable face, cap, shoulder fringe, coat tails, pack and gaiters. These are unarmed locomotion clips. Sampled soles remain 2.1–5.8 cm above the review floor, so armed movement and contact correction should be handled together. No musket, firing, reload or death action is claimed by this study. The current catalog selects by unit/civilization, not age; a late uniform must not replace all French musketeers globally.

## Reproduction and retained artifacts

Use the existing disposable review project to reuse imports. The main game and `Assets/LocalArt` catalog are unchanged. Sources and generated models are in ignored `Builds/AssetResearch141/French/`; `FRENCH-REVIEW141.json` records final hashes.

1. Verify the original archive/FBX against the source manifest. `inspect_character141.py --input <FBX> --output <audit-dir> --render` inspects and renders the source in Blender.
2. Run `build_french_lod141.py` with the arguments documented in that script. It retains independent components and checks texture bytes and FBX reimport. `LOD/comparison.html` links all four matched source/LOD renders; `LOD/lod-audit.json` contains sampled distances.
3. Run Blender with `--python bind_french141.py -- --source <French_LOD0_21k.fbx> --donor <British_A_LOD0_18k.fbx> --output <Bound>`. The small committed landmark JSON defines the original anatomical normalization. The source FBXs are not overwritten.
4. Copy the bound FBX into the disposable project's `Assets/Review141/French/`, and the 25 color/normal JPEGs into its `Textures/` child. Copy `FrenchCharacterReview141.cs` into `Assets/Review141` and `BuildFrenchReview141.cs` into `Assets/Review141/Editor`. Keep study 135's British avatar, Rocketbox clips and floor material available at their original paths.
5. Set `FRONTIER_FRENCH_APP`; run Unity 6000.6.3f1 with `-batchmode -quit -job-worker-count 4 -executeMethod BuildFrenchReview141.Build`. Run the generated player with `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -reviewOutput <Motion> -logFile <log>`.
6. Encode with `encode.swift <Motion/frames> <output.mp4>`, inspect decoded samples with `verify-video.swift`, and decode the entire stream with `verify-video-stream.swift <output.mp4> 360`. Preserve video, selected previews, receipt and logs before deleting intermediate PNGs and the disposable review app.

[Private Drive video and previews](https://drive.google.com/drive/folders/1L_9GHjmJJF3vKlgrZFYZaN-KkU6BQt3e). No purchase, no paid character asset, and no 400-person acceptance run.
